using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene Names")]
    public string baseSceneName = "01_BaseCamp";
    public string Stage1SceneName = "02_Stage1";
    public string Stage2SceneName = "03_Stage2";
    public string Stage3SceneName = "04_Stage3";

    [Header("Stage Management")]
    public int selectedStageIndex = 1;
    public int maxClearedStageIndex = 0;

    [Header("Transition Settings")]
    [SerializeField] private float _transitionDelay = 1.0f; // 카메라 대기 시간

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
            Destroy(gameObject);
    }

    // 거점 -> 전투 스테이지 선택 후 진입
    public void EnterBattle(int stageIndex)
    {
        selectedStageIndex = stageIndex;
        PlayerManager.Instance._currentLocation = PlayerCondition.COMBAT;

        // 전투 씬 로드
        Debug.Log($"스테이지 {stageIndex} 진입. 전투 씬 로드 중...");
        if (stageIndex == 1)
            SceneManager.LoadScene(Stage1SceneName);
        else if (stageIndex == 2)
            SceneManager.LoadScene(Stage2SceneName);
        else if (stageIndex == 3)
            SceneManager.LoadScene(Stage3SceneName); // 임시로 2 씬 재사용
    }

    // 전투 -> 거점 사망 시 
    public void OnPlayerDead()
    {
        Debug.Log("플레이어 사망. 거점으로 강제 귀환합니다.");

        StartCoroutine(DeadSequenceRoutine());
    }

    private IEnumerator DeadSequenceRoutine()
    {
        // 1. (선택) 사망 애니메이션이나 슬로우 모션 연출
        // Time.timeScale = 0.5f; 

        // 2. 현실 시간 기준으로 1.5초 대기 (Time.timeScale 영향 안 받음)
        yield return new WaitForSecondsRealtime(1.0f);

        // 3. 시간 배율 원복
        Time.timeScale = 1.0f;

        // 4. 거점 귀환 실행
        ReturnToBase();
    }

    // 전투 -> 거점 스테이지 클리어 시
    public void OnStageClear()
    {
        Debug.Log($"스테이지 {selectedStageIndex} 클리어!");

        // 다음 스테이지 해금 로직
        if (selectedStageIndex > maxClearedStageIndex)
        {
            maxClearedStageIndex = selectedStageIndex;
        }

        if (maxClearedStageIndex >= 1)
        {
            PlayerManager.Instance.IsDashUpgradeUnlocked = true;
        }
        if (maxClearedStageIndex >=2)
        {
            PlayerManager.Instance.CurrentUpgradeType = WeaponType.CLEAVER;
        }
        if (maxClearedStageIndex >= 3)
        {
            PlayerManager.Instance.CurrentUpgradeType = WeaponType.CHOPSTICK;
        }
           
        ReturnToBase();
        //Invoke("ReturnToBase", 1.0f);
    }

    public void ReturnToBase()
    {
        if (PlayerManager.Instance != null)
        {
            // 물약 효과 초기화 CSK=========================//
            PlayerManager.Instance.ResetPotionEffects();

            var player = PlayerManager.Instance.GetCurrentPlayer();
            if (player != null)
            {
                //player.ChangeInternalState(PlayerState.IDLE);
                //player.StopAllCoroutines(); // 진행 중인 판정 코루틴 중단
                player.ResetPlayerActions(); // 플레이어 행동 초기화
            }

            PlayerManager.Instance._currentLocation = PlayerCondition.BASE;
            PlayerManager.Instance.HP = PlayerManager.Instance.MaxHP;
            PlayerManager.Instance._currentKnifeSkillGauge = 100;
            PlayerManager.Instance._currentForkSkillGauge = 100;
        }
        SceneManager.LoadScene(baseSceneName);

    }


    public void StartTransitionDelay()
    {
        StartCoroutine(TransitionDelayRoutine());
    }

    private IEnumerator TransitionDelayRoutine()
    {
        // 1. 게임 시간 정지 (애니메이션, 물리 정지)
        Time.timeScale = 0f;

        // 2. 카메라가 따라갈 시간을 줍니다. 
        yield return new WaitForSecondsRealtime(_transitionDelay);

        // 3. 게임 재개
        Time.timeScale = 1f;
        Debug.Log("카메라 정렬 완료 - 게임 재개");
    }

}
