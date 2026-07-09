using UnityEngine;
using System.Collections;

public class IdleState : IMonsterState
{
    private float _timer;

    public void Enter(MonsterController controller)
    {
        _timer = 0f;
    }

    public void Update(MonsterController controller)
    {
        if (controller.Targeting.Target != null)
        {
            controller.ChangeState(MonsterState.CHASE);
            return;
        }

        _timer += Time.deltaTime;
        if (_timer >= controller.Data.IdleTime)
        {
            controller.ChangeState(MonsterState.PATROL);
        }
    }

    public void Exit(MonsterController controller)
    {
    }
}