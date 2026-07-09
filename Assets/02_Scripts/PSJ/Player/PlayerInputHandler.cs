using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    public bool CanInput = true;

    [Header("Input Actions")]
    private PlayerInput _playerInput;
    private InputAction _moveAction;
    private InputAction _jumpAction;
    private InputAction _dashAction;
    private InputAction _attackAction;
    private InputAction _swapAction;
    private InputAction _skillAction;

    // 플레이어 스크립트가 읽어갈 프로퍼티들
    public Vector2 MoveInput { get; private set; }
    public bool JumpTriggered { get; private set; }
    public bool JumpReleased { get; private set; }
    public bool JumpPressed { get; private set; }
    public bool DashTriggered { get; private set; }
    public bool AttackTriggered { get; private set; }
    public bool SwapTriggered { get; private set; }
    public bool SkillTriggered { get; private set; }


    private void Awake()
    {
        _playerInput = GetComponent<PlayerInput>();
        _moveAction = _playerInput.actions["Move"];
        _jumpAction = _playerInput.actions["Jump"];
        _dashAction = _playerInput.actions["Dash"];
        _attackAction = _playerInput.actions["Attack"];
        _swapAction = _playerInput.actions["Swap"];
        _skillAction = _playerInput.actions["Skill"];
    }

    private void Update()
    {
        if (!CanInput)
        {
            MoveInput = Vector2.zero;
            JumpTriggered = false;
            JumpReleased = false;
            JumpPressed = false;
            DashTriggered = false;
            AttackTriggered = false;
            SwapTriggered = false;
            SkillTriggered = false;
            return;
        }
        // 매 프레임 입력 값 갱신
        MoveInput = _moveAction.ReadValue<Vector2>();

        // Trigger형 입력들은 한 프레임만 참이 되도록 체크
        JumpTriggered = _jumpAction.triggered;
        JumpReleased = _jumpAction.WasReleasedThisFrame();
        JumpPressed = _jumpAction.IsPressed();
        DashTriggered = _dashAction.triggered;
        AttackTriggered = _attackAction.triggered;
        SwapTriggered = _swapAction.triggered;
        SkillTriggered = _skillAction.triggered;

    }
}