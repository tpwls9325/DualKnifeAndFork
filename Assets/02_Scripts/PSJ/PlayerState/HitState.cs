using UnityEngine;

public class PlayerHitState : PlayerStateBase
{
    private float _hitTimer;
    private const float HIT_DURATION = 0.5f; // 조작 불능(경직) 시간
    private const float KNOCKBACK_POWER = 12f;

    public PlayerHitState(PlayerBase p, Animator a) : base(p, a) { }

    public override void Enter()
    {
        _player.Controller.enabled = true; // 컨트롤러가 꺼져있었다면 복구
        _player.CurrentComboStep = 0;
        PlayerManager.Instance.CanSwap = false;

        _hitTimer = HIT_DURATION;


        _animator.SetTrigger("OnHit");
        SoundManager.Instance.PlaySFX("PlayerHit", 1);
        //PlayerManager.Instance.CanSwap = false;

    }

    public override void Update()
    {
        _hitTimer -= Time.deltaTime;

        if (_hitTimer > HIT_DURATION - 0.2f)
        {
            _player.Controller.Move(_player.KnockbackDir * Time.deltaTime); 
        }

        if (_hitTimer <= 0)
        {
            _player.ChangeInternalState(_player.IsGrounded ? PlayerState.IDLE : PlayerState.JUMP);
        }
    }

    public override void Exit()
    {
        if (_player.gameObject.layer != 6)
        {
            _player.gameObject.layer = 6;   // 6 = Player
        }

        if (PlayerManager.Instance.CurrentPlayerIndex == 0)
        {
            _player.OnMesh(_player._knifeMesh);
        }
        else
        {
            _player.OnMesh(_player._forkMesh);
        }
        PlayerManager.Instance.CanSwap = true;
    }
}