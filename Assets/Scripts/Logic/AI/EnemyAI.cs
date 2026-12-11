using System.Collections.Generic;
using System.Linq;
using TBR.Logic.Battle;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.AI
{
    /// <summary>
    /// 점수 기반 적 AI. 적마다 "이동할 칸 × 공격 방향(× 거리)" 조합을 모두 평가해서 가장 좋은 것을 고른다.
    ///
    /// 비교 순서 (앞 기준이 같을 때만 다음 기준을 본다)
    ///   1. 점수: 플레이어를 맞히면 +, 다른 적이 이미 예고한 칸에 서면 −
    ///      (뒤에 판단하는 적이 앞 적의 공격 경로로 걸어 들어가 같은 편끼리 맞는 것을 막는다)
    ///   2. 가장 가까운 방어 대상까지 "걸어서 가는" 거리: 가까울수록 좋음
    ///      (직선 거리를 쓰면 벽 너머 대상에 붙어서 돌아가지 않는 문제가 생긴다 — 2026-12-11 플레이 버그)
    ///   3. 공격 지점이 방어 대상과 가까운지
    ///   4. 이동 거리: 덜 움직일수록 좋음
    /// 실제로 방어 대상을 맞히는 공격(점수 양수)만 예고한다. 허공·벽을 치는 예고는 하지 않고,
    /// 맞힐 게 없으면 예고 없이 가까이 이동만 한다.
    ///
    /// 노리는 대상(방어 대상)은 아군·중요 인물·건물 전부다. 건물은 아군보다 조금 더 노리고,
    /// 중요 인물은 승패가 걸려 있어 가장 노린다. 그래서 "예고 칸만 피하면 끝"이 통하지 않는다.
    /// </summary>
    public static class EnemyAI
    {
        public const int ScoreHitPlayer = 100;
        public const int ScoreHitBuilding = 110;
        public const int ScoreHitVipBonus = 80;
        public const int ScoreKillPlayerBonus = 50;
        public const int ScoreHitAlly = -60;
        public const int ScorePushPlayer = 30;
        public const int ScorePushAlly = -20;
        public const int ScoreStandInAllyDanger = -80;

        private struct Plan
        {
            public GridPos Position;
            public GridPos Direction;
            public int Distance;
            public int AttackScore;
            public int DangerPenalty;
            public int DistanceToPlayer;
            public int AimDistance;
            public int MoveCost;
            public bool HasAttack;

            public int TotalScore => AttackScore + DangerPenalty;

            public bool IsBetterThan(Plan other)
            {
                if (TotalScore != other.TotalScore) return TotalScore > other.TotalScore;
                if (DistanceToPlayer != other.DistanceToPlayer) return DistanceToPlayer < other.DistanceToPlayer;
                if (AimDistance != other.AimDistance) return AimDistance < other.AimDistance;
                return MoveCost < other.MoveCost;
            }
        }

        /// <summary>모든 적이 차례로 이동(선택)하고 다음 공격을 예고한다.</summary>
        public static void PlanTurn(BattleState state, bool allowMove)
        {
            List<Unit> enemies = state.Units
                .Where(u => u.Team == Team.Enemy && u.IsAlive)
                .OrderBy(u => u.Id)
                .ToList();

            foreach (Unit enemy in enemies)
            {
                if (state.Outcome != BattleOutcome.Ongoing)
                    return;
                if (enemy.IsAlive)
                    PlanUnit(state, enemy, allowMove);
            }
        }

        private static void PlanUnit(BattleState state, Unit enemy, bool allowMove)
        {
            List<Unit> players = state.Units.Where(u => u.IsFriendlyToPlayer && u.IsAlive).ToList();
            if (players.Count == 0)
                return;

            // 후보 위치: 현재 자리 + 이동 가능한 칸
            var positions = new List<(GridPos pos, int cost)> { (enemy.Pos, 0) };
            MoveRange range = null;
            if (allowMove && state.CanMove(enemy))
            {
                range = state.GetMoveRange(enemy);
                positions.AddRange(range.Destinations
                    .OrderBy(p => p.Y).ThenBy(p => p.X)   // 결과가 항상 같도록 순서 고정
                    .Select(p => (p, range.CostTo(p))));
            }

            // 다른 적들이 이미 예고한 공격 칸 (이 적이 지금 서 있는 자리 기준)
            var allyDanger = new HashSet<GridPos>();
            foreach (EnemyIntent other in state.Intents)
                if (other.Unit != enemy)
                    allyDanger.UnionWith(other.GetDangerTiles(state));

            Dictionary<GridPos, int> pathDistance = PathDistanceField(state, players);

            Plan? best = null;
            foreach ((GridPos pos, int cost) in positions)
            {
                Unit nearest = Nearest(players, pos);
                int distanceToPlayer = pathDistance.TryGetValue(pos, out int walk)
                    ? walk
                    : Unreachable + pos.ManhattanDistance(nearest.Pos);
                int dangerPenalty = allyDanger.Contains(pos) ? ScoreStandInAllyDanger : 0;

                if (enemy.Skill == null)
                {
                    var moveOnly = new Plan { Position = pos, DangerPenalty = dangerPenalty, DistanceToPlayer = distanceToPlayer, MoveCost = cost };
                    if (best == null || moveOnly.IsBetterThan(best.Value)) best = moveOnly;
                    continue;
                }

                // 이 자리에서 쓸 수 있는 가장 좋은 공격 (자기편만 맞는 공격은 제외)
                Plan? bestHere = null;
                foreach (GridPos dir in GridPos.Directions4)
                {
                    foreach (int distance in Distances(enemy.Skill))
                    {
                        GridPos? impact = SkillTargeting.FindImpact(state, enemy.Skill, pos, dir, distance, enemy);
                        if (!impact.HasValue)
                            continue;

                        int score = ScoreAttack(state, enemy, pos, impact.Value);
                        if (score <= 0)
                            continue; // 자기편만 맞거나(음수) 아무것도 안 맞는(0) 공격은 예고하지 않는다

                        var plan = new Plan
                        {
                            Position = pos,
                            Direction = dir,
                            Distance = distance,
                            AttackScore = score,
                            DangerPenalty = dangerPenalty,
                            DistanceToPlayer = distanceToPlayer,
                            AimDistance = impact.Value.ManhattanDistance(nearest.Pos),
                            MoveCost = cost,
                            HasAttack = true
                        };

                        if (bestHere == null || plan.IsBetterThan(bestHere.Value))
                            bestHere = plan;
                    }
                }

                // 쓸 만한 공격이 없는 자리라도 "가까이 가기" 후보로는 남긴다
                Plan candidate = bestHere ?? new Plan
                {
                    Position = pos,
                    DangerPenalty = dangerPenalty,
                    DistanceToPlayer = distanceToPlayer,
                    AimDistance = int.MaxValue,
                    MoveCost = cost
                };

                if (best == null || candidate.IsBetterThan(best.Value))
                    best = candidate;
            }

            if (best == null)
                return;

            Plan chosen = best.Value;
            if (chosen.Position != enemy.Pos)
                state.TryMove(enemy, chosen.Position);

            if (chosen.HasAttack)
                state.SetIntent(enemy, chosen.Direction, chosen.Distance);
            else
                state.ClearIntent(enemy);
        }

        /// <summary>enemy가 from에 서서 impact 칸에 스킬을 썼을 때의 점수. 지금 유닛 위치 기준으로 계산한다.</summary>
        internal static int ScoreAttack(BattleState state, Unit enemy, GridPos from, GridPos impact)
        {
            SkillData skill = enemy.Skill;

            // 넓은 공격: 범위 안의 모든 유닛 점수를 더한다 (아군을 둘 맞히면 두 배로 좋다)
            if (skill.Shape == SkillShape.Sweep || skill.Shape == SkillShape.Beam)
            {
                int total = 0;
                GridPos dir = new GridPos(System.Math.Sign(impact.X - from.X), System.Math.Sign(impact.Y - from.Y));
                foreach (GridPos pos in SkillTargeting.GetAffectedTiles(state, skill, from, dir, 0))
                    total += ScoreHit(SkillTargeting.UnitAt(state, pos, enemy), skill.Damage);
                return total;
            }

            int score = ScoreHit(SkillTargeting.UnitAt(state, impact, enemy), skill.Damage);

            if (skill.Shape == SkillShape.Artillery)
            {
                foreach (GridPos dir in GridPos.Directions4)
                {
                    GridPos around = impact + dir;
                    if (around == from) continue; // 자기 자신은 그 자리에 있게 된다
                    Unit pushed = SkillTargeting.UnitAt(state, around, enemy);
                    if (pushed == null) continue;
                    if (pushed.Team == Team.Player) score += ScorePushPlayer;
                    else if (pushed.Team == Team.Enemy) score += ScorePushAlly;
                    // 건물은 밀리지 않으므로 점수 없음
                }
            }

            return score;
        }

        private static int ScoreHit(Unit victim, int damage)
        {
            if (victim == null || damage <= 0)
                return 0;
            if (victim.Team == Team.Enemy)
                return ScoreHitAlly;
            if (victim.Data.IsBarrel)
                return 0; // 지형. 노리지 않는다 (폭발 결과까지 계산하는 건 8단계에서 필요하면)
            if (victim.Data.IsBuilding)
                return ScoreHitBuilding;

            int score = ScoreHitPlayer + (damage >= victim.Hp ? ScoreKillPlayerBonus : 0);
            if (victim.Data.IsVip)
                score += ScoreHitVipBonus;
            return score;
        }

        private static IEnumerable<int> Distances(SkillData skill)
        {
            if (skill.Shape != SkillShape.Artillery)
            {
                yield return 0;
                yield break;
            }
            for (int d = skill.MinRange; d <= skill.MaxRange; d++)
                yield return d;
        }

        /// <summary>걸어서 갈 수 없는 자리의 거리 (직선 거리를 더해 그나마 가까운 쪽을 고르게 한다).</summary>
        private const int Unreachable = 1000;

        /// <summary>
        /// 각 칸에서 가장 가까운 방어 대상까지 걸어서 가는 거리 (벽·낭떠러지는 못 지나감, 유닛은 움직이므로 무시).
        /// 방어 대상 칸들에서 동시에 시작하는 너비 우선 탐색 한 번으로 모든 칸을 계산한다 (8x8이라 비용 무시 가능).
        /// </summary>
        private static Dictionary<GridPos, int> PathDistanceField(BattleState state, List<Unit> targets)
        {
            var distance = new Dictionary<GridPos, int>();
            var queue = new Queue<GridPos>();
            foreach (Unit target in targets)
            {
                if (distance.ContainsKey(target.Pos)) continue;
                distance[target.Pos] = 0;
                queue.Enqueue(target.Pos);
            }

            while (queue.Count > 0)
            {
                GridPos current = queue.Dequeue();
                foreach (GridPos next in state.Grid.GetNeighbors(current))
                {
                    if (distance.ContainsKey(next) || !state.Grid.GetTile(next).IsWalkable)
                        continue;
                    distance[next] = distance[current] + 1;
                    queue.Enqueue(next);
                }
            }
            return distance;
        }

        private static Unit Nearest(List<Unit> players, GridPos from)
        {
            Unit nearest = players[0];
            int best = from.ManhattanDistance(nearest.Pos);
            for (int i = 1; i < players.Count; i++)
            {
                int d = from.ManhattanDistance(players[i].Pos);
                if (d < best)
                {
                    best = d;
                    nearest = players[i];
                }
            }
            return nearest;
        }
    }
}
