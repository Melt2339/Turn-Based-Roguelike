using System;
using System.Collections.Generic;
using System.Linq;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
using TBR.Logic.Rewards;
using TBR.Logic.Units;

namespace TBR.Logic.Run
{
    public enum RunOutcome
    {
        Ongoing,
        Won,
        Lost
    }

    /// <summary>
    /// 한 판 전체 진행 상태. 전투·회복소 칸을 순서대로 지나가며, 아군 체력이 칸에서 칸으로 이어진다.
    /// 전투 안의 일은 BattleState가 맡고, 여기서는 전투를 만들고 결과를 받아 파티에 반영하기만 한다.
    ///
    /// 전투에서 이기면(마지막 전투 제외) 보상 카드 3장을 제시하고, 하나를 고를 때까지 다음 칸으로 갈 수 없다.
    /// </summary>
    public sealed class RunState
    {
        private readonly List<PartyMember> party;
        private readonly List<RunNode> nodes;
        private readonly Dictionary<int, PartyMember> membersByUnitId = new Dictionary<int, PartyMember>();
        private readonly List<RewardCard> cardPool;
        private readonly List<StatModifier> modifiers = new List<StatModifier>();
        private readonly List<UnitData> pendingExtraEnemies = new List<UnitData>();
        private readonly List<BattleRecord> records = new List<BattleRecord>();
        private GameRandom rng;
        private int restHealBonus;
        private BattleState activeBattle;
        private int[] hpBeforeBattle;
        private int defenseBeforeBattle;

        public IReadOnlyList<PartyMember> Party => party;
        public IReadOnlyList<RunNode> Nodes => nodes;

        /// <summary>현재 칸 번호 (0부터). 판이 끝나면 Nodes.Count.</summary>
        public int NodeIndex { get; private set; }

        public RunOutcome Outcome { get; private set; } = RunOutcome.Ongoing;

        /// <summary>지금 골라야 하는 보상 카드. 없으면 null.</summary>
        public IReadOnlyList<RewardCard> CurrentOffer { get; private set; }

        /// <summary>지금까지 고른 카드 (표시용).</summary>
        public List<RewardCard> ChosenCards { get; } = new List<RewardCard>();

        public IReadOnlyList<StatModifier> Modifiers => modifiers;

        /// <summary>회복소에서 실제로 회복하는 양 (카드 효과 반영).</summary>
        public int RestHealAmount => Math.Max(0, RunRules.RestHeal + restHealBonus);

        /// <summary>방어선. 건물이 맞을 때마다 깎이고 전투에서 전투로 이어진다. 0이 되면 판 패배.</summary>
        public int Defense { get; private set; } = RunRules.StartDefense;

        /// <summary>다음 전투에 추가될 적 (지연 대가).</summary>
        public IReadOnlyList<UnitData> PendingExtraEnemies => pendingExtraEnemies;

        public RunNode CurrentNode => NodeIndex < nodes.Count ? nodes[NodeIndex] : null;

        /// <summary>끝난 전투들의 기록 (플레이 기록용).</summary>
        public IReadOnlyList<BattleRecord> Records => records;

        /// <summary>전투가 진행 중이면 true. 전투 중에는 저장하지 않는다.</summary>
        public bool InBattle => activeBattle != null;

        public int TotalBattles => nodes.Count(n => n.Type == RunNodeType.Battle);

        /// <summary>현재 칸까지 포함해 몇 번째 전투인지 (표시용).</summary>
        public int CurrentBattleNumber =>
            nodes.Take(Math.Min(NodeIndex + 1, nodes.Count)).Count(n => n.Type == RunNodeType.Battle);

        /// <param name="rewardCards">보상 카드 목록. 비우면 보상 없이 진행한다.</param>
        /// <param name="seed">카드 뽑기 난수 시드. 같은 시드면 같은 카드가 나온다 (테스트, 이후 저장·불러오기용).</param>
        public RunState(IEnumerable<UnitData> partyData, IEnumerable<RunNode> runNodes,
            IEnumerable<RewardCard> rewardCards = null, int seed = 0)
        {
            party = partyData.Select(d => new PartyMember(d)).ToList();
            nodes = runNodes.ToList();
            cardPool = rewardCards?.ToList() ?? new List<RewardCard>();
            rng = new GameRandom(seed);

            if (party.Count == 0) throw new ArgumentException("아군이 없습니다.", nameof(partyData));
            if (nodes.Count == 0) throw new ArgumentException("칸이 없습니다.", nameof(runNodes));
        }

        /// <summary>현재 전투 칸의 전투를 만든다. 쓰러졌던 아군은 ReviveHp로 복귀한다.</summary>
        public BattleState StartBattle()
        {
            RunNode node = RequireNode(RunNodeType.Battle);
            if (activeBattle != null)
                throw new InvalidOperationException("이미 진행 중인 전투가 있습니다.");

            BattleSetup setup = node.Battle;
            if (setup.PlayerStarts.Count < party.Count)
                throw new InvalidOperationException($"아군 시작 위치가 {setup.PlayerStarts.Count}곳뿐인데 아군은 {party.Count}명입니다.");

            var state = new BattleState(BattleGrid.FromRows(setup.MapRows.ToArray()));
            state.SetObjective(setup.Objective);
            state.SetDefense(Defense);
            membersByUnitId.Clear();
            hpBeforeBattle = party.Select(m => m.Hp).ToArray();
            defenseBeforeBattle = Defense;

            for (int i = 0; i < party.Count; i++)
            {
                PartyMember member = party[i];
                int hp = member.IsDown ? Math.Min(RunRules.ReviveHp, member.MaxHp) : member.Hp;
                Unit unit = state.SpawnUnit(member.Data, Team.Player, setup.PlayerStarts[i], hp);
                membersByUnitId[unit.Id] = member;
            }

            foreach (UnitPlacement building in setup.Buildings)
                state.SpawnUnit(building.Data, Team.Neutral, building.Pos);
            foreach (GridPos barrel in setup.Barrels)
                state.SpawnUnit(RunRules.Barrel, Team.Neutral, barrel);
            foreach (Rockfall rockfall in setup.Rockfalls)
                state.AddRockfall(rockfall);

            // 중요 인물은 파티가 아니므로 카드 효과(아군 강화)를 받지 않고, 체력도 다음 전투로 이어지지 않는다
            if (setup.Vip != null)
                state.SpawnUnit(setup.Vip.Data, Team.Player, setup.Vip.Pos);

            // 적에게도 카드 대가(적 강화)가 적용된다
            foreach (UnitPlacement enemy in setup.Enemies)
                state.SpawnUnit(StatCalculator.Apply(enemy.Data, Team.Enemy, modifiers), Team.Enemy, enemy.Pos);

            // 지연 대가: 이번 전투에만 추가되는 적
            foreach (UnitData extra in pendingExtraEnemies)
            {
                GridPos? spot = FindExtraEnemySpot(state);
                if (spot.HasValue)
                    state.SpawnUnit(StatCalculator.Apply(extra, Team.Enemy, modifiers), Team.Enemy, spot.Value);
            }
            pendingExtraEnemies.Clear();

            foreach (Reinforcement r in setup.Reinforcements)
                state.AddReinforcement(new Reinforcement(r.Turn, StatCalculator.Apply(r.Data, Team.Enemy, modifiers), r.Pos));

            activeBattle = state;
            return state;
        }

        /// <summary>끝난 전투의 결과를 반영하고 다음 칸으로 간다. 패배하면 판이 끝난다.</summary>
        /// <param name="turns">전투에 걸린 턴 수 (플레이 기록용)</param>
        public void FinishBattle(BattleState battle, int turns = 0)
        {
            if (battle == null || battle != activeBattle)
                throw new InvalidOperationException("진행 중인 전투가 아닙니다.");
            if (battle.Outcome == BattleOutcome.Ongoing)
                throw new InvalidOperationException("아직 끝나지 않은 전투입니다.");

            foreach (KeyValuePair<int, PartyMember> pair in membersByUnitId)
                pair.Value.Hp = Math.Max(0, battle.FindUnit(pair.Key).Hp);
            if (battle.Defense.HasValue)
                Defense = battle.Defense.Value;

            records.Add(new BattleRecord
            {
                battleNumber = CurrentBattleNumber,
                won = battle.Outcome == BattleOutcome.PlayerWon,
                turns = turns,
                enemyCount = battle.Units.Count(u => u.Team == Team.Enemy),
                objective = battle.Objective.Type.ToString(),
                defenseBefore = defenseBeforeBattle,
                defenseAfter = Defense,
                partyHpBefore = hpBeforeBattle ?? Array.Empty<int>(),
                partyHpAfter = party.Select(m => m.Hp).ToArray()
            });

            membersByUnitId.Clear();
            activeBattle = null;

            if (battle.Outcome == BattleOutcome.PlayerLost)
            {
                Outcome = RunOutcome.Lost;
                return;
            }

            Advance();

            // 마지막 전투가 아니면 보상 카드 제시
            if (Outcome == RunOutcome.Ongoing && cardPool.Count > 0)
            {
                List<RewardCard> offer = CardOffer.Draw(cardPool, rng);
                if (offer.Count > 0)
                    CurrentOffer = offer;
            }
        }

        /// <summary>보상 카드 하나를 고른다. 이득과 대가가 모두 적용된다.</summary>
        public void ChooseCard(int index)
        {
            if (CurrentOffer == null)
                throw new InvalidOperationException("고를 카드가 없습니다.");
            if (index < 0 || index >= CurrentOffer.Count)
                throw new ArgumentOutOfRangeException(nameof(index));

            RewardCard card = CurrentOffer[index];
            foreach (RunEffect effect in card.Benefits.Concat(card.Costs))
                ApplyEffect(effect);

            ChosenCards.Add(card);
            CurrentOffer = null;
        }

        private void ApplyEffect(RunEffect effect)
        {
            switch (effect.Type)
            {
                case EffectType.StatBoost:
                    modifiers.Add(effect.Modifier);
                    RecalculateParty();
                    break;

                case EffectType.HealAllNow:
                    foreach (PartyMember member in party)
                        member.Hp = Math.Min(member.MaxHp, Math.Max(0, member.Hp) + effect.Amount);
                    break;

                case EffectType.RestHealDelta:
                    restHealBonus += effect.Amount;
                    break;

                case EffectType.ExtraEnemyNextBattle:
                    for (int i = 0; i < effect.Amount; i++)
                        pendingExtraEnemies.Add(effect.Enemy);
                    break;

                case EffectType.DefenseDelta:
                    Defense = Math.Max(1, Math.Min(RunRules.MaxDefense, Defense + effect.Amount));
                    break;
            }
        }

        /// <summary>
        /// 능력치 수정 후 파티 수치를 다시 계산한다.
        /// 최대 체력이 오르면 현재 체력도 같이 오르고(쓰러진 아군 제외), 내려가면 새 최대치에 맞춰 깎인다.
        /// </summary>
        private void RecalculateParty()
        {
            foreach (PartyMember member in party)
            {
                int oldMax = member.MaxHp;
                member.Data = StatCalculator.Apply(member.BaseData, Team.Player, modifiers);
                int gained = member.MaxHp - oldMax;

                if (gained > 0 && !member.IsDown)
                    member.Hp += gained;
                member.Hp = Math.Min(member.Hp, member.MaxHp);
            }
        }

        /// <summary>추가 적을 놓을 빈 칸: 맵 위쪽 줄부터, 왼쪽부터 찾는다 (결과가 항상 같도록).</summary>
        private static GridPos? FindExtraEnemySpot(BattleState state)
        {
            BattleGrid grid = state.Grid;
            for (int y = grid.Height - 1; y >= grid.Height / 2; y--)
                for (int x = 0; x < grid.Width; x++)
                {
                    var pos = new GridPos(x, y);
                    if (grid.GetTile(pos).IsWalkable && !state.IsOccupied(pos))
                        return pos;
                }
            return null;
        }

        /// <summary>회복소: 아군 전원 RestHealAmount만큼 회복 (쓰러진 아군도 회복해서 일어난다).</summary>
        public void Rest()
        {
            RequireNode(RunNodeType.Rest);

            foreach (PartyMember member in party)
                member.Hp = Math.Min(member.MaxHp, Math.Max(0, member.Hp) + RestHealAmount);

            Advance();
        }

        private RunNode RequireNode(RunNodeType type)
        {
            if (Outcome != RunOutcome.Ongoing)
                throw new InvalidOperationException("이미 끝난 판입니다.");
            if (CurrentOffer != null)
                throw new InvalidOperationException("보상 카드를 먼저 골라야 합니다.");
            RunNode node = CurrentNode;
            if (node == null || node.Type != type)
                throw new InvalidOperationException($"지금 칸은 {type}이(가) 아닙니다.");
            return node;
        }

        // ---------- 저장과 복원 ----------

        /// <summary>지금 상태를 저장 데이터로. 전투 중에는 저장할 수 없다 (칸 단위 저장).</summary>
        public RunSaveData ToSaveData(string runId)
        {
            if (activeBattle != null)
                throw new InvalidOperationException("전투 중에는 저장하지 않습니다.");

            return new RunSaveData
            {
                runId = runId ?? "",
                nodeIndex = NodeIndex,
                outcome = (int)Outcome,
                rngState = rng.State,
                restHealBonus = restHealBonus,
                defense = Defense,
                partyHp = party.Select(m => m.Hp).ToArray(),
                modifiers = modifiers.Select(m => new ModifierSave
                {
                    team = (int)m.Team,
                    unitName = m.UnitName ?? "",
                    stat = (int)m.Stat,
                    amount = m.Amount
                }).ToArray(),
                pendingExtraEnemies = pendingExtraEnemies.Select(e => e.Name).ToArray(),
                chosenCards = ChosenCards.Select(c => cardPool.IndexOf(c)).ToArray(),
                currentOffer = CurrentOffer?.Select(c => cardPool.IndexOf(c)).ToArray() ?? Array.Empty<int>(),
                records = records.ToArray()
            };
        }

        /// <summary>
        /// 기획 데이터(파티·칸·카드 목록)로 판을 다시 만든 뒤 저장 데이터를 덮어쓴다.
        /// 저장 데이터가 지금 기획 데이터와 맞지 않으면 InvalidOperationException.
        /// </summary>
        /// <param name="findUnit">이름으로 유닛 데이터 찾기 (다음 전투 추가 적 복원용)</param>
        public static RunState Restore(IEnumerable<UnitData> partyData, IEnumerable<RunNode> runNodes,
            IEnumerable<RewardCard> rewardCards, RunSaveData save, Func<string, UnitData> findUnit)
        {
            if (save == null) throw new ArgumentNullException(nameof(save));
            if (save.version != RunSaveData.CurrentVersion)
                throw new InvalidOperationException($"저장 형식 버전이 다릅니다 ({save.version} ≠ {RunSaveData.CurrentVersion}).");

            var run = new RunState(partyData, runNodes, rewardCards);

            if (save.partyHp == null || save.partyHp.Length != run.party.Count)
                throw new InvalidOperationException("저장된 파티 인원이 지금 판 구성과 다릅니다.");
            if (save.nodeIndex < 0 || save.nodeIndex > run.nodes.Count)
                throw new InvalidOperationException("저장된 칸 번호가 판 구성 범위를 벗어났습니다.");

            run.NodeIndex = save.nodeIndex;
            run.Outcome = (RunOutcome)save.outcome;
            run.rng = GameRandom.FromState(save.rngState);
            run.restHealBonus = save.restHealBonus;
            if (save.defense < 0 || save.defense > RunRules.MaxDefense)
                throw new InvalidOperationException($"저장된 방어선 {save.defense}이(가) 범위를 벗어났습니다.");
            run.Defense = save.defense;

            foreach (ModifierSave m in save.modifiers ?? Array.Empty<ModifierSave>())
                run.modifiers.Add(new StatModifier((Team)m.team,
                    string.IsNullOrEmpty(m.unitName) ? null : m.unitName, (StatType)m.stat, m.amount));

            // 저장된 체력을 그대로 쓰기 위해, 체력 보정 없이 수치만 다시 계산한다
            for (int i = 0; i < run.party.Count; i++)
            {
                PartyMember member = run.party[i];
                member.Data = StatCalculator.Apply(member.BaseData, Team.Player, run.modifiers);
                member.Hp = Math.Max(0, Math.Min(save.partyHp[i], member.MaxHp));
            }

            foreach (string name in save.pendingExtraEnemies ?? Array.Empty<string>())
                run.pendingExtraEnemies.Add(findUnit?.Invoke(name)
                    ?? throw new InvalidOperationException($"저장된 추가 적 '{name}'을(를) 찾을 수 없습니다."));

            run.ChosenCards.AddRange((save.chosenCards ?? Array.Empty<int>()).Select(run.CardAt));
            if (save.currentOffer != null && save.currentOffer.Length > 0)
                run.CurrentOffer = save.currentOffer.Select(run.CardAt).ToList();

            run.records.AddRange(save.records ?? Array.Empty<BattleRecord>());
            return run;
        }

        /// <summary>판이 끝났을 때 남길 플레이 기록 한 줄.</summary>
        public RunLogEntry ToLogEntry(string runId, string finishedAt)
        {
            return new RunLogEntry
            {
                finishedAt = finishedAt ?? "",
                runId = runId ?? "",
                result = Outcome.ToString(),
                battlesWon = records.Count(r => r.won),
                totalBattles = TotalBattles,
                chosenCards = ChosenCards.Select(c => c.Name).ToArray(),
                battles = records.ToArray(),
                finalPartyHp = party.Select(m => m.Hp).ToArray(),
                finalDefense = Defense
            };
        }

        private RewardCard CardAt(int index)
        {
            if (index < 0 || index >= cardPool.Count)
                throw new InvalidOperationException($"저장된 카드 번호 {index}가 카드 목록 범위를 벗어났습니다.");
            return cardPool[index];
        }

        private void Advance()
        {
            NodeIndex++;
            if (NodeIndex >= nodes.Count)
                Outcome = RunOutcome.Won;
        }
    }
}
