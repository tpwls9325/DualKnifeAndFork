using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "[S1-P1]TerrainChangeData", menuName = "Game Data/Terrain Change Data")]
public class TerrainChangeData : ScriptableObject
{
    [System.Serializable]
    public class TerrainChangeActionSetting
    {
        [Header("ChangeActive")]
        [SerializeField] private bool changeActive = true;

        [Header("콜라이더 엇박")]
        [SerializeField] private bool colliderOffset = false;

        [Header("이동 시간")]
        [SerializeField] private float moveDuration = 1f;

        public bool ChangeActive => changeActive;
        public bool ColliderOffset => colliderOffset;
        public float MoveDuration => moveDuration;
    }

    [Header("사용 스폰 포인트 수")]
    [Tooltip("0이면 현재 스테이지의 모든 스폰 포인트를 사용합니다. 1 이상이면 스폰 포인트 목록의 앞에서부터 해당 개수만 사용합니다.")]
    [SerializeField, Min(0)] private int spawnPointUseCount = 0;

    [Header("지형 변화 액션 목록")]
    [SerializeField] private List<TerrainChangeActionSetting> actions = new List<TerrainChangeActionSetting>();

    public int SpawnPointUseCount => Mathf.Max(0, spawnPointUseCount);
    public List<TerrainChangeActionSetting> Actions => actions;

    public int ActionCount
    {
        get
        {
            if (actions == null)
                return 0;

            return actions.Count;
        }
    }

    public TerrainChangeActionSetting GetAction(int index)
    {
        if (actions == null)
            return null;

        if (index < 0 || index >= actions.Count)
            return null;

        return actions[index];
    }
}
