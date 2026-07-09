using UnityEngine;
using System.Collections;

public class MonsterTargeting : MonoBehaviour
{
    private MonsterController _controller;
    private GameObject _target;
    private float _targetLostTime = 0f;
    private float _targetingInterval = 0.2f; // 타겟 감지 간격
    private const float TARGET_LOST_TIMEOUT = 0.5f; // 0.5초 이상 감지 안 되면 타겟 해제

    public GameObject Target => _target;

    public bool TargetingLock { get; set; } = false;

    private void Awake()
    {
        _controller = GetComponent<MonsterController>();
    }

    public void StartTracking()
    {
        StartCoroutine(TrackingRoutine());
    }

    public void ResetController()
    {
        _controller = GetComponent<MonsterController>();
    }

    public void RestartTracking()
    {
        StopAllCoroutines(); // 기존 코루틴 정리
        TargetingLock = false;
        _target = null;
        StartTracking();
    }

    private IEnumerator TrackingRoutine()
    {
        while (!TargetingLock)
        {
            Collider[] colliders = Physics.OverlapSphere(
              transform.position,
              _controller.Data.ChaseRange > 0
                  ? _controller.Data.ChaseRange
                  : _controller.Data.AttackRange, // ChaseRange가 0이면 AttackRange 사용
              _controller.Data.TargetLayer);

            if (colliders.Length > 0)
            {
                _target = colliders[0].gameObject;
                _targetLostTime = 0f; // 타겟 감지 시 타이머 리셋
                _controller.Movement.LookAt(_target.transform.position);
            }
            else
            {
                // 타겟 감지 안 될 때 타이머 증가
                _targetLostTime += _targetingInterval;
                
                // 일정 시간 이상 감지 안 되면 타겟 해제
                if (_targetLostTime >= TARGET_LOST_TIMEOUT)
                {
                    _target = null;
                }
            }
            
            yield return new WaitForSeconds(_targetingInterval);
        }
    }

    public float GetDistanceToTarget()
    {
        return _target != null ? Vector3.Distance(transform.position, _target.transform.position) : float.MaxValue;
    }

    public bool IsTargetInRange(float range)
    {
        return _target != null && GetDistanceToTarget() <= range;
    }
}