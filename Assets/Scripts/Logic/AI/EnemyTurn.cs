using TBR.Logic.Battle;

namespace TBR.Logic.AI
{
    /// <summary>
    /// 적 턴 한 번의 진행 순서.
    ///   1. 지난 턴에 예고한 공격 실행
    ///   2. 이번 턴 낙석 (적이 움직이기 전: 플레이어가 밀어 넣은 적도 맞는다)
    ///   3. 승패가 안 났으면 각 적이 이동하고 다음 공격 예고
    ///   4. 이번 턴 증원 등장
    /// 모든 변화는 BattleState 이벤트로 나가므로 View는 쌓인 연출을 순서대로 재생하기만 하면 된다.
    /// </summary>
    public static class EnemyTurn
    {
        public static void Execute(BattleState state)
        {
            state.ResolveIntents();
            state.ResolveRockfalls();

            if (state.Outcome == BattleOutcome.Ongoing)
                EnemyAI.PlanTurn(state, allowMove: true);

            // 증원은 예고를 마친 뒤 등장한다 (등장한 턴에는 공격 예고 없음)
            state.SpawnReinforcements();
        }

        /// <summary>전투 시작 시: 이동 없이 예고만 한다.</summary>
        public static void PlanOpening(BattleState state)
        {
            EnemyAI.PlanTurn(state, allowMove: false);
        }
    }
}
