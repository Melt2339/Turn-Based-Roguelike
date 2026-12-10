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

        public RunState CreateRun()
        {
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

            return new RunState(party.Select(p => p.ToData()), runNodes);
        }
    }
}
