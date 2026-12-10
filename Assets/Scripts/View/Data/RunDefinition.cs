using System;
using System.Linq;
using TBR.Logic.Run;
using UnityEngine;

namespace TBR.View.Data
{
    /// <summary>한 판의 기획 데이터: 시작 파티와 칸 순서(전투·회복소).</summary>
    [CreateAssetMenu(fileName = "Run_", menuName = "TBR/Run Definition")]
    public class RunDefinition : ScriptableObject
    {
        [Serializable]
        public struct NodeEntry
        {
            public RunNodeType type;

            [Tooltip("type이 Battle일 때만 사용")]
            public BattleDefinition battle;
        }

        [SerializeField] private UnitDefinition[] party = Array.Empty<UnitDefinition>();
        [SerializeField] private NodeEntry[] nodes = Array.Empty<NodeEntry>();

        [Tooltip("전투 승리 후 제시할 보상 카드 후보")]
        [SerializeField] private RewardCardDefinition[] cardPool = Array.Empty<RewardCardDefinition>();

        [Tooltip("0이면 매번 다른 카드. 0이 아니면 항상 같은 카드 순서 (버그 재현·테스트용)")]
        [SerializeField] private int fixedSeed;

        public RunState CreateRun()
        {
            if (cardPool.Any(c => c == null))
                throw new InvalidOperationException($"{name}: Card Pool에 비어 있는 칸이 있습니다.");

            if (party.Any(p => p == null))
                throw new InvalidOperationException($"{name}: Party에 비어 있는 칸이 있습니다.");

            var runNodes = nodes.Select((entry, i) =>
            {
                if (entry.type == RunNodeType.Rest)
                    return RunNode.ForRest();
                if (entry.battle == null)
                    throw new InvalidOperationException($"{name}: Nodes {i}번 전투 칸에 Battle이 비어 있습니다.");
                return RunNode.ForBattle(entry.battle.ToSetup());
            }).ToList();

            int seed = fixedSeed != 0 ? fixedSeed : Environment.TickCount;
            return new RunState(party.Select(p => p.ToData()), runNodes, cardPool.Select(c => c.ToCard()), seed);
        }
    }
}
