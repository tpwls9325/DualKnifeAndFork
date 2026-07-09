using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "MeatBallAttack", menuName = "Scriptable Objects/Attack Patterns/MeatBall/MeatBallAttack")]
public class MeatBallAttack : MonsterAttackStrategy
{
    [SerializeField] GameObject _meatBallBullet;
    [SerializeField] string _attackStateName = "MeatBallAttack";
    [SerializeField] float _maxWindupTimeout = 3f;            // Windup → Attack 전환 안전 타임아웃 (트리거/트랜지션 누락 대비)      

    [Range(0f, 1f)][SerializeField] float _soundVolume = 1f;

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


        if (target != null)
        {
            Vector3 toTarget = target.transform.position - attackerTransform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.0001f)
                attackerTransform.rotation = Quaternion.LookRotation(toTarget.normalized);
        }

        controller.Movement.IsLocked = true;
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
            Debug.LogWarning($"'{_attackStateName}' 상태로 진입하지 못했습니다. 상태 이름과 트랜지션 설정을 확인하세요.");
            // 락만 풀고 안전하게 종료
            rb.isKinematic = false;
            controller.Movement.IsLocked = false;
            yield break;
        }



        yield return new WaitUntil(() =>
        {
            var s = anim.GetCurrentAnimatorStateInfo(0);
            return s.shortNameHash != attackStateHash || s.normalizedTime >= 1f;
        });


        controller.Movement.IsLocked = false;
    }


    public override void OnAttackHit(GameObject attacker, GameObject target)
    {
        MonsterController controller = attacker.GetComponent<MonsterController>();

        GameObject bullet = Instantiate(_meatBallBullet, attacker.transform.position + attacker.transform.forward * 1.5f + Vector3.up * 0.5f, Quaternion.LookRotation(attacker.transform.forward));

        if (target == null)
        {
            // 타겟이 없으면 몬스터가 바라보는 정면(forward)으로 발사
            bullet.GetComponent<Rigidbody>().AddForce(attacker.transform.forward * 15f, ForceMode.Impulse);
        }
        else
        {
            Vector3 targetpos = target.transform.position + Vector3.up * 0.5f;
            bullet.GetComponent<Rigidbody>().AddForce((targetpos - attacker.transform.position + (Vector3.down * 0.5f)).normalized * 12f, ForceMode.Impulse);
        }
        bullet.GetComponent<MeatBall>().Damage = controller.Data.AttackDamage;
    }

    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("MonsterAttack2", _soundVolume);
    }
}