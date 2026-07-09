using System.Collections.Generic;
using UnityEngine;

public class QuestDatabase : MonoBehaviour
{
    public static QuestDatabase _Instance;
    public List<QuestData> _allQuests = new List<QuestData>();

    void Awake()
    {
        _Instance = this;
        //LoadAllQuestsAutomatically();
    }

    //[ContextMenu("Load All Quests Now")] // 인스펙터에서 수동으로 실행하고 싶을 때
    //public void LoadAllQuestsAutomatically()
    //{
    //    QuestData[] loadedQuests = Resources.LoadAll<QuestData>("Quests");
    //    _allQuests = new List<QuestData>(loadedQuests);
    //    Debug.Log($"<color=green>{_allQuests.Count}개의 퀘스트를 성공적으로 로드했습니다.</color>");
    //}

    // 랜덤하게 3개를 뽑아주는 함수
    public List<QuestData> GetRandomQuests(int count)
    {
        List<QuestData> selection = new List<QuestData>();
        List<QuestData> tempPool = new List<QuestData>(_allQuests);

        for (int i = 0; i < count; i++)
        {
            if (tempPool.Count == 0) break;
            int randomIndex = Random.Range(0, tempPool.Count);
            selection.Add(tempPool[randomIndex]);
            tempPool.RemoveAt(randomIndex); // 중복 방지
        }
        return selection;
    }
}