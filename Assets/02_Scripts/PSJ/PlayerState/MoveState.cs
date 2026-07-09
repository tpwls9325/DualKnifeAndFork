using UnityEngine;

public class PlayerMoveState : PlayerStateBase
{
    public PlayerMoveState(PlayerBase p, Animator a) : base(p, a) { }

    public override void Enter()
    {
        _animator.SetBool("IsMoving", true);
        if (Time.time - _player.LastDashTime >= 1.0f)
        {
            _player.ResetActionBool();
        }
    }

    public override void Update()
    {
        if (_player.MoveInput.sqrMagnitude <= 0.01f)
        {
            _player.ChangeInternalState(PlayerState.IDLE);
            return;
        }

        _player.ApplyMovementLogic();
    }

    public override void Exit()
    {
        _animator.SetBool("IsMoving", false);
    }
}