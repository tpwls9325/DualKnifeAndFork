using UnityEngine;
using TMPro;

public class UIQuestProgress : MonoBehaviour
{
    [Header("UI Elements")]
    public GameObject _contentPanel; // 실제 배경과 글자가 있는 자식 패널
    [SerializeField] private TMP_Text _titleText;   // 퀘스트 제목
    [SerializeField] private TMP_Text _goalText;    // 퀘스트 목표 (설명 + 카운트)

    void Update()
    {
        // 매 프레임 매니저의 데이터를 체크하여 텍스트 갱신
        if (_contentPanel != null && _contentPanel.activeSelf)
        {
            RefreshUI();
        }
    }

    private void RefreshUI()
    {
        if (QuestManager._Instance == null || QuestManager._Instance._activeQuest == null) return;

        var manager = QuestManager._Instance;
        _titleText.text = manager._activeQuest._questName;
        _goalText.text = $"{manager._activeQuest._description} ({manager._currentKillCount} / {manager._activeQuest._targetValue})";
    }
}