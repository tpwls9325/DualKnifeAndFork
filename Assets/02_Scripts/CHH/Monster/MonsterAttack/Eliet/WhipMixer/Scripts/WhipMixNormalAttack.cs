using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "WhipMixNormalAttack", menuName = "Scriptable Objects/Attack Patterns/Whip/WhipMixNormalAttack")]

public class WhipMixNormalAttack : MonsterAttackStrategy
{
    [SerializeField] string _attackStateName = "WhipMixNormalAttack";
    [SerializeField] LayerMask _groundLayer;
    [SerializeField] float _maxWindupTimeout = 3f;       // Windup → Attack 전환 안전 타임아웃 (트리거/트랜지션 누락 대비)

    [SerializeField] GameObject _bubble;
    [SerializeField] float _forwardOffset = 1f;   // 정면 거리
    [SerializeField] float _downOffset = 1f;
    private int _bubbleIndex = 0;

    [SerializeField] float _amplitude = 0.5f;
    [SerializeField] float _frequency = 1f;
    [SerializeField] float _riseSpeed = 1f;
    [SerializeField] float _duration = 2f;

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

        // 움직임 차단
        controller.Movement.IsLocked = true;
        rb.isKinematic = true;


        _bubbleIndex = 0;
        // 전조 애니메이션 시작
        anim.SetTrigger("NormalAttack");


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

    public override void OnAttackHit(GameObject attacker, GameObject target)
    {
        MonsterController controller = attacker.GetComponent<MonsterController>();
        _bubbleIndex++;

        Vector3 spawnPos = attacker.transform.position
            + attacker.transform.forward * _forwardOffset * _bubbleIndex
            + Vector3.down * _downOffset;

        GameObject bubble = Instantiate(_bubble, spawnPos, Quaternion.identity);
        var proj = bubble.GetComponent<BubbleProjectile>();
        proj.Init(_amplitude, _frequency, _riseSpeed, _duration);
        proj.Damage = controller.Data.AttackDamage;
    }

    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("Bubble", _soundVolume);
    }
}
