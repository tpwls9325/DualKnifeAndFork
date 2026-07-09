using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "CleaverParryableAttack2", menuName = "Scriptable Objects/Attack Patterns/Cleaver/CleaverParryableAttack2")]

public class CleaverParryableAttack2 : MonsterAttackStrategy
{
    [SerializeField] string _attackStateName = "Cleaver_ParryableAttack2";
    [SerializeField] float _maxWindupTimeout = 3f;
    [SerializeField] float _tpOffset = 3f;

    [SerializeField] float _attackSoundVolume = 0.7f;

    private bool _isWindup = true;
    

    public override IEnumerator ExecuteAttack(GameObject attacker, GameObject target)
    {
        MeshCollider mc = attacker.GetComponentInChildren<MeshCollider>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        Rigidbody rb = attacker.GetComponent<Rigidbody>();

        if (mc == null || controller == null || rb == null)
        {
            Debug.LogError("필수 컴포넌트가 없습니다.");
            yield break;
        }

        Transform attackerTransform = attacker.transform;
        MonsterData attackerData = controller.Data;
        Animator anim = attackerData.AnimController;

        controller.Movement.IsLocked = true;
        rb.isKinematic = true;

        anim.SetTrigger("ParryableAttack2");

        int attackStateHash = Animator.StringToHash(_attackStateName);
        float waitElapsed = 0f;
        bool entered = false;
        _isWindup = true;


        while (waitElapsed < _maxWindupTimeout)
        {
            // 트랜지션 중이면 "다음 상태"가 Attack 인지 확인 → 이미 전환이 시작된 것으로 간주
            if (anim.IsInTransition(0))
            {
                if (anim.GetNextAnimatorStateInfo(0).shortNameHash == attackStateHash)
                {
                    entered = true;
                    break;
                }
            }
            else
            {
                if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == attackStateHash)
                {
                    entered = true;
                    break;
                }
            }

            waitElapsed += Time.deltaTime;
            yield return null;
        }

        // 타임아웃까지 Attack 상태로 진입하지 못하면 경고 로그 출력 후 안전하게 종료
        if (!entered)
        {
            Debug.LogWarning($"'{_attackStateName}' 상태로 진입하지 못했습니다. 상태 이름과 트랜지션 설정을 확인하세요.");
            rb.isKinematic = false;
            controller.Movement.IsLocked = false;
            yield break;
        }
        yield return null;

        _isWindup = false;
        if (anim.IsInTransition(0))
            yield return new WaitUntil(() => !anim.IsInTransition(0));

        //float AttackDuration = anim.GetCurrentAnimatorStateInfo(0).length;
        yield return new WaitUntil(() =>
        {
            var s = anim.GetCurrentAnimatorStateInfo(0);
            return s.shortNameHash != attackStateHash || s.normalizedTime >= 1f;
        });

        rb.isKinematic = false;
        controller.Movement.IsLocked = false;

    }

    public override void OnPlayerTrigger(GameObject attacker, GameObject target)
    {
        PlayerBase pb = target.GetComponent<PlayerBase>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        MeshCollider mc = attacker.GetComponentInChildren<MeshCollider>();

        if (controller.Combat.IsAttacking == false || _isWindup)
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
            attacker.GetComponentInChildren<MeshRenderer>().enabled = true;
            controller.Data.AnimController.SetTrigger("Parried");
            controller.Movement.IsLocked = false;
        }
        else
        {
            pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage);
        }
    }

    public override void OnAttackHit(GameObject attacker, GameObject target)
    {
        MonsterController controller = attacker.GetComponent<MonsterController>();

        if (target == null)
        {
            Debug.Log("타겟이 없습니다.");
            return;
        }

        Vector3 tpAttackPos = target.transform.position - (target.transform.forward * _tpOffset);
        tpAttackPos.y = attacker.transform.position.y;

        controller.Movement.IsLocked = false;

        attacker.transform.position = tpAttackPos;
        controller.Movement.LookAt(target.transform.position);

        controller.Movement.IsLocked = false;
    }

    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("SwordSlice", _attackSoundVolume);
    }
}
