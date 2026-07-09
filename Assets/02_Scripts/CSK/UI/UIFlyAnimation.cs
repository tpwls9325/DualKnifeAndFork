using UnityEngine;
using System.Collections;

public class UIFlyInAnimation : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private float _duration = 1.0f;          // 날아오는 시간 (초)
    [SerializeField] private float _delay = 0.2f;             // 시작 전 대기 시간
    [SerializeField] private AnimationCurve _flyCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // 부드러운 연출용 커브

    private RectTransform _rectTransform;
    private Vector2 _targetAnchoredPosition; // 인스펙터 목적지 위치

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();

        // 현재 인스펙터창에 배치해둔 위치를 목적지로 기억
        _targetAnchoredPosition = _rectTransform.anchoredPosition;
    }

    private void Start()
    {
        // 애니메이션 시작 코루틴
        StartCoroutine(FlyInRoutine());
    }

    private IEnumerator FlyInRoutine()
    {
        // 설정한 딜레이만큼 대기
        if (_delay > 0)
        {
            // 대기시간 화면밖으로 이동
            SetPositionToRightOutside();
            yield return new WaitForSeconds(_delay);
        }

        // 출발지 재설정 (딜레이 도중 해상도가 바뀔 수 있으므로 출발 직전 계산)
        Vector2 startPosition = GetRightOutsidePosition();
        _rectTransform.anchoredPosition = startPosition;

        float timer = 0f;

        // 커브를 따라 목적지까지 보간 이동
        while (timer < _duration)
        {
            timer += Time.deltaTime;
            float progress = timer / _duration;

            // 애니메이션 커브 적용 (갑자기 멈추지 않고 부드럽게 감속되도록)
            float curveProgress = _flyCurve.Evaluate(progress);

            _rectTransform.anchoredPosition = Vector2.Lerp(startPosition, _targetAnchoredPosition, curveProgress);
            yield return null;
        }

        // 소수점 오차 방지, 최종 목적지 고정
        _rectTransform.anchoredPosition = _targetAnchoredPosition;
    }

    // 화면 오른쪽 바깥 위치를 계산하는 함수
    private Vector2 GetRightOutsidePosition()
    {
        // 캔버스 크기나 해상도에 대응하기 위해 부모(Canvas)의 너비를 기준으로 잡습니다.
        Canvas canvas = GetComponentInParent<Canvas>();
        float canvasWidth = canvas != null ? canvas.GetComponent<RectTransform>().rect.width : Screen.width;

        // 목적지 Y축은 유지한 채, X축만 화면 오른쪽 밖(너비 + 로고 자체 크기만큼 여유)으로 밀어냅니다.
        float outsideX = (canvasWidth * 0.5f) + (_rectTransform.rect.width * 0.5f) + 100f;

        return new Vector2(outsideX, _targetAnchoredPosition.y);
    }

    private void SetPositionToRightOutside()
    {
        _rectTransform.anchoredPosition = GetRightOutsidePosition();
    }
}