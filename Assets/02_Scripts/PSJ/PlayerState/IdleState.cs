using UnityEngine;
using UnityEngine.Windows;

    public class PlayerIdleState : PlayerStateBase
    {
        public PlayerIdleState(PlayerBase p, Animator a) : base(p, a) { }

        public override void Enter()
        {
            _animator.SetBool("IsMoving", false);
            if (Time.time - _player.LastDashTime >= 1.0f)
            {
                _player.ResetActionBool();
            }
        }

        public override void Update()
        {   
            if (_player.MoveInput.sqrMagnitude > 0.01f)
                _player.ChangeInternalState(PlayerState.MOVE);
        }

        public override void Exit() { }
    }
