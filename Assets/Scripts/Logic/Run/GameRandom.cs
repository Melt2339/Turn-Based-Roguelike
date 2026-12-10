using System;

namespace TBR.Logic.Run
{
    /// <summary>
    /// 상태를 숫자 하나로 저장·복원할 수 있는 난수 생성기 (xorshift32).
    /// System.Random은 내부 상태를 꺼낼 수 없어서, 불러온 판에서 "같은 다음 카드"를 낼 수 없다.
    /// </summary>
    public sealed class GameRandom
    {
        public uint State { get; private set; }

        public GameRandom(int seed)
        {
            State = seed == 0 ? 0x9E3779B9u : unchecked((uint)seed);
            NextUInt(); // 작은 시드값의 첫 결과가 한쪽으로 쏠리지 않게 한 번 섞는다
        }

        private GameRandom(uint state, bool _)
        {
            State = state == 0 ? 0x9E3779B9u : state;
        }

        /// <summary>저장해 둔 상태에서 이어서 만든다.</summary>
        public static GameRandom FromState(uint state) => new GameRandom(state, true);

        /// <summary>0 이상 maxExclusive 미만의 정수.</summary>
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            return (int)(NextUInt() % (uint)maxExclusive);
        }

        private uint NextUInt()
        {
            uint x = State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            State = x;
            return x;
        }
    }
}
