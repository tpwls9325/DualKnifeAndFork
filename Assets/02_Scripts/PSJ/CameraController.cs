using UnityEngine;
using Unity.Cinemachine;

public class CameraController : MonoBehaviour
{
    private CinemachineCamera _vcam;

    [Header("Settings")]
    [SerializeField] private float _lookAheadAmount = 2.0f;
    [SerializeField] private float _smoothSpeed = 5.0f;

    void Awake()
    {
        _vcam = GetComponent<CinemachineCamera>();
    }

    void Update()
    {
        // 1. 현재 카메라가 쫓고 있는 타겟 확인
        Transform target = _vcam.Follow;
        if (target == null) return;

        // 2. 타겟에서 PlayerBase를 가져옴 (캐릭터가 바뀌어도 대응 가능)
        // PlayerBase.cs에 public int MoveDirection { get; private set; } 혹은 프로퍼티가 있어야 합니다.
        if (target.TryGetComponent<PlayerBase>(out var player))
        {
            // 3. Body 스테이지 컴포넌트 가져오기 (시네머신 3 방식)
            var followComponent = _vcam.GetCinemachineComponent(CinemachineCore.Stage.Body) as CinemachineFollow;

            if (followComponent != null)
            {
                // 4. 이동 방향에 따른 오프셋 계산
                float moveDir = player.LastDirection;

                Vector3 currentOffset = followComponent.FollowOffset;
                Vector3 targetOffset = new Vector3(moveDir * _lookAheadAmount, currentOffset.y, -10f);

                // 부드러운 이동 적용
                followComponent.FollowOffset = Vector3.Lerp(currentOffset, targetOffset, Time.deltaTime * _smoothSpeed);
            }
        }
    }
}
