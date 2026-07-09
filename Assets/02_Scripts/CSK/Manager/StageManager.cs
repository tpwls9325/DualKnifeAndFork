using UnityEngine;

public class StageManager : MonoBehaviour
{
    [Header("감시 대상")]
    [SerializeField] private GameObject _clearPortal;

    private bool _isProcessFinished = false;
    private int _currentKillCount = 0;

    private void LateUpdate()
    {
        if (_isProcessFinished) return;

        // 포탈 활성화 감지 (스테이지 클리어 시점)
        if (_clearPortal != null && _clearPortal.activeSelf)
        {
            _isProcessFinished = true;
            OnStageClearSuccess();
        }
    }

    public void OnEnemyKilled()
    {
        if (_isProcessFinished) return;
        _currentKillCount++;

        if (QuestManager._Instance != null)
        {
            QuestManager._Instance.UpdateProgress(QuestConditionType.KillCount, _currentKillCount);
        }
    }

    private void OnStageClearSuccess()
    {
        Debug.Log("StageManager: 포탈 활성화! QuestManager에 최종 확인 요청.");

        if (QuestManager._Instance != null)
        {
            // QuestManager에게 판단을 넘김
            QuestManager._Instance.CheckQuestOnStageClear();
        }

    }
}