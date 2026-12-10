using System.Runtime.CompilerServices;

// 테스트에서 내부 상태 변경(ApplyDamage 등)을 직접 써서 상황을 간단히 만들 수 있게 한다.
// 게임 코드(View)에는 공개하지 않는다.
[assembly: InternalsVisibleTo("TBR.Tests.EditMode")]
