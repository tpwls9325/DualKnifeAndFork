using TMPro;
using UnityEngine;

public class DeadState : IMonsterState
{
    // 애니메이터의 Dead 노드 이름. 모든 몬스터가 동일하게 "Dead" 라는 노드명을 쓴다고 가정.
    // 만약 몬스터별로 다르면 MonsterData 에 필드 하나 추가해서 거기서 받아오도록 바꾸세요.
    private static readonly int DeadStateHash = Animator.StringToHash("Dead");

    private Animator _anim;
    private GameObject _deathEffect;
    private Rigidbody _rigidbody;
    private MeshCollider _collider;
    private float _deadTime;
    private float _deadDuration;
    private bool _entered;
    private bool _destroyed;        // 중복 Destroy 방지

    public void Enter(MonsterController controller)
    {
        _anim = controller.Data.AnimController;
        _deathEffect = EffectPoolManager.Instance.SpawnFromPool("MonsterDead", controller.transform.position, Quaternion.identity);

        _deadTime = 0f;
        _deadDuration = -1f;       // -1 = 아직 측정 안 됨
        _entered = false;
        _destroyed = false;
        _rigidbody = controller.GetComponent<Rigidbody>();
        _collider = controller.GetComponentInChildren<MeshCollider>();
        if (_rigidbody != null)
        {
            _rigidbody.useGravity = false;   // 사망 시 중력 비활성화 (공중에 뜨는 효과)
        }

        if (_collider != null)
        {
            _collider.enabled = false;   // 사망 시 콜라이더 비활성화 (공격이 더 이상 맞지 않도록)
        }

        controller.Combat.IsAttacking = false;
        controller.Movement.IsLocked = true;
        controller.Targeting.TargetingLock = true;
        if (_anim != null)
            _anim.SetTrigger("Dead");

    }

    public void Update(MonsterController controller)
    {
        if (_destroyed || _anim == null) return;

        // (1) Dead 상태에 실제로 진입했는지 폴링
        if (!_entered)
        {
            if (_anim.IsInTransition(0))
            {
                if (_anim.GetNextAnimatorStateInfo(0).shortNameHash == DeadStateHash)
                    _entered = true;
            }
            else
            {
                if (_anim.GetCurrentAnimatorStateInfo(0).shortNameHash == DeadStateHash)
                    _entered = true;
            }
            return;
        }

        // 트랜지션이 끝났을 때 클립 길이를 한 번만 측정 (Speed 배수 보정 포함)
        if (_deadDuration < 0f && !_anim.IsInTransition(0))
        {
            var info = _anim.GetCurrentAnimatorStateInfo(0);
            _deadDuration = info.length / Mathf.Max(info.speed * info.speedMultiplier, 0.0001f);

            // 애니메이션이 없거나 길이가 0이면 즉시 destroy (기본값: 1초)
            if (_deadDuration <= 0f)
                _deadDuration = 1f;
        }

        if (_deadDuration < 0f) return;     // 측정 못 했으면 대기

        _deadTime += Time.deltaTime;

        if (_deadTime >= _deadDuration)
        {
            if (_deathEffect != null)
            {
                _deathEffect.transform.position = controller.transform.position;
                _deathEffect.SetActive(true);
                ParticleSystem ps = _deathEffect.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    ps.Play();
                }
            }
            _destroyed = true;
            if (controller.Data.IsFlying == false)
            {
                _rigidbody.useGravity = true;   // 사망 시 중력 활성화
            }

            _rigidbody.isKinematic = false;
            _collider.enabled = true;
            _collider.isTrigger = false; 
            controller.Combat.IsAttacking = false;
            controller.Movement.IsLocked = false;
            controller.Targeting.TargetingLock = false;

            controller.gameObject.SetActive(false);
        }
    }

    public void Exit(MonsterController controller)
    {
        controller.Data.AnimController?.ResetTrigger("Dead");
    }
}