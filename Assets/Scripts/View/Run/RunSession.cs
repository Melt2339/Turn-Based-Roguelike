using TBR.Logic.Run;
using UnityEngine;

namespace TBR.View.Run
{
    /// <summary>
    /// 씬을 다시 불러와도 유지되는 현재 판.
    ///
    /// 이 프로젝트는 Play 시작 시 static 값을 초기화하지 않는 설정(Enter Play Mode Options, Domain Reload 꺼짐)이라,
    /// 아래 초기화가 없으면 Play를 껐다 켜도 이전 판이 그대로 남는다.
    /// </summary>
    public static class RunSession
    {
        public static RunState Current { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Current = null;
        }
    }
}
