using UnityEngine;

public class PatrolState : IMonsterState
{
    private Vector3 _targetPos;
    private float _patrolTimer;

    public void Enter(MonsterController controller)
    {
        _targetPos = controller.Movement.GetPatrolDest();
        _patrolTimer = 0f;
    }

    public void Update(MonsterController controller)
    {
        if (controller.Targeting.Target != null)
        {
            controller.ChangeState(MonsterState.CHASE);
            return;
        }

        _patrolTimer += Time.deltaTime;
        controller.Movement.MoveTo(_targetPos, controller.Data.MoveSpeed);
        if (controller.Movement.GetDistance(_targetPos) < 0.5f || _patrolTimer >= controller.Data.PatrolTime)
        {
            controller.ChangeState(MonsterState.IDLE);
        }
    }

    public void Exit(MonsterController controller)
    {
    }
}