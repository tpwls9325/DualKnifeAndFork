// PlayerWhirlwindState.cs
using UnityEngine;

public class PlayerSpinThrustState : PlayerStateBase
{
    public PlayerSpinThrustState(PlayerBase p, Animator a) : base(p, a) { }

    private float _duration = 1.0f; // 회전 지속 시간
    private float _hitInterval = 0.5f; // 다단 히트 간격
    private float _timer;
    private float _hitTimer;


    public override void Enter()
    {
        _timer = _duration;
        _hitTimer = 0;
        _animator.SetTrigger("Skill"); 
        _player.SetVelocityX(0);
        PlayerManager.Instance.CanSwap = false;

        _player.StartCoroutine(_player.DetectionRoutine(0.5f, true, false, false, true, _duration));
        //if (_player is ForkPlayer forkPlayer)
        //{
        //    forkPlayer.ExecuteSkillSpinThrustVFX();
        //}
    }

    public override void Update()
    {
        _timer -= Time.deltaTime;
        _hitTimer -= Time.deltaTime;

        //// 다단히트 로직
        //if (_hitTimer <= 0)
        //{
        //    _player.StartCoroutine(_player.DetectionRoutine(0.5f, true, false, false, true));
        //    _hitTimer = _hitInterval;
        //}

        if (_timer <= 0)
        {
            _player.ChangeInternalState(PlayerState.IDLE);
        }
    }

    public override void Exit()
    {
        PlayerManager.Instance.CanSwap = true;
    }
}