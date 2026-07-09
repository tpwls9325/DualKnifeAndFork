using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 몬스터의 모든 게임 데이터를 관리하는 ScriptableObject
/// </summary>
[CreateAssetMenu(fileName = "MonsterData", menuName = "Scriptable Objects/MonsterData")]
public class MonsterData : ScriptableObject
{
    #region Basic Info
    [Header("기본 정보")]
    [SerializeField] private string _name = "슬라임";
    [SerializeField] private MonsterType _type = MonsterType.NORMAL;
    [SerializeField] private MonsterState _state = MonsterState.IDLE;
    [SerializeField] private float _hp = 10;
    [SerializeField] private float _maxHp = 10;

    [SerializeField] private float _moveSpeed = 3f;

    [SerializeField] private bool _isFlying = false;
    [SerializeField] private float _flyingHeightRange = 3f;  // Y축 정찰 범위
    [SerializeField] private LayerMask _targetLayer;
    private Animator _animController;

    #region Properties - Basic
    public string Name => _name;

    public MonsterType Type
    {
        get => _type;
        set => _type = value;
    }

    public MonsterState State
    {
        get => _state;
        set => _state = value;
    }

    public float MoveSpeed => _moveSpeed;

    public float HP
    {
        get => _hp;
        set => _hp = value;
    }

    public float MaxHp => _maxHp;

    public bool IsFlying => _isFlying;
    public float FlyingHeightRange => _flyingHeightRange;

    public LayerMask TargetLayer => _targetLayer;

    public Animator AnimController
    {
        get => _animController;
        set => _animController = value;
    }
    #endregion

    #endregion

    #region Idle
    [Header("IDLE 정보")]
    [SerializeField] private float _idleTime = 2f;
    #region Properties - Idle
    public float IdleTime => _idleTime;
    #endregion

    #endregion

    #region Patrol
    [Header("PATROL 정보")]
    [SerializeField] private float _patrolRange = 10f;
    [SerializeField] private float _patrolTime = 2f;

    #region Properties - Patrol
    public float PatrolRange => _patrolRange;
    public float PatrolTime => _patrolTime;
    #endregion

    #endregion

    #region Chase
    [Header("CHASE 정보")]
    [SerializeField] private float _chaseSpeed = 5f;
    [SerializeField] private float _chaseRange = 8f;
    [SerializeField] private float _chaseTime = 3f;

    #region Properties - Chase
    public float ChaseSpeed => _chaseSpeed;
    public float ChaseRange => _chaseRange;
    public float ChaseTime => _chaseTime;
    #endregion

    #endregion

    #region Combat
    [Header("COMBAT 정보")]
    [SerializeField] private float _attackDamage = 5;
    [SerializeField] private float _attackRange = 3f;
    [SerializeField] private float _attackRadius = 1f;
    [SerializeField] private float _attackInterval = 3f;
    [SerializeField][Range(0, 1)] private float _parryingAttackChance;
    [SerializeField] private List<MonsterAttackStrategy> _normalAttack;
    [SerializeField] private List<MonsterAttackStrategy> _parryableAttack;

    [Header("페이즈 2")]

    [SerializeField] private float _phase2Threshold = 0.5f;
    [SerializeField] private MonsterAttackStrategy _phase2TransitionPattern; // 1회용 패턴
    [SerializeField] private float _phase2SpeedMultiplier = 1f; // 공격속도 배율



    #region Properties - Combat
    public float AttackDamage => _attackDamage;
    public float AttackRange => _attackRange;
    public float AttackRadius => _attackRadius;
    public float AttackInterval => _attackInterval;
    public float ParryingAttackChance => _parryingAttackChance;
    public List<MonsterAttackStrategy> NormalAttack => _normalAttack;
    public List<MonsterAttackStrategy> ParryableAttack => _parryableAttack;

    public float Phase2Threshold => _phase2Threshold;
    public MonsterAttackStrategy Phase2TransitionPattern => _phase2TransitionPattern;
    public float Phase2SpeedMultiplier => _phase2SpeedMultiplier;
    #endregion

    #endregion

    #region Damaged
    [Header("GetDamaged 정보")]
    [SerializeField] private float _knockbackForce = 5f;
    [SerializeField] private float _knockbackDuration = 0.2f;
    [SerializeField] private float _blinkTime = 1f;

    private bool _isGuard = false;

    #region Properties - Damaged
    public float KnockbackForce => _knockbackForce;
    public float KnockbackDuration => _knockbackDuration;
    public float BlinkTime => _blinkTime;
    public bool IsGuard
    {
        get => _isGuard;
        set => _isGuard = value;
    }
    #endregion

    #endregion

    #region Parried
    [Header("GetParried 정보")]
    [SerializeField] private bool _isParriable;

    #region Properties - Parried
    public bool IsParriable
    {
        get => _isParriable;
        set => _isParriable = value;
    }


    #endregion

    #endregion

    #region Groggy
    [Header("Groggy 정보")]
    [SerializeField] private float _groggyTime = 3f;
    [SerializeField] private int _groggyGauge = 3;
    [SerializeField] private int _maxGroggyGauge = 3;

    private Transform _groggyEffectSpawnPoint;

    #region Properties - Groggy

    public Transform GroggyEffectSpawnPoint
    {
        get => _groggyEffectSpawnPoint;
        set => _groggyEffectSpawnPoint = value;
    }

    public float GroggyTime => _groggyTime;

    public int GroggyGauge
    {
        get => _groggyGauge;
        set => _groggyGauge = value;
    }
    public int MaxGroggyGauge => _maxGroggyGauge;

    #endregion

    #endregion

    #region Dead
    [Header("Dead 정보")]
    [SerializeField] private int _dropGold = 10;
    [SerializeField] private bool _isDead = false;
    #region Properties - Dead
    public int DropGold => _dropGold;
    public bool IsDead
    {
        get => _isDead;
        set => _isDead = value;
    }
    #endregion
    #endregion
}













