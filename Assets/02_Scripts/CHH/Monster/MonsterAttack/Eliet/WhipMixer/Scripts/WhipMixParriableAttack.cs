using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "WhipMixParriableAttack", menuName = "Scriptable Objects/Attack Patterns/Whip/WhipMixParriableAttack")]



public class WhipMixParriableAttack : MonsterAttackStrategy
{
    [SerializeField] string _attackStateName = "WhipMixParriableAttack";
    [SerializeField] LayerMask _groundLayer;
    [SerializeField] float _maxWindupTimeout = 3f;

    [SerializeField] GameObject _bubblePrefab;
    [SerializeField] float _bulletSpeed = 10f;
    [SerializeField] float _spread = 1.5f; // 위아래 갈래 간격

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

        // 전조 애니메이션 시작
        anim.SetTrigger("ParryableAttack");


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
        if (controller == null || target == null)
        { return; }

        Vector3 origin = attacker.transform.position;
        Vector3 playerPos = target.transform.position;

        // 3갈래 방향: 플레이어 위 / 정조준 / 플레이어 아래
        Vector3[] targets = new Vector3[]
        {
        playerPos + Vector3.up * _spread,
        playerPos,
        playerPos + Vector3.down * _spread,
        };

        foreach (var dest in targets)
        {
            Vector3 dir = (dest - origin).normalized;
            GameObject bubble = Instantiate(_bubblePrefab, origin, Quaternion.LookRotation(dir));
            Rigidbody rb = bubble.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = dir * _bulletSpeed;

            var proj = bubble.GetComponent<ParryableBubble>();
            if (proj != null) proj.Damage = controller.Data.AttackDamage;
            
            bubble.GetComponent<Rigidbody>().AddForce(dir * _bulletSpeed, ForceMode.VelocityChange);
        }
    }
    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("Bubble2", _soundVolume);
    }

}
