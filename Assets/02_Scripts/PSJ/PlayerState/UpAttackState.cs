using UnityEngine;

public class PlayerUpAttackState : PlayerStateBase
{
    private float _attackTimer;
    private const float ATTACK_DURATION = 0.5f;

    public PlayerUpAttackState(PlayerBase p, Animator a) : base(p, a) { }

    public override void Enter()
    {
        _animator.ResetTrigger("AttackUp");

        //_animator.SetTrigger("AttackUp");
        _animator.Play("AttackUp", 0, 0f); // 애니메이션을 처음부터 재생

        _player.SetVelocityX(0f);

        // _player.ExecuteAttackVFX();

        _attackTimer = ATTACK_DURATION;

        if (PlayerManager.Instance.CurrentPlayerIndex == 0)
        {
            SoundManager.Instance.PlaySFX("KnifeAttack", 0.5f);
        }
        else if (PlayerManager.Instance.CurrentPlayerIndex == 1)
        {
            SoundManager.Instance.PlaySFX("ForkAttack", 0.5f);
        }
    }

    public override void Update()
    {
        _attackTimer -= Time.deltaTime;
        AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
        bool isAnimationFinished = stateInfo.IsName("AttackUp") && stateInfo.normalizedTime >= 0.95f;
        bool isTimeOut = _attackTimer <= 0f;

        if (isAnimationFinished || isTimeOut)
        {
            _animator.ResetTrigger("AttackUp");

            if (_player.MoveInput.y > 0.5f && _player.AttackAction.triggered)
            {
                _player.ChangeInternalState(PlayerState.UP_ATTACK);
            }
            else
            {
                _player.ChangeInternalState(_player.MoveInput.sqrMagnitude > 0.01f ? PlayerState.MOVE : PlayerState.IDLE);
            }
        }
    }

    public override void Exit()
    {
        _animator.ResetTrigger("AttackUp");
    }
}