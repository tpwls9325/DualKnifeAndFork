using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "PanParryableAttack", menuName = "Scriptable Objects/Attack Patterns/Pan/PanParryableAttack")]
public class PanParryableAttack : MonsterAttackStrategy
{
    [SerializeField] string _attackStateName = "PanParryableAttack"; // 돌진 본 공격 애니메이터 상태 이름 (Windup 다음 상태)
    [SerializeField] LayerMask _groundLayer;
    [SerializeField] float _maxWindupTimeout = 3f;            // Windup → Attack 전환 안전 타임아웃 (트리거/트랜지션 누락 대비)
    [SerializeField][Range(0f, 1f)] float _soundVolume = 1f;

    private bool _isWindup = false; // 현재 Windup 중인지 여부를 추적하는 플래그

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

        // 움직임 차단
        controller.Movement.IsLocked = true;
        rb.isKinematic = true;

        // 전조 애니메이션 시작
        anim.SetTrigger("ParryableAttack");
        _isWindup = true;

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

        _isWindup = false;

        // 타임아웃까지 Attack 상태로 진입하지 못하면 경고 로그 출력 후 안전하게 종료
        if (!entered)
        {
            Debug.LogWarning($" '{_attackStateName}' 상태로 진입하지 못했습니다. 상태 이름과 트랜지션 설정을 확인하세요.");
            // 락만 풀고 안전하게 종료
            rb.isKinematic = false;
            controller.Movement.IsLocked = false;
            yield break;
        }

        mc.isTrigger = true;

        if (anim.IsInTransition(0))
            yield return new WaitUntil(() => !anim.IsInTransition(0));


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
        Debug.Log("PanParryableAttack OnPlayerTrigger 호출");
        PlayerBase pb = target.GetComponent<PlayerBase>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        MeshCollider mc = attacker.GetComponentInChildren<MeshCollider>();

        if (controller.Combat.IsAttacking == false || _isWindup)
        {
            return;
        }

        Debug.Log("윈드 업");
        if (pb == null)
        {
            Debug.LogError("타겟에 PlayerBase 컴포넌트가 없습니다.");
            return;
        }
        Debug.Log("pb확인 완료");

        if (pb.IsParryWindow)
        {
            Debug.Log("패링   완료");

            pb.OnParrySuccess();
            controller.Combat.StopAttack();
            controller.OnParried();
            attacker.GetComponentInChildren<MeshRenderer>().enabled = true;
            controller.Data.AnimController.SetTrigger("Parried");
            controller.Movement.IsLocked = false;
        }
        else
        {
            Debug.Log("피격   완료");

            pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage);
        }
    }

    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("PowerSwing", _soundVolume);
    }
}