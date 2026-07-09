using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;

public class UIClearedStage : MonoBehaviour
{
    [Header("UI Component")]
    [Tooltip("화면에 나타나고 사라질 안내 패널 오브젝트")]
    [SerializeField] private GameObject guidePanel;

    [Header("Activation Condition")]
    [Tooltip("이 안내 UI가 나오기 위해 클리어해야 하는 스테이지 번호 (GameManager의 maxClearedStageIndex와 비교)")]
    [SerializeField] private int requiredClearedStage = 1;

    [Header("Delay Settings")]
    [Tooltip("게임매니저 데이터 동기화를 위해 대기할 시간 (초단위)")]
    [SerializeField] private float checkDelay = 0.1f;

    private bool isPopupOpen = false;

    IEnumerator Start()
    {
        if (guidePanel != null)
        {
            guidePanel.SetActive(false);
        }

        yield return new WaitForSeconds(checkDelay);

        if (UIClearedStageManager.Instance != null && UIClearedStageManager.Instance.HasStageBeenShown(requiredClearedStage))
        {
            Destroy(gameObject);
            yield break; // 코루틴 종료
        }

        // 게임매니저의 클리어 기록을 확인
        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.maxClearedStageIndex == requiredClearedStage)
            {
                OpenPopup();
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }

    void Update()
    {
        // 팝업이 열려있을 때 'C' 키를 누르면 닫기
        if (isPopupOpen && Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            ClosePopup();
        }
    }

    // 팝업 열기
    public void OpenPopup()
    {
        if (guidePanel != null)
        {
            guidePanel.SetActive(true);
            isPopupOpen = true;

            if (UIClearedStageManager.Instance != null)
            {
                UIClearedStageManager.Instance.MarkStageAsShown(requiredClearedStage);
            }
            // Time.timeScale = 0f;
        }
    }

    // 팝업 닫기
    public void ClosePopup()
    {
        if (guidePanel != null)
        {
            guidePanel.SetActive(false);
            isPopupOpen = false;

            // Time.timeScale = 1f;
        }
        Destroy(gameObject);
    }
}