using UnityEngine;

public class PlayerJumpState : PlayerStateBase
{
    private float _jumpAirTimer;

    public PlayerJumpState(PlayerBase p, Animator a) : base(p, a) { }

    public override void Enter()
    {
        if (_player.IsPerformingNewJump)
        {
            float jumpForce = Mathf.Sqrt(_player.JumpHeight * -2f * _player.Gravity);
            _player.VerticalVelocity = jumpForce;
            _player.IsPerformingNewJump = false; // 사용 후 즉시 리셋
            Vector3 spawnPos = new Vector3(_player.transform.position.x, _player.transform.position.y -1 ,_player.transform.position.z);
            GameObject jumpEffect = EffectPoolManager.Instance.SpawnFromPool("PlayerJump",
            spawnPos, _player.transform.rotation);
            SoundManager.Instance.PlaySFX("Jump", 1);
        }
        _animator.SetBool("IsJumping", true);
    }

    public override void Update()
    {
        _player.ApplyMovementLogic();

        if (_player.AttackAction.triggered)
        {
            _player.ChangeInternalState(PlayerState.AIR_ATTACK);
            return;
        }

        if (_player.CurrentState == PlayerState.JUMP && _player.VerticalVelocity < 0 && _player.IsGrounded)
        {
            if (_player.MoveInput.sqrMagnitude > 0.01f)
                _player.ChangeInternalState(PlayerState.MOVE);
            else
                _player.ChangeInternalState(PlayerState.IDLE);
        }
    }

    public override void Exit() { _animator.SetBool("IsJumping", false); }
}
