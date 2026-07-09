using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI; 
using DG.Tweening;

// SavePoint.cs 마지막줄 연출용: 저장 완료 UI나 이펙트 실행 부분에 
// FindAnyObjectByType<UISaveNotification>()?.ShowSaveNotification("게임 저장 완료!"); <- 이걸로 교체해주시면 됩니다.

public class UISaveNotification : MonoBehaviour
{
    [Header("자식 오브젝트 연동")]
    [SerializeField] private TextMeshProUGUI _saveText;


    private void Awake()
    {
        if (_saveText == null) _saveText = GetComponentInChildren<TextMeshProUGUI>();

        SetAlpha(0f);
    }

    // 저장 완료 시 호출할 함수
    public void ShowSaveNotification(string message = "게임 저장 완료!")
    {
        if (_saveText != null) _saveText.text = message;

        _saveText.DOKill();

        StartCoroutine(NotificationRoutine());
    }

    private IEnumerator NotificationRoutine()
    {
        SetAlpha(0f);

        // DOTween 깜빡임 (0.2초 간격으로 무한 반복)
        _saveText.DOFade(1f, 0.2f).SetLoops(-1, LoopType.Yoyo);

        //  1.5초 동안 켜진 상태(여기서는 깜빡이는 상태) 유지
        yield return new WaitForSeconds(1.5f); // Fade Out 시간 고려해서 1.5초 정도로 잡으면 자연스럽습니다.

        // 연출 종료 및 부드럽게 사라짐
        _saveText.DOKill();

        // 마지막 사라지는 연출은 OnComplete를 써서 완전히 사라진 후 끔
        _saveText.DOFade(0f, 0.3f);
    }

    // 초기화를 위한 알파값 세팅 헬퍼 함수
    private void SetAlpha(float alpha)
    {
        if (_saveText != null) { Color c = _saveText.color; c.a = alpha; _saveText.color = c; }
    }

    private void OnDisable()
    {
        _saveText.DOKill();
    }
}