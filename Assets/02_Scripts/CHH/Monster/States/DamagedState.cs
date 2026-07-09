using System.Collections;
using UnityEngine;

public class DamagedState : IMonsterState
{
    private Coroutine _blinkCoroutine;
    private float _timer;

    public void Enter(MonsterController controller)
    {
        controller.Movement.IsLocked = true; // 이동 잠금
        _timer = 0f;
    }

    public void Update(MonsterController controller)
    {
        _timer += Time.deltaTime;
        if (_timer >= controller.Data.BlinkTime) // 경직 시간
        {
            controller.ReturnToAppropriateState();
        }
    }

    public void Exit(MonsterController controller)
    {
        // 상태 종료 시 깜빡임 중지 및 렌더러 활성화
        controller.Movement.IsLocked = false;
        if (_blinkCoroutine != null)
        {
            controller.StopCoroutine(_blinkCoroutine);
            _blinkCoroutine = null;
        }

        MeshRenderer mr = controller.GetComponentInChildren<MeshRenderer>();
        if (mr != null)
        {
            mr.enabled = true; // 확실히 보이게 복원
        }
    }


}