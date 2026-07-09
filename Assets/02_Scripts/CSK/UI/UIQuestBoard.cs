using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIQuestBoard : MonoBehaviour
{
    public GameObject _uiPanel;      // 팝업 패널
    public Button[] _questButtons;   // 3개의 버튼
    public Text[] _questTexts;       // 3개의 퀘스트 설명 텍스트

    private List<QuestData> _displayedQuests;

    public void ShowSelection()
    {
        _uiPanel.SetActive(true);
        _displayedQuests = QuestDatabase._Instance.GetRandomQuests(3);

        int displayCount = Mathf.Min(_questButtons.Length, _displayedQuests.Count);

        for (int i = 0; i < _questButtons.Length; i++)
        {
            if (i < displayCount)
            {
                _questButtons[i].gameObject.SetActive(true); // 버튼 활성화
                int index = i;
                _questTexts[i].text = $"{_displayedQuests[i]._questName}\n{_displayedQuests[i]._description}";

                _questButtons[i].onClick.RemoveAllListeners();
                _questButtons[i].onClick.AddListener(() => SelectQuest(index));
            }
            else
            {
                _questButtons[i].gameObject.SetActive(false); // 퀘스트가 모자라면 버튼 비활성화
            }
        }
    }

    void SelectQuest(int index)
    {
        // 선택한 퀘스트를 매니저에 등록
        QuestManager._Instance.AcceptQuest(_displayedQuests[index]);

        _uiPanel.SetActive(false);
    }
}