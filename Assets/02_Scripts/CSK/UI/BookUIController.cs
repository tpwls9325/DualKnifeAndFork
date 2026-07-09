using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class BookUIController : MonoBehaviour
{
    [Header("Page Transforms")]
    [SerializeField] private RectTransform leftPage;
    [SerializeField] private RectTransform rightPage;

    [Header("Content Settings")]
    [SerializeField] private CanvasGroup contentCanvasGroup; // 페이지 안의 글자, 버튼들을 묶은 CanvasGroup

    [Header("Tween Settings")]
    [SerializeField] private float openDuration = 0.6f;
    [SerializeField] private float contentFadeDuration = 0.3f;

    private Sequence openSequence;

    private void OnEnable()
    {
        // 오브젝트가 활성화(SetInActive -> SetActive)되는 순간 
        // 자동으로 책 펼치기 연출을 실행합니다.
        OpenBookUI();
    }

    [ContextMenu("Open Book UI")]
    public void OpenBookUI()
    {
        // 기존에 돌고 있던 트윈이 있다면 초기화
        openSequence?.Kill();

        // 1. 초기 상태 설정 (스케일 0, 콘텐츠 투명)
        leftPage.localScale = new Vector3(0, 1, 1);
        rightPage.localScale = new Vector3(0, 1, 1);
        if (contentCanvasGroup != null) contentCanvasGroup.alpha = 0f;

        // 2. 시퀀스 생성
        openSequence = DOTween.Sequence();

        // 왼쪽, 오른쪽 페이지가 동시에 X축으로 펼쳐짐
        // Ease.OutCubic이나 OutBack을 쓰면 연출이 훨씬 맛깔나집니다.
        openSequence.Join(leftPage.DOScaleX(1f, openDuration).SetEase(Ease.OutCubic));
        openSequence.Join(rightPage.DOScaleX(1f, openDuration).SetEase(Ease.OutCubic));

        // 3. 페이지가 다 펼쳐진 후 내부 텍스트/버튼 페이드 인
        if (contentCanvasGroup != null)
        {
            openSequence.Append(contentCanvasGroup.DOFade(1f, contentFadeDuration));
        }
    }

    [ContextMenu("Close Book UI")]
    public void CloseBookUI()
    {
        openSequence?.Kill();
        openSequence = DOTween.Sequence();

        // 닫힐 때는 내부 콘텐츠가 먼저 사라지고 책이 접힙니다.
        if (contentCanvasGroup != null)
        {
            openSequence.Append(contentCanvasGroup.DOFade(0f, contentFadeDuration));
        }

        openSequence.Append(leftPage.DOScaleX(0f, openDuration).SetEase(Ease.InCubic));
        openSequence.Join(rightPage.DOScaleX(0f, openDuration).SetEase(Ease.InCubic));
    }
}