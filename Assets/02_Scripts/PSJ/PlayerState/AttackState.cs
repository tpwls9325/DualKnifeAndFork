using Unity.Burst.Intrinsics;
using UnityEngine;

public class PlayerAttackState : PlayerStateBase
{
    private float _stateTimer;

    public PlayerAttackState(PlayerBase p, Animator a) : base(p, a) { }

    public override void Enter()
    {
        int currentStep = _player.CurrentComboStep;

        _animator.ResetTrigger("Attack1");
        _animator.ResetTrigger("Attack2");
        _animator.ResetTrigger("Attack3");
        _animator.ResetTrigger("UpgradeAttack");

        // 강화된 3단 공격
        if (currentStep == 3 && PlayerManager.Instance.CurrentUpgradeType != WeaponType.DEFAULT)
        {
            
            if (PlayerManager.Instance.CurrentPlayerIndex == 0)
            {
                _player.ChangeWeaponModel(WeaponType.CLEAVER);
                //_animator.SetTrigger("UpgradeAttack");
                _animator.Play("UpgradeAttack", 0, 0f); // 애니메이션을 처음부터 재생
            }
            else if (PlayerManager.Instance.CurrentPlayerIndex == 1 )
            {
                if (PlayerManager.Instance.CurrentUpgradeType == WeaponType.CHOPSTICK)
                {
                    _player.ChangeWeaponModel(WeaponType.CHOPSTICK);
                    //_animator.SetTrigger("UpgradeAttack");
                    _animator.Play("UpgradeAttack", 0, 0f); // 애니메이션을 처음부터 재생
                }
                else
                {
                    //_animator.SetTrigger("Attack" + currentStep);
                    _animator.Play("Attack" + currentStep, 0, 0f); // 애니메이션을 처음부터 재생
                }
            }

        }
        else
        {
            //_player.ChangeWeaponModel(WeaponType.DEFAULT);
            //_animator.SetTrigger("Attack" + currentStep);
            _animator.Play("Attack" + currentStep, 0, 0f); // 애니메이션을 처음부터 재생    
        }

        if (PlayerManager.Instance.CurrentPlayerIndex == 0)
        {
            SoundManager.Instance.PlaySFX("KnifeAttack", 0.5f);
        }
        if (PlayerManager.Instance.CurrentPlayerIndex == 1)
        {
            SoundManager.Instance.PlaySFX("ForkAttack", 0.5f);
        }


        //if (PlayerManager.Instance.CurrentPlayerIndex == 0)
        //{
        //    float damageMultiplier = 1.0f;
        //    if (currentStep == 2) damageMultiplier = 1.2f;
        //    else if (currentStep == 3) damageMultiplier = 1.5f;

        //}

        //if (PlayerManager.Instance.CurrentPlayerIndex == 1)
        //{
        //    float damageMultiplier = 1.0f;
        //    if (currentStep == 2) damageMultiplier = 1.2f;
        //    else if (currentStep == 3) damageMultiplier = 1.5f;

        //    float rangeMult = (currentStep == 3) ? 1.5f : 1f; // 3단 공격은 범위 증가

        //}

        _player.SetVelocityX(_player.LastDirection * 3f);
        _stateTimer = 0.7f;

        //_player.ExecuteAttackVFX();
    }

    public override void Update()
    {
        _stateTimer -= Time.deltaTime;

        float moveSpeed = PlayerManager.Instance.MoveSpeed;
        _player.Controller.Move(new Vector3(_player.MoveInput.x * moveSpeed, 0, 0) * Time.deltaTime);

        if (_stateTimer <= 0)
        {
            PlayerState currentState = _player.CurrentState; // PlayerBase의 현재 상태 변수

            if (currentState == (PlayerState)((int)PlayerState.ATTACK1 + _player.CurrentComboStep - 1))
            {
                _player.ChangeInternalState(
                    _player.MoveInput.sqrMagnitude > 0.01f ? PlayerState.MOVE : PlayerState.IDLE);
            }
        }
    }

    public override void Exit() 
    {
        _animator.ResetTrigger("Attack" + _player.CurrentComboStep);
        _player.ChangeWeaponModel(WeaponType.DEFAULT);
    }

}