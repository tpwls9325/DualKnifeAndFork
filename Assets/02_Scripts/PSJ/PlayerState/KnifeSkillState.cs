// PlayerWhirlwindState.cs
using UnityEngine;

public class PlayerWhirlwindState : PlayerStateBase
{
    public PlayerWhirlwindState(PlayerBase p, Animator a) : base(p, a) { }

    private float _duration = 1.0f; // 휠윈드 지속 시간
    private float _hitInterval = 0.5f; // 다단히트 간격
    private float _timer;
    private float _hitTimer;


    public override void Enter()
    {
        _timer = _duration;
        _hitTimer = 0;
        _animator.SetTrigger("Skill"); // 애니메이터에 Whirlwind 트리거 필요
        _player.SetVelocityX(0); // 스킬 시전 중 정지 (혹은 천천히 이동)
        PlayerManager.Instance.CanSwap = false;

        _player.StartCoroutine(_player.DetectionRoutine(0.5f, true, false, false, true, _duration));
        //if (_player is KnifePlayer knifePlayer)
        //{
        //    knifePlayer.ExecuteSkillWhirlwindVFX();
        //}
    }

    public override void Update()
    {
        _timer -= Time.deltaTime;
        _hitTimer -= Time.deltaTime;

        //// 다단히트 로직
        //if (_hitTimer <= 0)
        //{
        //    _player.StartCoroutine(_player.DetectionRoutine(0.5f,true,false,false,true));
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