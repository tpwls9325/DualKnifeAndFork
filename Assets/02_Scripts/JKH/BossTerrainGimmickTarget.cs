using System.Collections;
using UnityEngine;

public class BossTerrainGimmickTarget : MonoBehaviour
{
    [Header("이동 대상 루트 (비워두면 자기 자신)")]
    [SerializeField] private Transform movingRoot;

    [Header("이동 목적지")]
    [SerializeField] private Transform moveDestination;

    [Header("목적지로 이동하는 속도")]
    [SerializeField] private float moveSpeed = 6f;

    [Header("목적지에 머무는 시간")]
    [SerializeField] private float stayDuration = 1.5f;

    [Header("복귀 시간")]
    [SerializeField] private float returnDuration = 0.6f;

    private Vector3 _originalPosition;
    private bool _isRunning;
    private Coroutine _runningCoroutine;

    private void Awake()
    {
        if (movingRoot == null)
            movingRoot = transform;

        _originalPosition = movingRoot.position;
    }

    public void TriggerByBossAttack(GameObject attacker = null)
    {
        if (_isRunning)
            return;

        if (movingRoot == null)
            return;

        if (moveDestination == null)
        {
            return;
        }

        _runningCoroutine = StartCoroutine(CoMoveAndReturn());
    }

    public void ForceReturnToOriginal(float forceReturnDuration)
    {
        if (movingRoot == null)
            return;

        if (_runningCoroutine != null)
        {
            StopCoroutine(_runningCoroutine);
            _runningCoroutine = null;
        }

        _runningCoroutine = StartCoroutine(CoForceReturnToOriginal(forceReturnDuration));
    }

    private IEnumerator CoMoveAndReturn()
    {
        _isRunning = true;

        yield return StartCoroutine(CoMoveToDestinationLinear());

        yield return new WaitForSeconds(stayDuration);

        yield return StartCoroutine(CoReturnWithSlowDown(returnDuration));

        _isRunning = false;
        _runningCoroutine = null;
    }

    private IEnumerator CoForceReturnToOriginal(float forceReturnDuration)
    {
        _isRunning = true;

        yield return StartCoroutine(CoReturnWithSlowDown(forceReturnDuration));

        _isRunning = false;
        _runningCoroutine = null;
    }

    private IEnumerator CoMoveToDestinationLinear()
    {
        float safeMoveSpeed = Mathf.Max(0.01f, moveSpeed);
        Vector3 targetPosition = moveDestination.position;

        while (Vector3.Distance(movingRoot.position, targetPosition) > 0.001f)
        {
            movingRoot.position = Vector3.MoveTowards(
                movingRoot.position,
                targetPosition,
                safeMoveSpeed * Time.deltaTime
            );

            yield return null;
        }

        movingRoot.position = targetPosition;
    }

    private IEnumerator CoReturnWithSlowDown(float duration)
    {
        if (duration <= 0f)
        {
            movingRoot.position = _originalPosition;
            yield break;
        }

        Vector3 startPosition = movingRoot.position;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / duration);
            float easedT = EaseOutQuad(t);

            movingRoot.position = Vector3.Lerp(startPosition, _originalPosition, easedT);

            yield return null;
        }

        movingRoot.position = _originalPosition;
    }

    private float EaseOutQuad(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }
}
