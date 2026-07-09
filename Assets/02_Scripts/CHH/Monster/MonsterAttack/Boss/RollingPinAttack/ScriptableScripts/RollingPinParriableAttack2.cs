using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "RollingPinParriableAttack2", menuName = "Scriptable Objects/Attack Patterns/RollingPin/RollingPinParriableAttack2")]
public class RollingPinParriableAttack2 : MonsterAttackStrategy
{
    [SerializeField] string _attackStateName = "RollingPin_ParriableAttack2";  // 실제 애니메이터 노드 이름
    [SerializeField] float _maxWindupTimeout = 3f;

    public override IEnumerator ExecuteAttack(GameObject attacker, GameObject target)
    {
        MeshRenderer mr = attacker.GetComponentInChildren<MeshRenderer>();
        MeshCollider mc = attacker.GetComponentInChildren<MeshCollider>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        Rigidbody rb = attacker.GetComponent<Rigidbody>();

        // null 체크
        if (mr == null || mc == null || controller == null || rb == null)
        {
            Debug.LogError("필수 컴포넌트가 없습니다.");
            yield break;
        }

        Transform attackerTransform = attacker.transform;
        MonsterData attackerData = controller.Data;
        Animator anim = attackerData.AnimController;

        controller.Movement.IsLocked = true;
        anim.SetBool("ParriableAttack2", true);

        //Attack 상태 진입까지 폴링
        int attackStateHash = Animator.StringToHash(_attackStateName);
        float waitElapsed = 0f;
        bool entered = false;
        while (waitElapsed < _maxWindupTimeout)
        {
            if (anim.IsInTransition(0))
            {
                if (anim.GetNextAnimatorStateInfo(0).shortNameHash == attackStateHash)
                { entered = true; break; }
            }
            else
            {
                if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == attackStateHash)
                { entered = true; break; }
            }
            waitElapsed += Time.deltaTime;
            yield return null;
        }

        if (!entered)
        {
            Debug.LogWarning($"[RollingPinParriableAttack2] '{_attackStateName}' 상태 진입 실패");
            anim.SetBool("ParriableAttack2", false);
            controller.Movement.IsLocked = false;
            yield break;
        }

        // 트랜지션 진행 중이면 끝까지 대기 (length 가 정확한 클립을 가리키도록)
        if (anim.IsInTransition(0))
            yield return new WaitUntil(() => !anim.IsInTransition(0));

        // 정확한 클립 재생 시간 (Speed 보정 포함 — 케이스 2 해결)
        var info = anim.GetCurrentAnimatorStateInfo(0);
        float attackDuration = info.length / Mathf.Max(info.speed * info.speedMultiplier, 0.0001f);
        yield return new WaitForSeconds(attackDuration);

        anim.SetBool("ParriableAttack2", false);
        controller.Movement.IsLocked = false;
    }

    public override void OnPlayerTrigger(GameObject attacker, GameObject target)
    {
        PlayerBase pb = target.GetComponent<PlayerBase>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        MeshCollider mc = attacker.GetComponentInChildren<MeshCollider>();

        if (controller.Combat.IsAttacking == false)
        {
            return;
        }

        if (pb == null)
        {
            Debug.LogError("타겟에 PlayerBase 컴포넌트가 없습니다.");
            return;
        }

        if (pb.IsParryWindow)
        {
            pb.OnParrySuccess();
            controller.Combat.StopAttack();
            controller.OnParried();
            controller.Data.AnimController.SetBool("ParriableAttack2", false);
            controller.Movement.IsLocked = false;
        }
        else
        {
            pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage);
        }
    }

    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("PowerSwing", 0.5f);
    }
}
