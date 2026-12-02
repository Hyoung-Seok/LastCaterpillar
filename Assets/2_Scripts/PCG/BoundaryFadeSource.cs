using UnityEngine;

// 경계 차단벽(Custom/BoundaryWall) 근접 페이드의 기준점.
// 플레이어(탱크) 오브젝트에 붙이면 매 프레임 위치를 전역 셰이더 값으로 넣는다.
// 전역 값이라 벽 머티리얼·인스턴스가 몇 개든 한 번만 갱신하면 됨.
public class BoundaryFadeSource : MonoBehaviour
{
    private static readonly int FadeCenterId = Shader.PropertyToID("_BoundaryFadeCenter");

    private void LateUpdate()
    {
        Shader.SetGlobalVector(FadeCenterId, transform.position);
    }
}
