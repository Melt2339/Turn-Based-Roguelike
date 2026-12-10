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
    ///   2. 가장 가까운 플레이어와의 거리: 가까울수록 좋음
    ///   3. 공격 방향이 플레이어 쪽을 향하는지: 지금 아무도 안 맞아도 플레이어가 들어올 만한 쪽을 노림
    ///   4. 이동 거리: 덜 움직일수록 좋음
    /// 자기편만 맞는 공격(점수 음수)은 후보에서 뺀다. 쓸 만한 공격이 없으면 예고 없이 이동만 한다.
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

            Plan? best = null;
            foreach ((GridPos pos, int cost) in positions)
            {
                Unit nearest = Nearest(players, pos);
                int distanceToPlayer = pos.ManhattanDistance(nearest.Pos);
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
                        if (score < 0)
                            continue;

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
