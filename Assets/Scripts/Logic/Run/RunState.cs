using System;
using System.Collections.Generic;
using System.Linq;
using TBR.Logic.Battle;
using TBR.Logic.Grid;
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
    /// </summary>
    public sealed class RunState
    {
        private readonly List<PartyMember> party;
        private readonly List<RunNode> nodes;
        private readonly Dictionary<int, PartyMember> membersByUnitId = new Dictionary<int, PartyMember>();
        private BattleState activeBattle;

        public IReadOnlyList<PartyMember> Party => party;
        public IReadOnlyList<RunNode> Nodes => nodes;

        /// <summary>현재 칸 번호 (0부터). 판이 끝나면 Nodes.Count.</summary>
        public int NodeIndex { get; private set; }

        public RunOutcome Outcome { get; private set; } = RunOutcome.Ongoing;

        public RunNode CurrentNode => NodeIndex < nodes.Count ? nodes[NodeIndex] : null;

        public int TotalBattles => nodes.Count(n => n.Type == RunNodeType.Battle);

        /// <summary>현재 칸까지 포함해 몇 번째 전투인지 (표시용).</summary>
        public int CurrentBattleNumber =>
            nodes.Take(Math.Min(NodeIndex + 1, nodes.Count)).Count(n => n.Type == RunNodeType.Battle);

        public RunState(IEnumerable<UnitData> partyData, IEnumerable<RunNode> runNodes)
        {
            party = partyData.Select(d => new PartyMember(d)).ToList();
            nodes = runNodes.ToList();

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
            membersByUnitId.Clear();

            for (int i = 0; i < party.Count; i++)
            {
                PartyMember member = party[i];
                int hp = member.IsDown ? RunRules.ReviveHp : member.Hp;
                Unit unit = state.SpawnUnit(member.Data, Team.Player, setup.PlayerStarts[i], hp);
                membersByUnitId[unit.Id] = member;
            }

            foreach (UnitPlacement enemy in setup.Enemies)
                state.SpawnUnit(enemy.Data, Team.Enemy, enemy.Pos);

            activeBattle = state;
            return state;
        }

        /// <summary>끝난 전투의 결과를 반영하고 다음 칸으로 간다. 패배하면 판이 끝난다.</summary>
        public void FinishBattle(BattleState battle)
        {
            if (battle == null || battle != activeBattle)
                throw new InvalidOperationException("진행 중인 전투가 아닙니다.");
            if (battle.Outcome == BattleOutcome.Ongoing)
                throw new InvalidOperationException("아직 끝나지 않은 전투입니다.");

            foreach (KeyValuePair<int, PartyMember> pair in membersByUnitId)
                pair.Value.Hp = Math.Max(0, battle.FindUnit(pair.Key).Hp);

            membersByUnitId.Clear();
            activeBattle = null;

            if (battle.Outcome == BattleOutcome.PlayerLost)
                Outcome = RunOutcome.Lost;
            else
                Advance();
        }

        /// <summary>회복소: 아군 전원 RestHeal만큼 회복 (쓰러진 아군도 회복해서 일어난다).</summary>
        public void Rest()
        {
            RequireNode(RunNodeType.Rest);

            foreach (PartyMember member in party)
                member.Hp = Math.Min(member.MaxHp, Math.Max(0, member.Hp) + RunRules.RestHeal);

            Advance();
        }

        private RunNode RequireNode(RunNodeType type)
        {
            if (Outcome != RunOutcome.Ongoing)
                throw new InvalidOperationException("이미 끝난 판입니다.");
            RunNode node = CurrentNode;
            if (node == null || node.Type != type)
                throw new InvalidOperationException($"지금 칸은 {type}이(가) 아닙니다.");
            return node;
        }

        private void Advance()
        {
            NodeIndex++;
            if (NodeIndex >= nodes.Count)
                Outcome = RunOutcome.Won;
        }
    }
}
