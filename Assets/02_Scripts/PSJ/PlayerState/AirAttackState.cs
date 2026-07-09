using System.Collections;
using UnityEngine;
using UnityEngine.Windows;

public class PlayerAirAttackState : PlayerStateBase
{
    private float _stateTimer;
    private bool _isDownAttack;
    private bool isUpAttack;

    public PlayerAirAttackState(PlayerBase p, Animator a) : base(p, a) { }

    public override void Enter()
    {
        _player.VerticalVelocity = 0f;

        // 필요하다면 수평 이동(X축)도 살짝 줄여주면 더 좋습니다.
        _player.SetVelocityX(_player.MoveInput.x * (PlayerManager.Instance.MoveSpeed * 0.5f));

        // 1. 하단 입력 여부 확인
        _isDownAttack = _player.MoveInput.y < -0.5f;
        isUpAttack = _player.MoveInput.y > 0.5f;

        // 2. 애니메이션 트리거 설정
        if (_isDownAttack)
        {
            //_animator.SetTrigger("AttackDown");
            _animator.Play("AttackDown", 0, 0f); // 하단 공격 애니메이션을 처음부터 재생
        }
        else if (isUpAttack)
        {
            _animator.Play("AttackUp", 0, 0f);
        }
        else
        {
            // 지상 공격(Attack1) 트리거 대신 공중 전용 트리거 호출
            _animator.Play("AirAttack", 0, 0f);
        }

        if (_isDownAttack)
        {
            // 하단 공격은 선딜레이(예: 0.15초) 후 판정 시작
            _player.StartCoroutine(DelayedDownAttack(0.15f));
        }
        else if (isUpAttack)
        {

        }
        else
        {
            GameObject spawnedVFX = null;

            // 정면 공격은 기존대로 즉시 실행
            if (_player is KnifePlayer k)
            {
                k.StartCoroutine(k.DetectionRoutine(1.0f, false, false));
                Vector3 vfsPos = _player.transform.position + new Vector3(_player.LastDirection * 1.5f, 0, 0);
                Quaternion vfxRot = _player.LastDirection == 1 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                EffectPoolManager.Instance.SpawnFromPool("KnifeSlash1", vfsPos, vfxRot);
            }
            else if (_player is ForkPlayer f)
            {
                f.StartCoroutine(f.DetectionRoutine(1.0f, false, false));
                Vector3 vfxPos = _player.transform.position + new Vector3(_player.LastDirection * 3.0f, 0.0f, 0);
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("ForkAttack1", vfxPos, Quaternion.identity);
                if (spawnedVFX != null)
                {
                    foreach (var ps in spawnedVFX.GetComponentsInChildren<ParticleSystem>())
                    {
                        var main = ps.main;
                        float baseRotationZ = 90f;
                        main.startRotationZ = Mathf.Deg2Rad * (_player.LastDirection == -1 ? (baseRotationZ + 180f) : baseRotationZ);
                    }

                }
            }

            //if (spawnedVFX != null)
            //{
            //    spawnedVFX.transform.SetParent(_player.transform);
            //}
        }

        if (PlayerManager.Instance.CurrentPlayerIndex == 0)
        {
            SoundManager.Instance.PlaySFX("KnifeAttack", 0.5f);
        }
        if (PlayerManager.Instance.CurrentPlayerIndex == 1)
        {
            SoundManager.Instance.PlaySFX("ForkAttack", 0.5f);
        }

        //_player.VerticalVelocity = Mathf.Max(_player.VerticalVelocity, -1f);
        _stateTimer = 0.5f; // 공격 액션 지속 시간
    }

    public override void Update()
    {
        _stateTimer -= Time.deltaTime;
        _player.ApplyMovementLogic();

        if (_player.IsGrounded || _stateTimer <= 0)
        {
            if (_player.IsGrounded)
            {
                _player.ChangeInternalState(_player.MoveInput.sqrMagnitude > 0.01f ? PlayerState.MOVE : PlayerState.IDLE);
            }
            else
            {
                _player.ChangeInternalState(PlayerState.JUMP);
            }
        }
    }

    public override void Exit()
    {
        //_animator.ResetTrigger("AttackDown");
        //_animator.ResetTrigger("AirAttack");
    }

    private IEnumerator DelayedDownAttack(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (_player is KnifePlayer k) k.StartCoroutine(k.DetectionRoutine(1.2f, false, true));
        else if (_player is ForkPlayer f) f.StartCoroutine(f.DetectionRoutine(1.2f, false, true));
    }
}