using UnityEngine;

public abstract class PlayerStateBase
{
    protected PlayerBase _player;
    protected Animator _animator;

    public PlayerStateBase(PlayerBase player, Animator animator)
    {
        _player = player;
        _animator = animator;
    }

    public abstract void Enter();  // 상태 진입 시
    public abstract void Update(); // 매 프레임 실행
    public abstract void Exit();   // 상태 탈출 시
}