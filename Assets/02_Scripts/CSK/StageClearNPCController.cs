using UnityEngine;
using System.Collections;

public class StageNPCController : MonoBehaviour
{
    [Header("해금 조건")]
    [SerializeField] private int _requiredClearStage = 1; // 이 스테이지를 클리어해야 나타남

    [Header("제어할 오브젝트")]
    [SerializeField] private GameObject _setObject;
    public bool IsObjectActive = false;

    private void Start()
    {
        // 씬이 열릴 때 딱 한 번만 해금 여부를 검사합니다.
        StartCoroutine(CheckUnlockRoutine());
    }

    private IEnumerator CheckUnlockRoutine()
    {
        // PlayerManager의 Start() 내부 LoadGame()이 완전히 끝날 때까지 1프레임 대기
        yield return new WaitForEndOfFrame();

        // 매니저나 제어할 오브젝트가 없으면 에러 방지 후 종료
        if (GameManager.Instance == null || _setObject == null) yield break;

        // 매 프레임 도는 Update를 버리고, 여기서 딱 한 번만 깔끔하게 판별!
        if (GameManager.Instance.maxClearedStageIndex >= _requiredClearStage)
        {
            _setObject.SetActive(true);
        }
        else
        {
            _setObject.SetActive(false);
        }
    }
}