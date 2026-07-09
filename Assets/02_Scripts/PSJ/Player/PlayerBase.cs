using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

public abstract class PlayerBase : MonoBehaviour
{
    [SerializeField] protected PlayerState _currentState = PlayerState.IDLE;
    public PlayerState CurrentState => _currentState;
    protected CharacterController _characterController;
    public CharacterController Controller => _characterController;
    private PlayerInput _playerInput;
    //protected PlayerInputHandler _inputHandler;
    //public PlayerInputHandler InputHandler => _inputHandler;


    private PlayerStateBase _currentInternalState;
    private Dictionary<PlayerState, PlayerStateBase> _stateCache = new Dictionary<PlayerState, PlayerStateBase>();
    [SerializeField] protected Animator _animator;

    [Header("Physics Data (ScriptableObject)")]
    [SerializeField] protected PlayerPhysicsData _physicsData;

    [Header("Move Settings")]
    protected int _moveDirection; // 방향을 나타내는 -1, 1, 0 
    protected int _lastNonZeroDirection = 1;
    public int LastDirection { get => _lastNonZeroDirection; set => _lastNonZeroDirection = value; }
    private InputAction _moveAction;
    private Vector2 _moveInput;
    public Vector2 MoveInput => _moveInput;
    private Vector3 _currentFrameVelocity;

    [Header("Jump Settings")]
    [SerializeField] private Transform _groundCheck;
    public Transform GroundCheck => _groundCheck;
    [SerializeField] private float _groundCheckRadius;
    [SerializeField] private LayerMask _groundCheckLayer;
    private InputAction _jumpAction;
    [SerializeField] private float _verticalVelocity;
    public float VerticalVelocity { get => _verticalVelocity; set => _verticalVelocity = value; }
    protected bool _isGrounded;
    public float JumpHeight => _physicsData.jumpHeight;
    public float Gravity => _physicsData.gravity;
    public bool IsGrounded => _isGrounded;
    public bool IsPerformingNewJump = false;
    private bool _wasGrounded;
    private float _airTime = 0f;
    //protected PlayerMovement _movement;
    //public PlayerMovement CurrentMovement => _movement;

    [Header("Dash Settings")]
    [SerializeField] private float _dashCooldown = 1f;
    //private bool _isDashing = false;
    private bool _canDash = true;
    //private Coroutine _dashCoroutine;
    //private Coroutine _cooldownCoroutine;
    private InputAction _dashAction;
    public float DashSpeed => _physicsData.dashSpeed;
    public float DashTime => _physicsData.dashTime;
    private Coroutine _dashCooldownCoroutine; // 코루틴 참조 저장용
    public float LastDashTime;

    [Header("Attack Settings")]
    protected InputAction _attackAction;
    public InputAction AttackAction => _attackAction;
    protected int _currentComboStep = 0;
    public int CurrentComboStep { get => _currentComboStep; set => _currentComboStep = value; }
    //[SerializeField] protected GameObject _attackVFX;

    [Header("Swap Settings")]
    protected InputAction _swapAction;
    private bool _isParryWindow = false;
    public bool IsParryWindow { get => _isParryWindow; set => _isParryWindow = value; }
    [SerializeField] private MeshRenderer _meshRenderer;
    public bool IsZAxisLocked { get; set; } = true;
    //[SerializeField] private GameObject _parryVFX;
    //[SerializeField] private GameObject _swapVFX;

    [Header("Hit Settings")]
    [SerializeField] protected LayerMask _enemyLayer;
    private Vector3 _knockbackDir;
    public Vector3 KnockbackDir => _knockbackDir;
    private float _lastPogoTime;
    private const float POGO_COOLDOWN = 0.3f; // 중복 실행 방지 시간
    [SerializeField] public GameObject _knifeMesh;
    [SerializeField] public GameObject _forkMesh;


    [Header("Skill Settings")]
    protected InputAction _skillAction;
    public float MaxSkillGauge => _physicsData.MaxSkillGauge;
    public float KnifeGaugeGainAmount => _physicsData.knifeGaugeGainAmount;
    public float ForkGaugeGainAmount => _physicsData.forkGaugeGainAmount;

    [Header("Invincible Settings")]
    [SerializeField] private float _invincibleDuration = 1.0f;
    private bool _isInvincible = false;
    private int _originalLayer;

    [Header("Range Visualization")]
    [SerializeField] protected LineRenderer _rangeVisualizer;
    [SerializeField] protected int _segments = 50;

    [Header("Ghost Settings")]
    [SerializeField] private float _ghostInterval = 0.05f; // 잔상 생성 간격
    [SerializeField] private float _ghostDuration = 0.5f; // 잔상 유지 시간
    private Coroutine _ghostCoroutine;

    [Header("Upgrade Weapon Settings")]
    [SerializeField] private List<WeaponModelData> _weaponModels;
    private Dictionary<WeaponType, GameObject> _weaponDictionary = new Dictionary<WeaponType, GameObject>();


    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _playerInput = GetComponent<PlayerInput>();
        _originalLayer = gameObject.layer;
        //_movement = gameObject.AddComponent<PlayerMovement>();
        //_movement.Init(_characterController, _physicsData);
        //_inputHandler = GetComponent<PlayerInputHandler>();

        if (_playerInput != null && _playerInput.actions != null)
        {
            var newActions = Instantiate(_playerInput.actions);
            _playerInput.actions = newActions;
        }
        Cursor.lockState = CursorLockMode.Locked;

        // 리스트 데이터를 딕셔너리로 변환하여 접근 속도 최적화
        foreach (var data in _weaponModels)
        {
            _weaponDictionary[data.Type] = data.Model;
            data.Model.SetActive(false); // 초기화 시 모두 비활성화
        }

        // 기본 무기는 활성화
        if (_weaponDictionary.ContainsKey(WeaponType.DEFAULT))
            _weaponDictionary[WeaponType.DEFAULT].SetActive(true);
    }

    private void OnEnable()
    {
        _moveAction = _playerInput.actions["Move"];
        _jumpAction = _playerInput.actions["Jump"];
        _attackAction = _playerInput.actions["Attack"];
        _dashAction = _playerInput.actions["Dash"];
        _swapAction = _playerInput.actions["Swap"];
        _skillAction = _playerInput.actions["Skill"];
        EnableInput();
    }

    private void OnDisable()
    {
        DisableInput();
    }

    public void EnableInput()
    {
        //_inputHandler.CanInput = true;
        if (_playerInput == null) return;

        _playerInput.enabled = true;

        _moveAction?.Enable();
        _jumpAction?.Enable();
        _attackAction?.Enable();
        _dashAction?.Enable();
        _swapAction?.Enable();
        _skillAction?.Enable();

        // 장치 페어링 강제 재연결 (입력 먹통 방지)
        if (Keyboard.current != null)
            InputUser.PerformPairingWithDevice(Keyboard.current, _playerInput.user);
        if (Mouse.current != null)
            InputUser.PerformPairingWithDevice(Mouse.current, _playerInput.user);
    }

    public void DisableInput()
    {
        //_inputHandler.CanInput = false;

        _moveAction?.Disable();
        _jumpAction?.Disable();
        _attackAction?.Disable();
        _dashAction?.Disable();
        _swapAction?.Disable();
        _skillAction?.Disable();
    }

    public void ResetPlayerActions()
    {
        StopAllCoroutines();

        _currentComboStep = 0;
        PlayerManager.Instance.CanSwap = true;
        _canDash = true;
        //gameObject.layer = _originalLayer;

        _animator.ResetTrigger("Attack1");
        _animator.ResetTrigger("Attack2");
        _animator.ResetTrigger("Attack3");
        _animator.ResetTrigger("UpgradeAttack");
        _animator.ResetTrigger("AttackUp");
        _animator.ResetTrigger("AttackDown");
        _animator.SetBool("IsDashing", false);
    }

    public void ResetActionBool()
    {
        PlayerManager.Instance.CanSwap = true;
        _canDash = true;
    }

    protected void Update()
    {
        if (_characterController == null || !_characterController.enabled || !gameObject.activeInHierarchy)
        {
            return;
        }

        UpdateInputs();
        CheckGround();
        AntiEdgeHanging();
        HandleLandingSoundAndEffect();

        _currentFrameVelocity = Vector3.zero;

        // 대쉬
        if (_dashAction.triggered && _canDash && _currentState != PlayerState.DASH)
        {
            LastDashTime = Time.time;
            ChangeInternalState(PlayerState.DASH);
        }

        // 점프
        if (_jumpAction.triggered && _isGrounded && _currentState != PlayerState.JUMP)
        {
            IsPerformingNewJump = true;
            ChangeInternalState(PlayerState.JUMP);
        }

        _currentInternalState?.Update();

        ApplyGravityLogic();

        _characterController.Move(_currentFrameVelocity * Time.deltaTime);

        //HandleJump();
        //HandleMovement();
        //HandleDash();
        HandleSwap();
    }

    private void LateUpdate()
    {
        if (IsZAxisLocked)
        {
            if (transform.position.z != 0)
            {
                transform.position = new Vector3(transform.position.x, transform.position.y, 0);
            }
        }
    }

    protected void InitStateMachine(Animator anim)
    {
        _stateCache[PlayerState.IDLE] = new PlayerIdleState(this, _animator);
        _stateCache[PlayerState.MOVE] = new PlayerMoveState(this, _animator);
        _stateCache[PlayerState.JUMP] = new PlayerJumpState(this, _animator);
        _stateCache[PlayerState.DASH] = new PlayerDashState(this, _animator);
        _stateCache[PlayerState.HIT] = new PlayerHitState(this, _animator);
        _stateCache[PlayerState.ATTACK1] = new PlayerAttackState(this, _animator);
        _stateCache[PlayerState.ATTACK2] = new PlayerAttackState(this, _animator);
        _stateCache[PlayerState.ATTACK3] = new PlayerAttackState(this, _animator);
        _stateCache[PlayerState.AIR_ATTACK] = new PlayerAirAttackState(this, _animator);
        _stateCache[PlayerState.UP_ATTACK] = new PlayerUpAttackState(this, _animator);
        _stateCache[PlayerState.SKILL_WHIRLWIND] = new PlayerWhirlwindState(this, _animator);
        _stateCache[PlayerState.SKILL_SPINTHRUST] = new PlayerSpinThrustState(this, _animator);
        _stateCache[PlayerState.PARRY] = new PlayerParryState(this, _animator);
        ChangeInternalState(PlayerState.IDLE);
    }

    public void ChangeInternalState(PlayerState newState)
    {
        if (_stateCache == null || _stateCache.Count == 0)
        {
            Debug.LogWarning($"{newState}로 변경하려 했으나 상태 머신이 아직 초기화되지 않았습니다. 잠시 후 다시 시도합니다.");
            return;
        }

        if (!_stateCache.ContainsKey(newState))
        {
            Debug.LogError($"{newState} 상태가 딕셔너리에 없습니다! 현재 등록된 상태 개수: {_stateCache.Count}");
            return;
        }

        if (_currentState == PlayerState.HIT && newState != PlayerState.HIT)
        {
            PlayerManager.Instance.CanSwap = true;
            _canDash = true;
        }

        _currentInternalState?.Exit();
        _currentState = newState;
        _currentInternalState = _stateCache[newState];
        _currentInternalState.Enter();
    }

    protected void UpdateStateMachine()
    {
        _currentInternalState?.Update();
    }

    protected void UpdateInputs()
    {
        _moveInput = _moveAction.ReadValue<Vector2>();

        //_isJumpButtonHeld = _jumpAction.IsPressed();
    }

    public void ApplyMovementLogic()
    {
        bool isAttacking = _currentState >= PlayerState.ATTACK1 && _currentState <= PlayerState.ATTACK3;

        _moveDirection = _moveInput.x > 0 ? 1 : (_moveInput.x < 0 ? -1 : 0);

        if (_moveDirection != 0 && !isAttacking)
        {
            _lastNonZeroDirection = _moveDirection;
            transform.forward = new Vector3(_lastNonZeroDirection, 0, 0);
        }

        _currentFrameVelocity.x = _moveInput.x * PlayerManager.Instance.MoveSpeed;
    }

    protected void ApplyGravityLogic()
    {
        // 대쉬 상태 중력 계산 생략
        if (_currentState == PlayerState.DASH)
        {
            _currentFrameVelocity.y = 0;
            return;
        }

        if (_isGrounded && VerticalVelocity < 0)
        {
            VerticalVelocity = -2f;
        }
        else
        {
            // 공중 공격 중일 때는 중력 가속도를 평소보다 낮게 가져가거나 
            // 튀는 현상을 막기 위해 체크가 필요합니다.
            float gravityMultiplier = (_currentState == PlayerState.AIR_ATTACK) ? 0.5f : 1.0f;

            if (!_isGrounded && VerticalVelocity > 0 && !_jumpAction.IsPressed())
            {
                VerticalVelocity += _physicsData.gravity * 4f * Time.deltaTime;
            }
            VerticalVelocity += _physicsData.gravity * gravityMultiplier * Time.deltaTime;
        }

        // 최종 벡터의 Y축 값 설정
        _currentFrameVelocity.y = VerticalVelocity;
    }

    private void HandleSwap()
    {
        if (_swapAction.triggered && _isGrounded)
        {
            PlayerManager.Instance.OnSwap();
        }
    }

    protected void SetState(PlayerState state)
    {
        _currentState = state;
    }

    private void CheckGround()
    {
        _wasGrounded = _isGrounded;
        _isGrounded = Physics.CheckSphere(_groundCheck.position, _groundCheckRadius, _groundCheckLayer);


        if (_isGrounded)
        {
            _animator.SetBool("IsGrounded", true);
            _animator.SetBool("IsJumping", false);

            if (_verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
        }
        else
        {
            _animator.SetBool("IsGrounded", false);
        }
    }

    //private void FinishDash(float originalGravity)
    //{
    //    _isDashing = false;
    //    _physicsData.gravity = originalGravity;
    //    _dashCoroutine = null;

    //    if (_cooldownCoroutine != null) StopCoroutine(_cooldownCoroutine);
    //    _cooldownCoroutine = StartCoroutine(DashCooldownRoutine());
    //}

    public void StartDashCooldown()
    {
        if (!_canDash) return;

        if (gameObject.activeInHierarchy)
        {
            if (_dashCooldownCoroutine != null) StopCoroutine(_dashCooldownCoroutine);
            _dashCooldownCoroutine = StartCoroutine(DashCooldownRoutine());
        }
    }

    private IEnumerator DashCooldownRoutine()
    {
        _canDash = false;
        float waitTime = Mathf.Max(_dashCooldown, 0.1f);
        yield return new WaitForSeconds(waitTime);

        _canDash = true;
        _dashCooldownCoroutine = null;
    }

    // 퇴장
    public void ExcuteExitDisplay()
    {
        StartCoroutine(ExitRoutine());
    }

    private IEnumerator ExitRoutine()
    {
        int originalLayer = gameObject.layer;
        gameObject.layer = 2;
        gameObject.tag = "Untagged";

        DisableInput();

        float tempGravity = 0;
        VerticalVelocity = 0;

        float duration = 0.3f;
        float timer = 0f;

        Vector3 exitDir = new Vector3(-_lastNonZeroDirection, 1, 0);
        float exitSpeed = 10f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            _characterController.enabled = false;
            transform.position += exitDir * exitSpeed * Time.deltaTime;
            yield return null;
        }

        var renderers = GetComponentsInChildren<Renderer>();
        foreach (var rend in renderers) rend.enabled = false;
        transform.position += Vector3.down * 100f;
        ChangeInternalState(PlayerState.IDLE);

        yield return new WaitForSeconds(0.2f);

        // 2. 비활성화 전 복구 (다음에 다시 켜질 때를 대비)
        gameObject.layer = originalLayer;
        foreach (var rend in renderers) rend.enabled = true;

        _characterController.enabled = true;
        gameObject.SetActive(false);
    }

    // 입장
    public void ExecuteEnterDisplay()
    {
        StartCoroutine(EnterRoutine());
    }

    private IEnumerator EnterRoutine()
    {
        int originalLayer = gameObject.layer;
        gameObject.layer = 2;

        DisableInput();
        float sideDir = Random.Range(0, 2) == 0 ? -1 : 1;
        Vector3 startOffset = new Vector3(sideDir * 2f, 2f, 0f);

        Vector3 targetPos = transform.position;

        _characterController.enabled = false;
        transform.position = targetPos + startOffset;
        _characterController.enabled = true;

        float duration = 0.2f;
        float timer = 0f;
        Vector3 enterVelocity = -startOffset / duration;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            _characterController.Move(enterVelocity * Time.deltaTime);
            yield return null;
        }

        yield return new WaitForSeconds(0.3f);

        gameObject.layer = originalLayer;

        VerticalVelocity = 0f;
        EnableInput();
        Physics.SyncTransforms();
    }

    // 패링
    public void ActivateParryWindow()
    {
        StopCoroutine(nameof(ParryWindowRoutine));
        StartCoroutine(ParryWindowRoutine());
    }

    private IEnumerator ParryWindowRoutine()
    {
        _isParryWindow = true;
        _animator.SetBool("Parry", true);

        yield return new WaitForSeconds(0.2f);
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX("Parry", 0.2f);
        }

        yield return new WaitForSeconds(0.3f);
        Vector3 spawnPos = transform.position + new Vector3(_lastNonZeroDirection * 1.5f, 0.5f, 0);
        EffectPoolManager.Instance.SpawnFromPool("Swap", spawnPos, Quaternion.identity);
        _isParryWindow = false;
        _animator.SetBool("Parry", false);
        ChangeInternalState(PlayerState.IDLE);
    }

    public void OnParrySuccess()
    {
        //Debug.Log("Parry Success!");
        Vector3 spawnPos = transform.position + new Vector3(_lastNonZeroDirection * 1.5f, 0.5f, 0);
        if (PlayerManager.Instance.CurrentPlayerIndex == 0)
        {
            PlayerManager.Instance._currentKnifeSkillGauge += KnifeGaugeGainAmount;
        }
        else if (PlayerManager.Instance.CurrentPlayerIndex == 1)
        {
            PlayerManager.Instance._currentForkSkillGauge += ForkGaugeGainAmount;
        }
        EffectPoolManager.Instance.SpawnFromPool("Parry", spawnPos, Quaternion.identity);
        StartCoroutine(PlayerManager.Instance.SwapTimeRoutine());
    }

    // 공통 공격
    public IEnumerator DetectionRoutine(float damageMultiplier, bool isMultHit = false,
        bool isDownAttack = false, bool isUpAttack = false, bool isSkill = false, float customDuration = 0f)
    {
        float timer = 0f;
        HashSet<Collider> hitEnemies = new HashSet<Collider>();

        var stat = GetWeaponStat();

        Vector3 attackDir;
        if (isDownAttack) attackDir = Vector3.down;
        else if (isUpAttack) attackDir = Vector3.up;
        else attackDir = new Vector3(_lastNonZeroDirection, 0, 0);

        float activeDuration = customDuration > 0f ? customDuration : stat.hitDuration;

        while (timer < activeDuration)
        {
            if (!gameObject.activeInHierarchy || !_characterController.enabled) yield break;
            timer += Time.deltaTime;

            if (isMultHit) hitEnemies.Clear();

            // 판정 위치 계산
            Vector3 spawnPos = transform.position;
            if (isUpAttack) spawnPos.y += 1.5f;
            else if (isDownAttack) { spawnPos.y -= 0.8f; spawnPos += attackDir * 1.0f; }
            else spawnPos += attackDir * (stat.attackRange);

            float checkRadius = (isUpAttack || isDownAttack) ? _physicsData.jumpHeight * 0.5f : (stat.attackRadius); // 적절한 반경 설정
            Collider[] colliders = Physics.OverlapSphere(spawnPos, checkRadius, _enemyLayer);

            foreach (var col in colliders)
            {
                if (!hitEnemies.Contains(col))
                {
                    var monster = col.GetComponentInParent<MonsterController>();
                    if (monster == null) continue;

                    hitEnemies.Add(col);

                    // 핵심: 실제 데미지 계산 및 효과 적용은 자식 클래스에게 맡김
                    OnHitMonster(monster, col, damageMultiplier, isDownAttack, isUpAttack, isSkill);
                }
            }

            if (isMultHit) { 
                yield return new WaitForSeconds(0.2f); timer += 0.2f; 
            }
            else yield return null;
        }
    }

    // 구현할 가상 함수들
    protected abstract WeaponStat GetWeaponStat();
    public abstract void OnHitMonster(MonsterController monster, Collider col, float damageMultiplier, bool isDown, bool isUp, bool isSkill);

    public void VFXAttackMonster(Vector3 spawnPos)
    {
        EffectPoolManager.Instance.SpawnFromPool("PlayerAttack", spawnPos, Quaternion.identity);
    }

    public void TakeDamage(float damage)
    {
        PlayerManager.Instance.HP -= damage;
        PlayerManager.Instance.HP = Mathf.Clamp(PlayerManager.Instance.HP, 0, PlayerManager.Instance.MaxHP);

        if (StatusUIManager._Instance != null)
        {
            StatusUIManager._Instance.UpdateHealthUI(PlayerManager.Instance.HP, PlayerManager.Instance.MaxHP);
        }

        //Debug.Log($"Player takes {damage} damage!");
        if (PlayerManager.Instance.HP <= 0)
        {
            PlayerManager.Instance.HP = 0;

        }
        //Debug.Log($"Player HP after damage: {_hp}");
        if (PlayerManager.Instance.HP <= 0)
        {
            PlayerManager.Instance.PlayerDead();
            //SetPlayerLocation(PlayerCondition.ISDEAD);
        }

    }

    public void OnDamaged(Vector3 damageSourcePos, float damage)
    {
        // 이미 피격 상태거나 사망 상태라면 무시
        if (_currentState == PlayerState.HIT || _currentState == PlayerState.ISDEAD || _isInvincible) return;

        // 대쉬 무적 업그레이드,대시 중
        if (PlayerManager.Instance.IsDashUpgradeUnlocked && PlayerManager.Instance._isDashInvincible) return;

        // 무적 루틴 추가
        StartCoroutine(InvincibleRoutine(0.5f));

        // 1. HP 감소 로직 호출
        TakeDamage(damage);

        // 2. 넉백 방향 계산 및 힘 적용
        Vector3 dir = (transform.position - damageSourcePos).normalized;
        dir.y = 0; dir.z = 0;

        // 순간적인 힘 적용 (Coroutine 대신 상태 진입 전 간단히 실행)
        float knockbackForce = _isGrounded ? 15f : 6f;
        _knockbackDir = dir * knockbackForce;

        // 3. 상태 전환
        ChangeInternalState(PlayerState.HIT);

    }

    public abstract void ExecuteUpgradeAttack();

    public void HandleAttackDetection(int step)
    {
        if (step < 3)
        {
            StartCoroutine(DetectionRoutine(1.0f));
        }
        else
        {
            ExecuteUpgradeAttack();
        }
    }

    //private IEnumerator KnockbackRoutine(Vector3 dir)
    //{
    //    float timer = 0.2f; // 넉백이 실제로 밀려나는 시간
    //    while (timer > 0)
    //    {
    //        _characterController.Move(dir * 5f * Time.deltaTime); // 5f는 넉백 세기
    //        timer -= Time.deltaTime;
    //        yield return null;
    //    }
    //}

    // Collider 판정

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.gameObject.layer == 7)
        {
            var monster = hit.gameObject.GetComponentInParent<MonsterController>();
            if (monster == null) return;

            // 1. 머리 위 충돌 체크 (밟기 판정)
            if (hit.normal.y > 0.5f)
            {
                // 하단 공격 상태가 아닐 때만 밟기 반동(Pogo) 실행
                if (_currentState != PlayerState.AIR_ATTACK)
                {
                    if (Time.time - _lastPogoTime > POGO_COOLDOWN)
                    {
                        _lastPogoTime = Time.time;
                        VerticalVelocity = 15f; // 반동 부여

                        Vector3 pushDir = (transform.position - hit.transform.position).normalized;
                        pushDir.y = 0;
                        StartCoroutine(PogoKnockbackRoutine(pushDir.x));
                    }
                }
            }

            // 2. [핵심] 위치와 상관없이 몬스터와 부딪혔으므로 플레이어 피격 처리
            // (단, 패링 중이 아닐 때만 데미지를 입음)
            if (!_isParryWindow)
            {
                OnDamaged(hit.transform.position, monster.Data.AttackDamage);
            }
        }
    }

    // 공중 충돌시 넉백
    private IEnumerator PogoKnockbackRoutine(float directionX)
    {
        float timer = 0.5f; // 0.2초 동안 강제 이동
        float force = 20f;  // 넉백보다 강한 힘

        while (timer > 0)
        {
            timer -= Time.deltaTime;
            // CharacterController를 통해 강제로 밀어냄 (플레이어 입력 무시 효과)
            _characterController.Move(new Vector3(directionX * force, 0, 0) * Time.deltaTime);
            yield return null;
        }
    }

    // 하단공격 성공시 리바운드
    public void ApplyPogoRebound()
    {
        float boostMultiplier = 1.5f;
        float reboundForce = Mathf.Sqrt(_physicsData.jumpHeight * -2f * _physicsData.gravity) * boostMultiplier;
        VerticalVelocity = reboundForce;
        IsPerformingNewJump = false;
        ChangeInternalState(PlayerState.JUMP);

    }

    // 무적 판정
    public void TriggerInvincible()
    {
        if (!_isInvincible && gameObject.activeInHierarchy)
        {
            StartCoroutine(InvincibleRoutine(0.5f));
        }
    }

    private IEnumerator InvincibleRoutine(float time)
    {
        _isInvincible = true;
        SwitchLayer(true);
        _animator.SetTrigger("OnHit");
        yield return new WaitForSeconds(time);

        SwitchLayer(false);
        _isInvincible = false;
    }

    public void SwitchLayer(bool isInvincible)
    {
        if (_characterController != null) _characterController.enabled = false;

        if (isInvincible)
        {
            gameObject.layer = 9;
        }
        else
        {
            gameObject.layer = _originalLayer;
        }

        if (_characterController != null) _characterController.enabled = true;
    }

    // 함정에서 플레이어 고정 및 입력 제한
    public void OnEnteredTrap()
    {
        DisableInput();
        VerticalVelocity = 0f;
        _characterController.enabled = false;
    }

    // 위치 이동 후 플레이어 고정 해제 및 입력 복구
    public void OnExitTrap()
    {
        _characterController.enabled = true;

        Physics.SyncTransforms();
        StartCoroutine(RestoreInputRoutine());
    }

    private IEnumerator RestoreInputRoutine()
    {
        yield return new WaitForSeconds(0.5f);
        EnableInput();
    }

    // 사망 시 플레이어 비활성화 (렌더링, 충돌, 입력 등)
    public void SetPlayerVisible(bool visible)
    {
        // 1. 모든 렌더러 제어 (외형)
        var renderers = GetComponentsInChildren<Renderer>();
        foreach (var r in renderers) r.enabled = visible;

        // 2. 캐릭터 컨트롤러 제어 (물리 판정)
        if (_characterController != null)
            _characterController.enabled = visible;

        // 3. 레이어 제어 (감지 판정)
        gameObject.layer = visible ? 6 : 9;  // 6: Player, 9: Invincible (충돌 무시 레이어)

        // 4. 입력 제어
        if (visible) EnableInput();
        else DisableInput();
    }

    public void SetVelocityX(float newXVelocity)
    {
        _currentFrameVelocity.x = newXVelocity;
    }

    public virtual void ExecuteAttackVFX() { }

    public void StartGhostEffect()
    {
        if (_ghostCoroutine != null) StopCoroutine(_ghostCoroutine);
        _ghostCoroutine = StartCoroutine(GhostRoutine());
    }

    public void StopGhostEffect()
    {
        if (_ghostCoroutine != null) StopCoroutine(_ghostCoroutine);
    }

    private IEnumerator GhostRoutine()
    {
        MeshFilter[] allMeshFilters = GetComponentsInChildren<MeshFilter>();
        MeshFilter targetMesh = null;

        foreach (var mf in allMeshFilters)
        {
            // Capsule이라는 이름이 포함된 기본 메쉬를 제외하거나, 
            // 실제 모델링이 들어있는 오브젝트의 이름을 필터링합니다.
            if (!mf.name.Contains("Capsule") && mf.gameObject != this.gameObject)
            {
                targetMesh = mf;
                break;
            }
        }

        while (true)
        {
            if (targetMesh != null)
            {
                // EffectPoolManager에서 "DashGhost"를 가져옵니다.
                GameObject ghostObj = EffectPoolManager.Instance.SpawnFromPool("DashGhost",
                    targetMesh.transform.position, targetMesh.transform.rotation);
                if (PlayerManager.Instance.CurrentPlayerIndex == 1) // fork
                {
                    ghostObj.transform.localScale = new Vector3(10, 10, 8);
                }
                else // knife
                {
                    ghostObj.transform.localScale = new Vector3(10, 10, 1);
                }

                if (ghostObj != null)
                {
                    var ghostScript = ghostObj.GetComponent<DashGhost>();
                    // 여기서 targetMesh.sharedMesh를 넘겨줘야 진짜 캐릭터 모양이 나옵니다.
                    ghostScript.Activate(targetMesh.sharedMesh, targetMesh.transform.position,
                        targetMesh.transform.rotation, _ghostDuration);
                }
            }
            yield return new WaitForSeconds(_ghostInterval);
        }
    }

    public void OnMesh(GameObject mesh)
    {
        mesh.SetActive(true);
    }

    protected void AlignToTarget(float range)
    {
        Vector3 checkPos = transform.position + new Vector3(_lastNonZeroDirection * (range * 0.5f), 0, 0);
        Collider[] targets = Physics.OverlapSphere(checkPos, range, _enemyLayer);

        if (targets.Length > 0)
        {
            Collider closest = targets[0];
            float minDst = Vector3.Distance(transform.position, closest.transform.position);

            foreach (var t in targets)
            {
                float dst = Vector3.Distance(transform.position, t.transform.position);
                if (dst < minDst) { minDst = dst; closest = t; }

            }
            Vector3 targetCenter = closest.bounds.center;
            StartCoroutine(SmoothAlignRoutine(targetCenter.y));
        }
    }

    private IEnumerator SmoothAlignRoutine(float targetY)
    {
        float duration = 0.1f; // 매우 빠르게 이동
        float elapsed = 0;
        Vector3 startPos = transform.position;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float newY = Mathf.Lerp(startPos.y, targetY, elapsed / duration);
            // CharacterController.Move를 사용하지 않고 직접 좌표 보정
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
            yield return null;
        }
    }

    public void ChangeWeaponModel(WeaponType type)
    {
        foreach (var weapon in _weaponDictionary.Values)
        {
            weapon.SetActive(false);
        }
        if (_weaponDictionary.TryGetValue(type, out GameObject targetModel))
        {
            targetModel.SetActive(true);
        }
    }

    

    private void AntiEdgeHanging()
    {
        if (_characterController.isGrounded) return;

        float rayDistance = 0.5f;
        LayerMask groundLayer = LayerMask.GetMask("Ground");

        Vector3 leftOrigin = transform.position + new Vector3(-_characterController.radius * 0.8f, 0, 0);
        Vector3 rightOrigin = transform.position + new Vector3(_characterController.radius * 0.8f, 0, 0);

        bool leftHit = Physics.Raycast(leftOrigin, Vector3.down, rayDistance, groundLayer);
        bool rightHit = Physics.Raycast(rightOrigin, Vector3.down, rayDistance, groundLayer);

        if (leftHit && !rightHit)
        {
            _characterController.Move(new Vector3(0.1f, 0, 0));

        }
        else if (!leftHit && rightHit)
        {
            _characterController.Move(new Vector3(-0.1f, 0, 0));
        }
    }

    // 착지 사운드 연속재생 방지
    private void HandleLandingSoundAndEffect()
    {
        bool currentGrounded = IsGrounded;

        if (!_wasGrounded && currentGrounded)
        {
            if (_airTime > 0.5f)
            {
                SoundManager.Instance.PlaySFX("Landing", 0.5f);
            }
            _airTime = 0f;
        }

        if (!currentGrounded)
        {
            _airTime += Time.deltaTime;
        }

        _wasGrounded = currentGrounded;
    }

}