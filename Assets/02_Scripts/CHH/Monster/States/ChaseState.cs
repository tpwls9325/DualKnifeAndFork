using UnityEngine;

public class ChaseState : IMonsterState
{
    private Vector3 _originPos;
    private bool _isReturning;
    private float _chaseTimer;

    private float _raycastDistance = 1f; // 레이캐스트  거리

    public void Enter(MonsterController controller)
    {
        _originPos = controller.Movement.GetStartPos();
        _isReturning = false;
        _chaseTimer = 0f;
    }

    public void Update(MonsterController controller)
    {
        _chaseTimer += Time.deltaTime;

        if (controller.Targeting.Target == null)
        {
            _isReturning = true;
        }
        else
        {
            float distanceToTarget = controller.Movement.GetDistance(
                controller.Targeting.Target.transform.position);

            if (distanceToTarget > controller.Data.ChaseRange * 1.3f
                || _chaseTimer > controller.Data.ChaseTime)
            {
                _isReturning = true;
            }
            else if (distanceToTarget <= controller.Data.AttackRange)
            {
                controller.ChangeState(MonsterState.COMBAT);
                return;
            }
            else
            {
                // 추격 중일 때만 벽 감지
                Vector3 moveDir = (controller.Targeting.Target.transform.position
                                 - controller.transform.position).normalized;

                if (Physics.Raycast(
                    controller.transform.position + Vector3.up * 0.5f,
                    moveDir,
                    out RaycastHit hit,
                    _raycastDistance))
                {
                    if (hit.collider.gameObject.layer == LayerMask.NameToLayer("Ground"))
                    {
                        _isReturning = true;
                    }
                    else
                    {
                        _isReturning = false;
                        controller.Movement.MoveTo(
                            controller.Targeting.Target.transform.position,
                            controller.Data.ChaseSpeed);
                        return;
                    }
                }
                else
                {
                    _isReturning = false;
                    controller.Movement.MoveTo(
                        controller.Targeting.Target.transform.position,
                        controller.Data.ChaseSpeed);
                    return;
                }
            }
        }

        if (_isReturning)
        {
            // 복귀 중에도 타겟이 공격 범위 안에 들어오면 전투 전환
            if (controller.Targeting.Target != null)
            {
                float distanceToTarget = controller.Movement.GetDistance(
                    controller.Targeting.Target.transform.position);

                if (distanceToTarget <= controller.Data.AttackRange)
                {
                    controller.ChangeState(MonsterState.COMBAT);
                    return;
                }

                // 타겟이 다시 추격 범위 안에 들어오면 추격 재개
                if (distanceToTarget <= controller.Data.ChaseRange)
                {
                    _isReturning = false;
                    _chaseTimer = 0f; // 추격 타이머 리셋
                    return;
                }
            }

            float distanceToOrigin = controller.Movement.GetDistance(_originPos);
            if (distanceToOrigin < 0.1f)
            {
                controller.ChangeState(MonsterState.PATROL);
                return;
            }

            controller.Movement.MoveTo(_originPos, controller.Data.MoveSpeed);
        }
    }

    public void Exit(MonsterController controller)
    {
    }
}