using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChopStickBossController : MonoBehaviour
{
    [Header("유닛 설정")]
    [SerializeField] private GameObject _chopStickPrefab;
    [SerializeField] private Transform _spawnApos;
    [SerializeField] private Transform _spawnBpos;

    [Header("공유 HP")]
    [SerializeField] private float _sharedMaxHp = 300f;

    [Header("그로기")]
    [SerializeField] private float _sharedGroggyGauge = 15f;
    [SerializeField] private float _groggyDuration = 3f;
    private float _currentGroggyGauge;
    private bool _isGroggy = false;

    [Header("마스터 패턴")]
    [SerializeField] private float _masterPatternInterval = 8f;
    [SerializeField] private float _initialDelay = 2f;
    [SerializeField] private List<ChopStickBossPattern> _phase1Patterns;
    [SerializeField] private List<ChopStickBossPattern> _phase2Patterns;

    [Header("페이즈 2")]
    [SerializeField] private float _phase2Threshold = 0.5f;

    [Header("웨이포인트")]
    [SerializeField] private Transform[] _waypoints; // 인스펙터에서 자식 빈 오브젝트 할당

    private Coroutine _masterPatternCoroutine;
    private MonsterController _unitA;
    private MonsterController _unitB;
    [SerializeField] private float _sharedHp;
    private bool _isPhase2 = false;
    private bool _phase2Triggered = false;
    private bool _isDead = false;

    private void Start()
    {
        _sharedHp = _sharedMaxHp;
        _currentGroggyGauge = _sharedGroggyGauge;
        SpawnUnits();
        _masterPatternCoroutine = StartCoroutine(MasterPatternRoutine());
    }


    public void SpawnUnits()
    {
        GameObject StickA = Instantiate(_chopStickPrefab,
            _spawnApos.position, Quaternion.identity);
        GameObject StickB = Instantiate(_chopStickPrefab,
            _spawnBpos.position, Quaternion.identity);

        _unitA = StickA.GetComponent<MonsterController>();
        _unitB = StickB.GetComponent<MonsterController>();

        StickA.GetComponent<ChopStickUnit>().SetMaster(this);
        StickB.GetComponent<ChopStickUnit>().SetMaster(this);
    }

    public void OnUnitDamaged(Vector3 attackerPos, float damage)
    {
        if (_isDead) return;

        _sharedHp -= damage;
        _currentGroggyGauge--;

        if (_currentGroggyGauge <= 0 && !_isGroggy)
        {
            StartCoroutine(GroggyRoutine());
        }

        if (_sharedHp <= 0)
        {
            _isDead = true;
            KillAllUnits();
        }
    }

    private IEnumerator GroggyRoutine()
    {
        _isGroggy = true;
        StopCoroutine(_masterPatternCoroutine);  // 패턴 중단

        _unitA.ChangeState(MonsterState.GROGGY);
        _unitB.ChangeState(MonsterState.GROGGY);

        yield return new WaitForSeconds(_groggyDuration);

        _currentGroggyGauge = _sharedGroggyGauge; // 게이지 초기화
        _isGroggy = false;

        // 패턴 루틴 재시작
        _masterPatternCoroutine = StartCoroutine(MasterPatternRoutine());
    }

    private void KillAllUnits()
    {
        StopAllCoroutines();
        if (_unitA != null)
        {
            _unitA.Data.IsDead = true;
            _unitA.ChangeState(MonsterState.DEAD);
        }
        if (_unitB != null)
        {
            _unitB.Data.IsDead = true;
            _unitB.ChangeState(MonsterState.DEAD);
        }

        gameObject.SetActive(false); // 보스 컨트롤러 비활성화
    }

    private IEnumerator MasterPatternRoutine()
    {
        yield return new WaitForSeconds(_initialDelay);

        while (!_isDead)
        {
            yield return new WaitForSeconds(_masterPatternInterval);
            if (_isDead) yield break;

            yield return new WaitUntil(() =>
                !_unitA.Combat.IsAttacking && !_unitB.Combat.IsAttacking);

            var patterns = _isPhase2 && _phase2Patterns?.Count > 0
                ? _phase2Patterns : _phase1Patterns;

            if (patterns == null || patterns.Count == 0) continue;

            var selected = patterns[Random.Range(0, patterns.Count)];
            GameObject target = _unitA.Targeting.Target ?? _unitB.Targeting.Target;

            LockUnits(true);
            yield return StartCoroutine(
                selected.ExecutePattern(_unitA, _unitB, target, _waypoints));
            LockUnits(false);
        }
    }

    private IEnumerator Phase2Transition()
    {
        LockUnits(true);
        yield return new WaitUntil(() =>
            !_unitA.Combat.IsAttacking && !_unitB.Combat.IsAttacking);

        // 여기에 페이즈 전환 연출 추가 가능
        yield return new WaitForSeconds(1.5f);

        _unitA.Data.AnimController.speed = 1.3f;
        _unitB.Data.AnimController.speed = 1.3f;

        LockUnits(false);
    }

    public void LockUnits(bool lockState)
    {
        if (_unitA != null) _unitA.Movement.IsLocked = lockState;
        if (_unitB != null) _unitB.Movement.IsLocked = lockState;
    }
}