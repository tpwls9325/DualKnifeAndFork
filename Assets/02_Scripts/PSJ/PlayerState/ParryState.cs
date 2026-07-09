using UnityEngine;

public class PlayerParryState : PlayerStateBase
{
    public PlayerParryState(PlayerBase p, Animator a) : base(p, a) { }

    public override void Enter() => _animator.SetBool("Parry", true);

    public override void Update()
    {
          //_player.ActivateParryWindow();
    }

    public override void Exit() => _animator.SetBool("Parry", false);
}
