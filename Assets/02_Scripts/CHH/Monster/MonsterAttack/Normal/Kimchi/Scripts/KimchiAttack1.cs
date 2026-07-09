using UnityEngine;
using System.Collections;

[CreateAssetMenu(fileName = "KimchiAttack1", menuName = "Scriptable Objects/Attack Patterns/Kimchi/KimchiAttack1")]

public class KimchiAttack1 : MonsterAttackStrategy
{
    [SerializeField] string _attackStateName = "Kimchi_Attack1";
    [SerializeField] float _maxWindupTimeout = 3f;

    [SerializeField] GameObject _kimchiArea;
    [SerializeField][Range(0f, 1f)] float _soundVolume = 1f;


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

        anim.SetTrigger("Attack1");

        int attackStateHash = Animator.StringToHash(_attackStateName);
        float waitElapsed = 0f;
        bool entered = false;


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
            Debug.LogWarning($" '{_attackStateName}' 상태로 진입하지 못했습니다. 상태 이름과 트랜지션 설정을 확인하세요.");
            // 락만 풀고 안전하게 종료
            rb.isKinematic = false;
            controller.Movement.IsLocked = false;
            yield break;
        }
        yield return null;

        if (anim.IsInTransition(0))
            yield return new WaitUntil(() => !anim.IsInTransition(0));

        //float AttackDuration = anim.GetCurrentAnimatorStateInfo(0).length;
        yield return new WaitUntil(() =>
        {
            var s = anim.GetCurrentAnimatorStateInfo(0);
            return s.shortNameHash != attackStateHash || s.normalizedTime >= 1f;
        });

        mc.isTrigger = false;
        rb.isKinematic = false;
        controller.Movement.IsLocked = false;


    }

    public override void OnPlayerTrigger(GameObject attacker, GameObject target)
    {
        PlayerBase pb = target.GetComponent<PlayerBase>();
        MonsterController controller = attacker.GetComponent<MonsterController>();

        if (controller.Combat.IsAttacking == false)
        {
            return;
        }

        if (pb == null)
        {
            Debug.LogError("타겟에 PlayerBase 컴포넌트가 없습니다.");
            return;
        }

        pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage);
    }

    public override void OnAttackHit(GameObject attacker, GameObject target)
    {
        MonsterController controller = attacker.GetComponent<MonsterController>();

        Vector3 spawnPos = attacker.transform.position + attacker.transform.forward * 1.5f + Vector3.up * 0.5f;

        // 타겟 방향에 따라 프리펩 회전 결정
        Vector3 dir = target != null
            ? target.transform.position - attacker.transform.position
            : attacker.transform.forward;

        bool facingLeft = dir.x < 0f;
        Vector3 euler = _kimchiArea.transform.rotation.eulerAngles;
        if (facingLeft) euler.y = -euler.y; // Y축만 반전

        Quaternion spawnRot = Quaternion.Euler(euler);
        GameObject kimchiArea = Instantiate(_kimchiArea, spawnPos, spawnRot);
        Vector3 targetPos = target != null
            ? target.transform.position + Vector3.up * 0.5f
            : attacker.transform.position + attacker.transform.forward;

        kimchiArea.GetComponent<Rigidbody>().AddForce(
            (targetPos - attacker.transform.position).normalized * 15f, ForceMode.Impulse);
        kimchiArea.GetComponent<CleaverSwordArea>().Damage = controller.Data.AttackDamage;
    }

    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("SwordAura", _soundVolume);
    }
}
