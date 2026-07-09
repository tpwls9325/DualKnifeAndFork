using System.Collections;
using UnityEngine;

public class MonsterMovement : MonoBehaviour
{

    [SerializeField] LayerMask _wallMask;          // 인스펙터에서 Ground/Wall 레이어 체크
    [SerializeField] float _knockbackBuffer = 0.1f; // 벽에서 살짝 떨어져 멈추기 위한 여유

    [SerializeField] float _soundDelay = 0.5f; // 이동 사운드 간격
    [Range(0f, 1f)][SerializeField] float _moveSoundVolume = 0.3f; // 이동 사운드 볼륨
    float _soundTimer = 0f;

    private MonsterData _data;
    private MonsterTargeting _targeting;
    private Vector3 _startPos;
    private Vector3 _patrolDest;
    private Rigidbody _rb;

    private Vector3 _currentFlyingTarget;
    private Vector3 _flyingPatrolMin;
    private Vector3 _flyingPatrolMax;
    private bool _isReturning;
    private bool _movedThisFrame = false;


    public bool IsLocked { get; set; } = false;

    public Transform RotationOverrideTarget { get; set; } = null;
    public Quaternion RotationOverrideValue { get; set; }

    private void Start()
    {
        _data = GetComponent<MonsterController>().Data;
        _rb = GetComponent<Rigidbody>();
        _targeting = GetComponent<MonsterTargeting>();
        InitPatrolPos();
    }

    private void InitPatrolPos()
    {
        _startPos = transform.position;
        _patrolDest = _startPos + (transform.right * -(_data.PatrolRange));

        // 비행 몬스터 범위 초기화
        if (_data.IsFlying)
        {
            float halfPatrolRange = _data.PatrolRange / 2f;
            float halfHeight = _data.FlyingHeightRange / 2f;
            _flyingPatrolMin = _startPos + new Vector3(-halfPatrolRange, -halfHeight, 0f);
            _flyingPatrolMax = _startPos + new Vector3(halfPatrolRange, halfHeight, 0f);
            _currentFlyingTarget = _startPos;
        }
    }

    private void MoveToFly(Vector3 target, float speed)
    {
        if (_data.State == MonsterState.CHASE)
        {
            _currentFlyingTarget = target;
        }
        else
        {
            // 현재 목표에 도착했으면 새로운 랜덤 위치 설정
            if (Vector3.Distance(transform.position, _currentFlyingTarget) < 0.5f)
            {
                _currentFlyingTarget = new Vector3(
                    Random.Range(_flyingPatrolMin.x, _flyingPatrolMax.x),
                    Random.Range(_flyingPatrolMin.y, _flyingPatrolMax.y),
                    _startPos.z
                );
            }
        }
        // 현재 목표로 이동
        transform.position = Vector3.MoveTowards(transform.position, _currentFlyingTarget, speed * Time.deltaTime);
        LookAt(_currentFlyingTarget);
    }


    public void MoveTo(Vector3 target, float speed)
    {
        if (IsLocked) return;
        if (_data.IsFlying) { MoveToFly(target, speed); return; }

        _movedThisFrame = true;
        MoveSound();

        Vector3 dir = new Vector3(
            target.x - transform.position.x, 0f,
            target.z - transform.position.z).normalized;

        // 목적지 근처면 속도 멈추고 리턴
        float distPos = new Vector3(
            target.x - transform.position.x,
            0f,
            target.z - transform.position.z).magnitude;

        if (distPos < 0.3f)
        {
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            return;
        }

        // 낭떠러지 체크
        if (_data.Type == MonsterType.NORMAL)
        {
            Vector3 checkPos = transform.position + dir * 0.8f + Vector3.up * 0.1f;
            if (!Physics.Raycast(checkPos, Vector3.down, 2f, _wallMask))
            {
                _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
                return;
            }
        }

        _rb.linearVelocity = new Vector3(dir.x * speed, _rb.linearVelocity.y, dir.z * speed);
        LookAt(target);
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position + transform.forward * 0.8f + Vector3.up * 0.1f, Vector3.down * 2f);
    }

    public void RefreshData()
    {
        _data = GetComponent<MonsterController>().Data;
        InitPatrolPos(); // 순찰 위치도 현재 위치 기준으로 재설정
    }

    private void MoveSound()
    {
        if (_soundTimer < _soundDelay)
        {
            _soundTimer += Time.deltaTime;
            return;
        }
        if (_rb.linearVelocity.magnitude < 0.1f) return;

        if (_targeting != null && _targeting.Target != null)
        {
            float distToPlayer = Vector3.Distance(transform.position, _targeting.Target.transform.position);
            if (distToPlayer > 5f) return;
        }

        SoundManager.Instance.PlaySFX("MonsterWalk", _moveSoundVolume);
        _soundTimer = 0f;
    }

    public void LookAt(Vector3 target)
    {
        if (IsLocked)
        {
            return;
        }
        Vector3 lookTarget = new Vector3(target.x, transform.position.y, target.z);
        transform.LookAt(lookTarget);
    }

    public float GetDistance(Vector3 target)
    {
        return Vector3.Distance(transform.position, target);
    }

    public Vector3 GetStartPos() => _startPos;

    public Vector3 GetPatrolDest()
    {
        // 현재 반환 위치 결정
        Vector3 destination = _isReturning ? _startPos : _patrolDest;

        // 목표 도착 후 상태 전환 준비 (PatrolState에서 IDLE로 돌아갈 때)
        // 다음 순찰을 위해 상태 토글
        _isReturning = !_isReturning;

        return destination;
    }

    public void ApplyKnockback(Vector3 attackerPosition, float force, float duration)
    {
        StartCoroutine(KnockbackRoutine(attackerPosition, force, duration));
    }

    private void LateUpdate()
    {
        if (RotationOverrideTarget != null)
            RotationOverrideTarget.rotation = RotationOverrideValue;

        if (IsLocked)
        {
            _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
            return;
        }

        Vector3 pos = transform.position;
        pos.z = _startPos.z;  // 시작 Z값으로 고정
        transform.position = pos;
    }


    private IEnumerator KnockbackRoutine(Vector3 attackerPosition, float force, float duration)
    {
        Vector3 pushDir = (transform.position - attackerPosition);
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude < 0.0001f) yield break;   // 공격자와 같은 위치면 방향 산출 불가
        pushDir.Normalize();

        Vector3 origin = transform.position + Vector3.up * 0.5f;   // 바닥 닿지 않는 높이로 살짝 올림

        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;

            float step = force * Time.deltaTime;

            // 다음 한 발짝 거리에 벽이 있나 검사
            if (Physics.Raycast(
                    origin,
                    pushDir,
                    out RaycastHit hit,
                    step + _knockbackBuffer,
                    _wallMask))
            {
                // 벽 직전까지만 이동하고 종료
                float safeDistance = Mathf.Max(0f, hit.distance - _knockbackBuffer);
                transform.position += pushDir * safeDistance;
                yield break;
            }

            transform.position += pushDir * step;
            origin += pushDir * step;     // 다음 프레임 검사 원점도 같이 이동
            yield return null;
        }
    }
}