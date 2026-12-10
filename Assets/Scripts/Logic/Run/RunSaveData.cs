using System;

namespace TBR.Logic.Run
{
    /// <summary>
    /// 한 판 저장 데이터. 판 구성(파티, 칸, 카드 목록)은 기획 데이터(RunDefinition)에서 다시 만들고,
    /// 여기에는 "진행하면서 바뀐 것"만 담는다. JSON으로 바꾸기 쉽게 public 필드만 쓴다.
    ///
    /// 전투 도중 상태는 저장하지 않는다. 칸이 바뀔 때만 저장하므로, 전투 중에 끄면 그 전투를 처음부터 다시 한다.
    /// </summary>
    [Serializable]
    public class RunSaveData
    {
        /// <summary>저장 형식이 바뀌면 올린다. 다른 버전의 저장은 불러오지 않는다.</summary>
        public const int CurrentVersion = 3; // 2: 6-4a 수치 개편, 3: 방어선 추가

        public int version = CurrentVersion;

        /// <summary>어떤 판 구성(RunDefinition)으로 시작했는지. 다르면 불러오지 않는다.</summary>
        public string runId = "";

        public int nodeIndex;
        public int outcome;
        public uint rngState;
        public int restHealBonus;
        public int defense = RunRules.StartDefense;

        public int[] partyHp = Array.Empty<int>();
        public ModifierSave[] modifiers = Array.Empty<ModifierSave>();
        public string[] pendingExtraEnemies = Array.Empty<string>();

        /// <summary>카드 목록(cardPool) 안의 번호.</summary>
        public int[] chosenCards = Array.Empty<int>();

        /// <summary>아직 고르지 않은 보상 카드. 비어 있으면 없음.</summary>
        public int[] currentOffer = Array.Empty<int>();

        public BattleRecord[] records = Array.Empty<BattleRecord>();
    }

    [Serializable]
    public class ModifierSave
    {
        public int team;
        public string unitName = "";
        public int stat;
        public int amount;
    }

    /// <summary>전투 하나의 기록 (밸런스 조정용 플레이 기록에도 쓴다).</summary>
    [Serializable]
    public class BattleRecord
    {
        public int battleNumber;
        public bool won;
        public int turns;
        public int enemyCount;
        public string objective = "";
        public int defenseBefore;
        public int defenseAfter;
        public int[] partyHpBefore = Array.Empty<int>();
        public int[] partyHpAfter = Array.Empty<int>();
    }

    /// <summary>한 판이 끝났을 때 남기는 플레이 기록 한 줄.</summary>
    [Serializable]
    public class RunLogEntry
    {
        public string finishedAt = "";
        public string runId = "";
        public string result = "";
        public int battlesWon;
        public int totalBattles;
        public string[] chosenCards = Array.Empty<string>();
        public BattleRecord[] battles = Array.Empty<BattleRecord>();
        public int[] finalPartyHp = Array.Empty<int>();
        public int finalDefense;
    }
}
