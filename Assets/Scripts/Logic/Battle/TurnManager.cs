using System;
using TBR.Logic.Units;

namespace TBR.Logic.Battle
{
    public enum TurnPhase
    {
        NotStarted,
        Player,
        Enemy
    }

    /// <summary>플레이어 턴 → 적 턴 → 다음 턴 번호의 플레이어 턴 순서로 진행한다.</summary>
    public sealed class TurnManager
    {
        private readonly BattleState state;

        public int TurnNumber { get; private set; }
        public TurnPhase Phase { get; private set; } = TurnPhase.NotStarted;

        /// <summary>새 단계가 시작될 때 (단계, 턴 번호).</summary>
        public event Action<TurnPhase, int> PhaseStarted;

        public TurnManager(BattleState state)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
        }

        public void StartBattle()
        {
            if (Phase != TurnPhase.NotStarted)
                throw new InvalidOperationException("전투가 이미 시작되었습니다.");

            TurnNumber = 1;
            BeginPhase(TurnPhase.Player);
        }

        public void EndPlayerTurn()
        {
            if (Phase != TurnPhase.Player)
                throw new InvalidOperationException($"플레이어 턴이 아닙니다. 현재: {Phase}");

            BeginPhase(TurnPhase.Enemy);
        }

        public void EndEnemyTurn()
        {
            if (Phase != TurnPhase.Enemy)
                throw new InvalidOperationException($"적 턴이 아닙니다. 현재: {Phase}");

            TurnNumber++;
            BeginPhase(TurnPhase.Player);
        }

        private void BeginPhase(TurnPhase phase)
        {
            Phase = phase;
            state.ResetTurnFlags(phase == TurnPhase.Player ? Team.Player : Team.Enemy);
            PhaseStarted?.Invoke(phase, TurnNumber);
        }
    }
}
