using System;
using System.Collections.Generic;
using System.Linq;
using TBR.Logic.Rewards;
using TBR.Logic.Run;
using TBR.Logic.Units;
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

        /// <summary>저장 파일에 남기는 판 구성 이름. 다른 구성의 저장은 불러오지 않는다.</summary>
        public string RunId => name;

        public RunState CreateRun()
        {
            Validate();
            int seed = fixedSeed != 0 ? fixedSeed : Environment.TickCount;
            return new RunState(PartyData(), BuildNodes(), Cards(), seed);
        }

        /// <summary>저장 데이터로 판을 이어서 만든다. 맞지 않는 저장이면 InvalidOperationException.</summary>
        public RunState Restore(RunSaveData save)
        {
            Validate();
            if (save.runId != RunId)
                throw new InvalidOperationException($"다른 판 구성의 저장입니다 ('{save.runId}' ≠ '{RunId}').");
            return RunState.Restore(PartyData(), BuildNodes(), Cards(), save, FindUnit);
        }

        private void Validate()
        {
            if (cardPool.Any(c => c == null))
                throw new InvalidOperationException($"{name}: Card Pool에 비어 있는 칸이 있습니다.");
            if (party.Any(p => p == null))
                throw new InvalidOperationException($"{name}: Party에 비어 있는 칸이 있습니다.");
        }

        private IEnumerable<UnitData> PartyData() => party.Select(p => p.ToData());

        private IEnumerable<RewardCard> Cards() => cardPool.Select(c => c.ToCard());

        private List<RunNode> BuildNodes()
        {
            return nodes.Select((entry, i) =>
            {
                if (entry.type == RunNodeType.Rest)
                    return RunNode.ForRest();
                if (entry.battle == null)
                    throw new InvalidOperationException($"{name}: Nodes {i}번 전투 칸에 Battle이 비어 있습니다.");
                return RunNode.ForBattle(entry.battle.ToSetup());
            }).ToList();
        }

        /// <summary>저장된 '다음 전투 추가 적' 이름을 유닛 데이터로 되돌린다. 카드에 나오는 적만 대상.</summary>
        private UnitData FindUnit(string unitName)
        {
            return Cards()
                .SelectMany(c => c.Benefits.Concat(c.Costs))
                .Where(e => e.Type == EffectType.ExtraEnemyNextBattle && e.Enemy != null)
                .Select(e => e.Enemy)
                .FirstOrDefault(u => u.Name == unitName);
        }
    }
}
