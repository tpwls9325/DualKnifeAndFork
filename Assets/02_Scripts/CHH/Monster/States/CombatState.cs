// CombatState.cs
using UnityEngine;
using System.Collections;

public class CombatState : IMonsterState
{
    private Coroutine _attackRoutine;

    public void Enter(MonsterController controller)
    {
        controller.Movement.IsLocked = true;
    }

    public void Update(MonsterController controller)
    {
        if (controller == null || controller.Targeting == null || controller.Combat == null)
            return;

        if (controller.Combat.IsAttacking)
        {
            return;
        }


        if (controller.Targeting.Target == null)
        {
            controller.ChangeState(MonsterState.IDLE);
            return;
        }

        float distanceToTarget = controller.Movement.GetDistance(
            controller.Targeting.Target.transform.position);

        if (distanceToTarget >= controller.Data.AttackRange * 1.2f)
        {
            controller.ChangeState(MonsterState.CHASE);
            return;
        }

        if (controller.Combat.CanAttack() && _attackRoutine == null)
        {
            _attackRoutine = controller.StartCoroutine(AttackRoutine(controller));
        }
    }

    public void Exit(MonsterController controller)
    {
        if (_attackRoutine != null)
        {
            controller.StopCoroutine(_attackRoutine);
            _attackRoutine = null;
            controller.Combat.IsAttacking = false; 
        }
        controller.Movement.IsLocked = false;
    }

    private IEnumerator AttackRoutine(MonsterController controller)
    {
        if (controller.Targeting.Target == null)
        {
            _attackRoutine = null;
            yield break;
        }

        yield return controller.StartCoroutine(controller.Combat.ExecuteAttack());
        _attackRoutine = null;
    }
}