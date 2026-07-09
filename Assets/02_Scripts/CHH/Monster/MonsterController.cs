using System.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MonsterController : MonoBehaviour
{
    [SerializeField] private MonsterData _originalData;
    private MonsterData _data;
    private IMonsterState _currentState;

    private Dictionary<MonsterState, IMonsterState> _states;
    private MonsterMovement _movement;
    private MonsterTargeting _targeting;
    private MonsterCombat _combat;

    private Coroutine _blinkCoroutine;

    public MonsterData Data => _data;
    public MonsterMovement Movement => _movement;
    public MonsterTargeting Targeting => _targeting;
    public MonsterCombat Combat => _combat;

    [SerializeField] private float _damagedSoundVolume = 0.5f;
    [SerializeField] private float _spawnProtectionDuration = 1f;
    private float _spawnProtectionTimer;



    private void Awake()
    {
        _data = Instantiate(_originalData);
        InitializeComponents();
        InitializeStates();
        Data.AnimController = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        Animator anim = _data.AnimController;
        if (anim != null)
        {
            anim.ResetTrigger("Dead");  // 혹시 남은 트리거 제거
            anim.Rebind();
            anim.Play("Idle", 0, 0f);
            anim.Update(0f);
        }

        if (_data != null) StartCoroutine(ResetNextFrame());

        _spawnProtectionTimer = _spawnProtectionDuration;
    }


    private IEnumerator ResetNextFrame()
    {
        yield return null; // 한 프레임 대기
        ResetMonster();
    }

    public void ResetMonster()
    {
        Animator anim = _data.AnimController;   // ← 먼저 백업
        Destroy(_data);
        _data = Instantiate(_originalData);
        _data.AnimController = anim;
        SpawnEffects();

        // Rigidbody 초기화
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        if (_data.IsFlying || _data.Type == MonsterType.BOSS)
        {
            rb.useGravity = false;
        }

        // 컴포넌트 초기화
        MeshCollider mc = GetComponentInChildren<MeshCollider>();
        if (mc != null) mc.enabled = true;

        Movement.IsLocked = false;
        Movement.RotationOverrideTarget = null;
        Movement.RefreshData();         // _data + _startPos 갱신

        Targeting.RestartTracking();    // 코루틴 재시작

        Combat.ResetCombat();           // _attackCooldownTimer = AttackInterval

        GetComponentInChildren<MonsterAnimationRelay>()?.SetCurrentAttackStrategy(null);

        // Animator 초기화


        // 상태 전환
        _currentState?.Exit(this);
        _currentState = _states[MonsterState.IDLE];
        Data.State = MonsterState.IDLE;
        _currentState.Enter(this);
    }

    private void SpawnEffects()
    {

        Data.GroggyEffectSpawnPoint = GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "GroggyEffectPos");
    }

    private void InitializeComponents()
    {
        _movement = GetComponent<MonsterMovement>();
        if (_movement == null)
            _movement = gameObject.AddComponent<MonsterMovement>();

        _targeting = GetComponent<MonsterTargeting>();
        if (_targeting == null)
            _targeting = gameObject.AddComponent<MonsterTargeting>();

        _combat = GetComponent<MonsterCombat>();
        if (_combat == null)
            _combat = gameObject.AddComponent<MonsterCombat>();
    }

    private void InitializeStates()
    {
        _states = new Dictionary<MonsterState, IMonsterState>
        {
            { MonsterState.IDLE, new IdleState() },
            { MonsterState.PATROL, new PatrolState() },
            { MonsterState.CHASE, new ChaseState() },
            { MonsterState.COMBAT, new CombatState() },
            { MonsterState.GETDAMAGED, new DamagedState() },
            { MonsterState.GETPARRIED, new ParriedState() },
            { MonsterState.GROGGY, new GroggyState() },
            { MonsterState.DEAD, new DeadState() }
        };
    }

    private void Start()
    {
        _targeting.StartTracking();
        ChangeState(MonsterState.IDLE);
    }

    private void Update()
    {
        if (_spawnProtectionTimer > 0)
        {
            _spawnProtectionTimer -= Time.deltaTime;

            // 보호 시간 중에 죽었다면 DeadState.Update()는 계속 실행해야 함
            if (Data.State == MonsterState.DEAD)
                _currentState?.Update(this);

            return;
        }

        if (Combat.IsAttacking)
            return;

        _currentState?.Update(this);
    }

    public void OnStunSkilled(Vector3 attackerPosition, float damage)
    {
        if (Data.Type == MonsterType.NORMAL)
        {
            Data.GroggyGauge = 0;
            ChangeState(MonsterState.GROGGY);
        }
        else if (Data.Type == MonsterType.BOSS || Data.Type == MonsterType.ELITE)
        {
            OnDamaged(attackerPosition, damage, false);
        }
    }
    public event Action<Vector3, float> OnDamagedEvent;

    public void OnDamaged(Vector3 attackerPosition, float damage, bool isSkill = false)
    {
        OnDamagedEvent?.Invoke(attackerPosition, damage);

        if (Data.IsGuard) return;

        if (Data.Type == MonsterType.NORMAL && Data.State == MonsterState.GROGGY)
        {
            Data.HP = 0;
            Movement.IsLocked = true; // 이동 잠금
        }
        else
        {
            Data.HP -= damage;
        }

        SoundManager.Instance.PlaySFX("MonsterDamaged", _damagedSoundVolume);

        //if (_blinkCoroutine != null)
        //{
        //    StopCoroutine(_blinkCoroutine);
        //}

        //_blinkCoroutine = StartCoroutine(BlinkEffect(this));

        if (Data.Type == MonsterType.BOSS)
        {
            Data.GroggyGauge -= 1;
        }

        if (Data.HP <= 0)
        {
            Movement.IsLocked = true; // 이동 잠금
            Data.IsDead = true;
            Combat.StopAttack(); // 공격 중지
            ChangeState(MonsterState.DEAD);
        }
        else if (Data.GroggyGauge <= 0 && Data.Type == MonsterType.BOSS)
        {
            ChangeState(MonsterState.GROGGY);
        }
        else
        {
            if (!Combat.IsAttacking)
            {
                ChangeState(MonsterState.GETDAMAGED);
                if (!isSkill)
                {

                    Movement.ApplyKnockback(attackerPosition, Data.KnockbackForce, Data.KnockbackDuration);
                }
            }
        }

    }

    public void OnParried()
    {

        ChangeState(MonsterState.GETPARRIED);
    }

    public void ChangeState(MonsterState newState)
    {
        if (_currentState != null && _states[newState] == _currentState)
            return;
        if (Data.IsDead && newState != MonsterState.DEAD)
            return;

        // GROGGY 중에는 GETDAMAGED 등으로 덮어쓰지 않음
        if (Data.State == MonsterState.GROGGY
            && newState != MonsterState.IDLE
            && newState != MonsterState.DEAD)
            return;

        Data.State = newState;
        _currentState?.Exit(this);
        _currentState = _states[newState];
        _currentState.Enter(this);
    }

    public void ReturnToAppropriateState()
    {
        if (Targeting.Target == null)
            ChangeState(MonsterState.IDLE);
        else
        {
            float dist = Movement.GetDistance(Targeting.Target.transform.position);
            if (dist <= Data.AttackRange)
                ChangeState(MonsterState.COMBAT);
            else if (dist <= Data.ChaseRange)
            {
                Movement.IsLocked = false; // 이동 잠금 해제
                ChangeState(MonsterState.CHASE);
            }
            else
            {
                Movement.IsLocked = false;// 이동 잠금 해제
                ChangeState(MonsterState.IDLE);
            }

        }
    }

    private IEnumerator BlinkEffect(MonsterController controller)
    {
        MeshRenderer mr = controller.GetComponentInChildren<MeshRenderer>();

        if (mr == null)
            yield break;

        float blinkDuration = 0.5f; // 경직 시간과 동일
        float blinkInterval = 0.1f; // 깜빡이는 간격
        float elapsedTime = 0f;

        // 깜빡이는 동안 반복
        while (elapsedTime < blinkDuration)
        {
            mr.enabled = false; // 숨김
            yield return new WaitForSeconds(blinkInterval);
            elapsedTime += blinkInterval;

            if (elapsedTime >= blinkDuration)
                break;

            mr.enabled = true; // 보임
            yield return new WaitForSeconds(blinkInterval);
            elapsedTime += blinkInterval;
        }

        // 최종적으로 보이게 복원
        mr.enabled = true;
    }
}