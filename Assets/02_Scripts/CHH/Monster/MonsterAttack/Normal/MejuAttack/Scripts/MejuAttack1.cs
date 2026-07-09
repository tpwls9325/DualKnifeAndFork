using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "MejuNormalAttack", menuName = "Scriptable Objects/Attack Patterns/Meju/MejuNormalAttack")]
public class MejuNormalAttack : MonsterAttackStrategy
{
    [SerializeField] string _attackStateName = "Meju_NormalAttack"; // 돌진 본 공격 애니메이터 상태 이름 (Windup 다음 상태)
    [SerializeField] LayerMask _groundLayer;
    [SerializeField] float _maxWindupTimeout = 3f;            // Windup → Attack 전환 안전 타임아웃 (트리거/트랜지션 누락 대비)      
    [SerializeField] GameObject _attackEffectPrefab; // 공격 이펙트 프리팹

    [Range(0f, 1f)][SerializeField] float _soundVolume = 0.2f;

    private GameObject _effect = null;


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
        PlayerBase pb = target.GetComponent<PlayerBase>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        if (pb.IsParryWindow)
        {
            controller.OnParried();
            //if (pb is KnifePlayer knife)
            //{
            //    PlayerManager.Instance._currentKnifeSkillGauge += 20f; // 패링 성공 시 스킬 게이지 증가 (예시값)
            //}
            //else if (pb is ForkPlayer fork)
            //{
            //    PlayerManager.Instance._currentForkSkillGauge += 20f; // 패링 성공 시 스킬 게이지 증가 (예시값)
            //}
            pb.OnParrySuccess();
          
        }
        else
        {

            //SoundManager.Instance.PlaySFX("MonsterAttack", _attackSoundVolume);
            pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage); // 예시 데미지값
            
        }

    }
    public override void OnAttackHit(GameObject attacker, GameObject target)
    {
        Vector3 newPos = attacker.transform.position + Vector3.down * 1f;
       
        if (_effect == null)
        {
            _effect = Instantiate(_attackEffectPrefab, newPos, Quaternion.identity);
        }
        _effect.GetComponent<MejuEffect>().Damage = attacker.GetComponent<MonsterController>().Data.AttackDamage;
        ParticleSystem ps = _effect.GetComponent<ParticleSystem>();
        
        if (ps != null)
        {
            ps.Play();
        }

    }

    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("Boom", _soundVolume);
    }
}