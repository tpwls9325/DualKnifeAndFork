using System.Collections.Generic;
using UnityEngine;

public class UIClearedStageManager : MonoBehaviour
{
    public static UIClearedStageManager Instance { get; private set; }

    // 이미 활성화되어 보여진 스테이지 번호들을 저장하는 리스트(중복 방지)
    private HashSet<int> shownStages = new HashSet<int>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;

            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public bool HasStageBeenShown(int stageIndex)
    {
        return shownStages.Contains(stageIndex);
    }

    public void MarkStageAsShown(int stageIndex)
    {
        if (!shownStages.Contains(stageIndex))
        {
            shownStages.Add(stageIndex);
        }
    }
}