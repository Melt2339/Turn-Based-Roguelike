using System;
using System.Collections.Generic;
using System.Linq;
using TBR.Logic.AI;
using TBR.Logic.Combat;
using TBR.Logic.Grid;
using TBR.Logic.Units;

namespace TBR.Logic.Battle
{
    /// <summary>
    /// 전투 한 판의 전체 상태(격자 + 유닛). 상태 변경은 모두 이 클래스를 통하고,
    /// 바뀔 때마다 이벤트를 발생시켜 View가 따라 그리게 한다.
    ///
    /// 승패
    ///   패배: 파티(일반 아군) 전멸, 방어선 0, 중요 인물 사망 — 승리 조건보다 먼저 본다
    ///   승리: 목표(BattleObjective)에 따라 적 전멸 / N턴 버티기 / 중요 인물 목표 칸 도착
    /// </summary>
    public sealed class BattleState
    {
        private readonly List<Unit> units = new List<Unit>();
        private readonly Dictionary<GridPos, Unit> occupancy = new Dictionary<GridPos, Unit>();
        private readonly Dictionary<int, EnemyIntent> intents = new Dictionary<int, EnemyIntent>();
        private readonly List<Reinforcement> reinforcements = new List<Reinforcement>();
        private readonly List<Rockfall> rockfalls = new List<Rockfall>();
        private int nextUnitId = 1;

        public BattleGrid Grid { get; }

        /// <summary>죽은 유닛도 포함한다. 살아 있는지는 Unit.IsAlive로 확인.</summary>
        public IReadOnlyList<Unit> Units => units;

        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Ongoing;

        public BattleObjective Objective { get; private set; } = BattleObjective.Eliminate();

        /// <summary>지금 몇 번째 턴인지. TurnManager가 단계를 시작할 때 맞춰 준다. 시작 전에는 0.</summary>
        public int Turn { get; internal set; }

        /// <summary>
        /// 방어선 (한 판 동안 이어지는 자원). 건물이 맞을 때마다 1씩 깎이고 0이 되면 패배.
        /// null이면 이 전투에서는 따지지 않는다 (단위 테스트 등).
        /// </summary>
        public int? Defense { get; private set; }

        /// <summary>아직 등장하지 않은 증원.</summary>
        public IReadOnlyList<Reinforcement> PendingReinforcements => reinforcements;

        /// <summary>아직 떨어지지 않은 낙석.</summary>
        public IReadOnlyList<Rockfall> PendingRockfalls => rockfalls;

        /// <summary>현재 예고된 적 공격. 실행 순서(유닛 Id 순)로 정렬되어 있다.</summary>
        public IReadOnlyList<EnemyIntent> Intents => intents.Values.OrderBy(i => i.Unit.Id).ToList();

        public event Action<Unit> UnitAdded;

        /// <summary>유닛이 스스로 이동했을 때. 경로는 출발 칸 제외, 도착 칸 포함.</summary>
        public event Action<Unit, IReadOnlyList<GridPos>> UnitMoved;

        /// <summary>이동이 되돌려졌을 때 (유닛, 돌아간 위치).</summary>
        public event Action<Unit, GridPos> UnitMoveUndone;

        /// <summary>스킬을 사용했을 때. 결과 이벤트 목록이 들어 있다.</summary>
        public event Action<ActionResult> SkillUsed;

        public event Action<BattleOutcome> BattleEnded;

        /// <summary>예고가 추가·삭제됐을 때. (예고 칸은 유닛 위치에 따라 바뀌므로 View는 이동·공격 후에도 다시 그려야 한다.)</summary>
        public event Action IntentsChanged;

        /// <summary>방어선이 바뀌었을 때 (새 값).</summary>
        public event Action<int> DefenseChanged;

        /// <summary>낙석이 떨어지기 시작할 때 (떨어지는 칸 전체). 결과는 이어서 EnvironmentResolved로 나간다.</summary>
        public event Action<IReadOnlyList<GridPos>> RockfallStarted;

        /// <summary>유닛의 행동이 아닌 일(증원이 막혀 깔림 등)로 생긴 전투 결과.</summary>
        public event Action<IReadOnlyList<CombatEvent>> EnvironmentResolved;

        public BattleState(BattleGrid grid)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
        }

        /// <param name="hp">시작 체력. 비우면 최대 체력. (한 판 동안 이어지는 아군 체력용)</param>
        public Unit SpawnUnit(UnitData data, Team team, GridPos pos, int? hp = null)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (!Grid.InBounds(pos))
                throw new InvalidOperationException($"{data.Name}: {pos}는 격자 밖입니다.");
            if (!Grid.GetTile(pos).IsWalkable)
                throw new InvalidOperationException($"{data.Name}: {pos}는 설 수 없는 칸입니다.");
            if (occupancy.ContainsKey(pos))
                throw new InvalidOperationException($"{data.Name}: {pos}에 이미 유닛이 있습니다.");

            if (hp.HasValue && (hp.Value <= 0 || hp.Value > data.MaxHp))
                throw new ArgumentOutOfRangeException(nameof(hp), $"{data.Name}: 시작 체력은 1~{data.MaxHp}이어야 합니다.");

            var unit = new Unit(nextUnitId++, data, team, pos);
            if (hp.HasValue)
                unit.Hp = hp.Value;
            units.Add(unit);
            occupancy[pos] = unit;
            UnitAdded?.Invoke(unit);
            return unit;
        }

        // ---------- 전투 설정 (시작 전에 한 번) ----------

        public void SetObjective(BattleObjective objective)
        {
            Objective = objective ?? throw new ArgumentNullException(nameof(objective));
        }

        public void SetDefense(int value)
        {
            if (value < 1) throw new ArgumentOutOfRangeException(nameof(value), "방어선은 1 이상으로 시작해야 합니다.");
            Defense = value;
            DefenseChanged?.Invoke(value);
        }

        public void AddReinforcement(Reinforcement reinforcement)
        {
            if (reinforcement == null) throw new ArgumentNullException(nameof(reinforcement));
            if (!Grid.InBounds(reinforcement.Pos) || !Grid.GetTile(reinforcement.Pos).IsWalkable)
                throw new InvalidOperationException($"증원 {reinforcement.Data.Name}: {reinforcement.Pos}는 설 수 없는 칸입니다.");
            reinforcements.Add(reinforcement);
        }

        public void AddRockfall(Rockfall rockfall)
        {
            if (rockfall == null) throw new ArgumentNullException(nameof(rockfall));
            foreach (GridPos pos in rockfall.Tiles)
                if (!Grid.InBounds(pos))
                    throw new InvalidOperationException($"낙석 칸 {pos}가 맵 밖입니다.");
            rockfalls.Add(rockfall);
        }

        /// <summary>이번 적 턴에 떨어질 낙석 (플레이어 차례에 미리 표시).</summary>
        public IEnumerable<Rockfall> GetIncomingRockfalls() =>
            rockfalls.Where(r => r.Turn == Turn);

        /// <summary>이번 적 턴이 끝날 때 등장할 증원 (플레이어 차례에 미리 표시).</summary>
        public IEnumerable<Reinforcement> GetIncomingReinforcements() =>
            reinforcements.Where(r => r.Turn == Turn);

        /// <summary>테스트용 간편 버전 (스킬 없는 유닛).</summary>
        public Unit SpawnUnit(string name, Team team, int maxHp, int moveRange, GridPos pos)
        {
            return SpawnUnit(new UnitData(name, maxHp, moveRange), team, pos);
        }

        /// <summary>Id로 유닛 찾기 (죽은 유닛 포함). 복사본과 원본은 같은 Id를 쓴다.</summary>
        public Unit FindUnit(int id)
        {
            foreach (Unit unit in units)
                if (unit.Id == id)
                    return unit;
            return null;
        }

        /// <summary>살아 있는 유닛만 반환한다.</summary>
        public Unit GetUnitAt(GridPos pos)
        {
            return occupancy.TryGetValue(pos, out Unit unit) ? unit : null;
        }

        public bool IsOccupied(GridPos pos) => occupancy.ContainsKey(pos);

        public bool CanMove(Unit unit) =>
            Outcome == BattleOutcome.Ongoing && unit.IsAlive && !unit.HasMoved && !unit.HasActed;

        public bool CanAct(Unit unit) =>
            Outcome == BattleOutcome.Ongoing && unit.IsAlive && !unit.HasActed && unit.Skill != null;

        public MoveRange GetMoveRange(Unit unit) => MoveRange.Calculate(this, unit);

        public HashSet<GridPos> GetSkillTargets(Unit unit) =>
            SkillTargeting.GetTargets(this, unit, unit.Skill);

        /// <summary>규칙상 가능한 이동이면 실행하고 true. 불가능하면 아무것도 바꾸지 않고 false.</summary>
        public bool TryMove(Unit unit, GridPos destination)
        {
            if (!CanMove(unit))
                return false;

            MoveRange range = GetMoveRange(unit);
            if (!range.CanReach(destination))
                return false;

            IReadOnlyList<GridPos> path = range.GetPath(destination);
            Relocate(unit, destination);
            unit.HasMoved = true;

            UnitMoved?.Invoke(unit, path);
            // 호위: 중요 인물이 목표 칸에 들어서면 바로 승리 (다른 목표에서는 이동으로 승패가 바뀌지 않는다)
            if (Objective.Type == ObjectiveType.Escort)
                UpdateOutcome();
            return true;
        }

        /// <summary>
        /// 이동 취소. MoveCommand만 호출한다. 이동 후 공격하지 않았고, 원래 자리가 비어 있어야 한다.
        /// (CommandHistory가 공격 시 기록을 확정하므로 정상 흐름에서는 항상 만족한다)
        /// </summary>
        internal void UndoMove(Unit unit, GridPos origin)
        {
            if (!unit.IsAlive || !unit.HasMoved || unit.HasActed)
                throw new InvalidOperationException($"{unit.Name}: 되돌릴 수 있는 이동이 아닙니다.");
            if (occupancy.TryGetValue(origin, out Unit other) && other != unit)
                throw new InvalidOperationException($"{unit.Name}: 원래 자리 {origin}에 {other.Name}이(가) 있습니다.");

            Relocate(unit, origin);
            unit.HasMoved = false;
            UnitMoveUndone?.Invoke(unit, origin);
        }

        /// <summary>규칙상 가능한 대상이면 스킬을 쓰고 true. 공격 후에는 이동할 수 없다.</summary>
        public bool TryUseSkill(Unit unit, GridPos target)
        {
            if (!CanAct(unit))
                return false;
            if (!SkillTargeting.GetTargets(this, unit, unit.Skill).Contains(target))
                return false;

            unit.HasActed = true;
            unit.HasMoved = true;

            List<CombatEvent> events = CombatResolver.Resolve(this, unit, unit.Skill, target);
            SkillUsed?.Invoke(new ActionResult(unit, unit.Skill, target, events));

            UpdateOutcome();
            return true;
        }

        // ---------- 복사와 미리보기 ----------

        /// <summary>
        /// 완전히 독립된 복사본. 유닛 Id·위치·체력·행동 여부·예고·승패까지 같고, 이벤트 구독은 복사되지 않는다.
        /// 복사본을 바꿔도 원본은 그대로다. (공격 미리보기, 이후 되돌리기에 사용)
        /// </summary>
        public BattleState Clone()
        {
            var copy = new BattleState(Grid.Clone())
            {
                nextUnitId = nextUnitId,
                Outcome = Outcome,
                Objective = Objective,
                Turn = Turn,
                Defense = Defense
            };
            copy.reinforcements.AddRange(reinforcements);
            copy.rockfalls.AddRange(rockfalls);

            foreach (Unit unit in units)
            {
                var clone = new Unit(unit.Id, unit.Data, unit.Team, unit.Pos)
                {
                    Hp = unit.Hp,
                    HasMoved = unit.HasMoved,
                    HasActed = unit.HasActed
                };
                copy.units.Add(clone);
                if (clone.IsAlive)
                    copy.occupancy[clone.Pos] = clone;
            }

            foreach (EnemyIntent intent in intents.Values)
            {
                Unit owner = copy.FindUnit(intent.Unit.Id);
                copy.intents[owner.Id] = new EnemyIntent(owner, intent.Direction, intent.Distance);
            }

            return copy;
        }

        /// <summary>
        /// 스킬을 실제로 쓰지 않고 결과만 계산한다. 원본 상태는 바뀌지 않는다.
        /// 쓸 수 없는 스킬·대상이면 null.
        /// </summary>
        public ActionPreview PreviewSkill(Unit unit, GridPos target)
        {
            if (unit == null || !CanAct(unit))
                return null;

            BattleState copy = Clone();
            ActionResult captured = null;
            copy.SkillUsed += result => captured = result;

            if (!copy.TryUseSkill(copy.FindUnit(unit.Id), target) || captured == null)
                return null;

            return ActionPreview.Build(this, captured);
        }

        // ---------- 적 공격 예고 ----------

        public EnemyIntent GetIntent(Unit unit) =>
            unit != null && intents.TryGetValue(unit.Id, out EnemyIntent intent) ? intent : null;

        /// <summary>적의 다음 공격을 예고한다. 같은 유닛의 이전 예고는 덮어쓴다.</summary>
        public void SetIntent(Unit unit, GridPos direction, int distance = 0)
        {
            if (unit == null || !unit.IsAlive)
                throw new InvalidOperationException("살아 있는 유닛만 예고할 수 있습니다.");
            if (unit.Skill == null)
                throw new InvalidOperationException($"{unit.Name}: 스킬이 없어 예고할 수 없습니다.");
            if (!GridPos.Directions4.Contains(direction))
                throw new ArgumentException($"방향은 상하좌우 중 하나여야 합니다: {direction}", nameof(direction));

            intents[unit.Id] = new EnemyIntent(unit, direction, distance);
            IntentsChanged?.Invoke();
        }

        public void ClearIntent(Unit unit)
        {
            if (unit != null && intents.Remove(unit.Id))
                IntentsChanged?.Invoke();
        }

        /// <summary>예고된 공격을 모두 순서대로 실행하고 예고를 비운다. 중간에 승패가 나면 멈춘다.</summary>
        public void ResolveIntents()
        {
            foreach (EnemyIntent intent in Intents)
            {
                if (Outcome != BattleOutcome.Ongoing)
                    break;
                ExecuteIntent(intent);
            }

            if (intents.Count > 0)
            {
                intents.Clear();
                IntentsChanged?.Invoke();
            }
        }

        private void ExecuteIntent(EnemyIntent intent)
        {
            Unit unit = intent.Unit;
            if (!unit.IsAlive)
                return;

            GridPos? impact = intent.FindImpact(this);
            var events = impact.HasValue
                ? CombatResolver.Resolve(this, unit, unit.Skill, impact.Value)
                : new List<CombatEvent>();

            // 빗나가도 공격 동작은 보여준다
            GridPos shownTarget = impact ?? unit.Pos + intent.Direction;
            SkillUsed?.Invoke(new ActionResult(unit, unit.Skill, shownTarget, events));

            UpdateOutcome();
        }

        // ---------- 턴 진행 (TurnManager·EnemyTurn에서 호출) ----------

        /// <summary>
        /// 이번 턴 증원을 등장시킨다 (적 턴 마지막). 등장 칸이 막혀 있으면 취소하고 막은 유닛이 충돌 피해를 입는다.
        /// 새로 나온 적은 이번 턴에는 예고하지 않는다.
        /// </summary>
        public void SpawnReinforcements()
        {
            if (Outcome != BattleOutcome.Ongoing)
                return;

            List<Reinforcement> arriving = reinforcements.Where(r => r.Turn == Turn).ToList();
            if (arriving.Count == 0)
                return;

            var log = new List<CombatEvent>();
            foreach (Reinforcement r in arriving)
            {
                reinforcements.Remove(r);
                Unit blocker = GetUnitAt(r.Pos);
                if (blocker != null)
                    ApplyDamage(blocker, CombatResolver.CollisionDamage, log);
                else
                    SpawnUnit(r.Data, Team.Enemy, r.Pos);
            }

            if (log.Count > 0)
                EnvironmentResolved?.Invoke(log);
            UpdateOutcome();
        }

        /// <summary>
        /// 이번 턴 낙석을 떨어뜨린다 (적 예고 공격 직후, 적이 움직이기 전). 칸에 있는 유닛은 편을 가리지 않고 피해.
        /// </summary>
        public void ResolveRockfalls()
        {
            if (Outcome != BattleOutcome.Ongoing)
                return;

            List<Rockfall> falling = rockfalls.Where(r => r.Turn == Turn).ToList();
            if (falling.Count == 0)
                return;

            RockfallStarted?.Invoke(falling.SelectMany(r => r.Tiles).Distinct().ToList());

            var log = new List<CombatEvent>();
            foreach (Rockfall rockfall in falling)
            {
                rockfalls.Remove(rockfall);
                // 칸의 유닛을 먼저 모은 뒤 피해 (폭발 통 연쇄로 칸이 바뀌어도 대상이 흔들리지 않게)
                List<Unit> victims = rockfall.Tiles.Select(GetUnitAt).Where(u => u != null).ToList();
                foreach (Unit victim in victims)
                    ApplyDamage(victim, rockfall.Damage, log);
            }

            if (log.Count > 0)
                EnvironmentResolved?.Invoke(log);
            UpdateOutcome();
        }

        /// <summary>적 턴이 끝났을 때. 버티기 목표의 승리를 판정한다.</summary>
        internal void EndRound()
        {
            if (Outcome != BattleOutcome.Ongoing)
                return;
            if (Objective.Type == ObjectiveType.Survive && Turn >= Objective.SurviveTurns)
                EndBattle(BattleOutcome.PlayerWon);
        }

        // ---------- 내부 상태 변경 (Combat에서 호출) ----------

        internal void ApplyDamage(Unit unit, int amount, List<CombatEvent> log)
        {
            if (!unit.IsAlive || amount <= 0)
                return;

            // 건물은 피해 크기와 상관없이 한 번에 1씩 깎이고, 그때마다 방어선도 1 깎인다
            if (unit.Data.IsBuilding)
            {
                amount = 1;
                if (Defense.HasValue)
                {
                    Defense = Math.Max(0, Defense.Value - 1);
                    DefenseChanged?.Invoke(Defense.Value);
                }
            }

            unit.Hp = Math.Max(0, unit.Hp - amount);
            log.Add(CombatEvent.Damaged(unit, amount, unit.Hp));

            if (!unit.IsAlive)
            {
                occupancy.Remove(unit.Pos);
                log.Add(CombatEvent.Died(unit));
                ClearIntent(unit);

                if (unit.Data.IsBarrel)
                    Explode(unit.Pos, log);
            }
        }

        /// <summary>폭발 통이 터짐: 주변 4칸에 폭발 피해. 옆의 폭발 통도 터지므로 연쇄 폭발이 일어난다.</summary>
        private void Explode(GridPos center, List<CombatEvent> log)
        {
            List<Unit> victims = GridPos.Directions4
                .Select(dir => GetUnitAt(center + dir))
                .Where(u => u != null)
                .ToList();
            foreach (Unit victim in victims)
                ApplyDamage(victim, RunExplosionDamage, log);
        }

        /// <summary>폭발 피해. Run 네임스페이스 규칙값을 Battle에서 쓰기 위한 별칭.</summary>
        private const int RunExplosionDamage = TBR.Logic.Run.RunRules.ExplosionDamage;

        internal void Relocate(Unit unit, GridPos to)
        {
            occupancy.Remove(unit.Pos);
            unit.Pos = to;
            occupancy[to] = unit;
        }

        internal void Fall(Unit unit, GridPos chasm, List<CombatEvent> log)
        {
            GridPos from = unit.Pos;
            occupancy.Remove(from);
            unit.Pos = chasm;
            unit.Hp = 0;
            log.Add(CombatEvent.Fell(unit, from, chasm));
            log.Add(CombatEvent.Died(unit));
            ClearIntent(unit);
        }

        internal void ResetTurnFlags(Team team)
        {
            foreach (Unit unit in units)
            {
                if (unit.Team != team) continue;
                unit.HasMoved = false;
                unit.HasActed = false;
            }
        }

        private void UpdateOutcome()
        {
            if (Outcome != BattleOutcome.Ongoing)
                return;

            bool anyParty = false;
            bool anyEnemy = false;
            bool vipDead = false;
            bool vipOnGoal = false;
            foreach (Unit unit in units)
            {
                if (unit.Data.IsVip)
                {
                    if (!unit.IsAlive) vipDead = true;
                    else if (Objective.IsGoal(unit.Pos)) vipOnGoal = true;
                    continue;
                }
                if (!unit.IsAlive) continue;
                if (unit.IsPartyMember) anyParty = true;
                else if (unit.Team == Team.Enemy) anyEnemy = true;
            }

            // 패배를 먼저 본다 (마지막 적과 마지막 아군이 같이 쓰러지면 패배)
            if (!anyParty || vipDead || (Defense.HasValue && Defense.Value <= 0))
                EndBattle(BattleOutcome.PlayerLost);
            else if (Objective.Type == ObjectiveType.Eliminate && !anyEnemy)
                EndBattle(BattleOutcome.PlayerWon);
            else if (Objective.Type == ObjectiveType.Escort && vipOnGoal)
                EndBattle(BattleOutcome.PlayerWon);
        }

        private void EndBattle(BattleOutcome outcome)
        {
            Outcome = outcome;
            BattleEnded?.Invoke(outcome);
        }
    }
}
