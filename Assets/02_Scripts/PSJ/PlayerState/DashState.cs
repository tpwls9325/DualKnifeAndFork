using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerDashState : PlayerStateBase
{
    private float _dashTimer;

    public PlayerDashState(PlayerBase p, Animator a) : base(p, a) { }

    public override void Enter()
    {
        //Debug.Log($"[대쉬 진입] 무적 해금 상태: {PlayerManager.Instance.IsDashUpgradeUnlocked}");
        if (PlayerManager.Instance.IsDashUpgradeUnlocked)
        {
            PlayerManager.Instance._isDashInvincible = true;
            _player.SwitchLayer(true);
            //uDebug.Log($"[레이어 변경 완료] 현재 내 레이어 번호: {_player.gameObject.layer}");
        }

        _dashTimer = _player.DashTime; // 대쉬 지속 시간 설정
        _player.ResetPlayerActions();
        // 대쉬 중에는 중력의 영향을 받지 않도록 속도 초기화
        _player.VerticalVelocity = 0f;

        // 시각 효과 트리거 (예: 파티클 재생이나 잔상 켜기)
        _animator.SetBool("IsDashing", true);

        if (PlayerManager.Instance.IsDashUpgradeUnlocked)
        {
            _dashTimer = _player.DashTime + 0.15f; // 대쉬 지속 시간에 유예 시간 추가
            _player.StartGhostEffect();
        }

        GameObject dashEffect = EffectPoolManager.Instance.SpawnFromPool("PlayerDash",
            _player.transform.position, _player.transform.rotation);

        if (PlayerManager.Instance.CurrentPlayerIndex == 0)
            SoundManager.Instance.PlaySFX("KnifeDash", 0.5f);
        else
            SoundManager.Instance.PlaySFX("ForkDash", 0.5f);

    }

    public override void Update()
    {
        _player.SetVelocityX(_player.LastDirection * _player.DashSpeed);

        _dashTimer -= Time.deltaTime;

        if (_dashTimer <= 0)
        {
            if (!_player.IsGrounded)
            {
                _player.ChangeInternalState(PlayerState.JUMP);
            }
            else // 바닥에 있다면 방향키 입력 여부에 따라 MOVE나 IDLE로 전환
            {
                if (_player.MoveInput.sqrMagnitude > 0.01f)
                {
                    _player.ChangeInternalState(PlayerState.MOVE);
                }
                else
                {
                    _player.ChangeInternalState(PlayerState.IDLE);
                }
            }
        }
    }

    public override void Exit()
    {
        _player.StartDashCooldown();
        PlayerManager.Instance._isDashInvincible = false;

        _player.StartCoroutine(DelayedLayerRestoreRoutine());

        if (!_player.IsGrounded)
        {
            _player.VerticalVelocity = 0f;
        }

        _player.SetVelocityX(0f);
        _animator.SetBool("IsDashing", false);
        _player.StopGhostEffect();
    }

    // 대쉬 모션은 끝났지만, 레이어만 안전하게 시간차를 두고 꺼주는 루틴
    private IEnumerator DelayedLayerRestoreRoutine()
    {
        // 플레이어가 몬스터 몸통에서 완전히 걸어 나올 수 있도록 약 0.15초의 유예 시간을 줍니다.
        yield return new WaitForSeconds(0.15f);

        // 플레이어가 안전하게 빠져나온 뒤 레이어를 복구하므로 충돌 폭발 현상이 일어날 일이 없습니다.
        _player.SwitchLayer(false);
    }
}
