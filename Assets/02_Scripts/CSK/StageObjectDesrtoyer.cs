using UnityEngine;

public class StageObjectDestroyer : MonoBehaviour
{
    [Header("파괴 조건")]
    [Tooltip("이 스테이지를 클리어하면 오브젝트가 파괴됩니다.")]
    [SerializeField] private int _targetStageIndex = 1;

    void Start()
    {
        CheckDestroyCondition();
    }

    public void CheckDestroyCondition()
    {
        if (GameManager.Instance == null) return;

        // 현재 최대 클리어 스테이지가 설정한 스테이지 번호보다 크거나 같으면 파괴
        if (GameManager.Instance.maxClearedStageIndex >= _targetStageIndex)
        {
            Debug.Log($"{gameObject.name} : 스테이지 {_targetStageIndex} 클리어 데이터가 확인되어 오브젝트를 파괴합니다.");
            Destroy(gameObject);
        }
    }
}