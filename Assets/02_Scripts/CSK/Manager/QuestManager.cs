using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class QuestManager : MonoBehaviour
{
    public static QuestManager _Instance;
    public QuestData _activeQuest; // 현재 수주한 퀘스트
    public bool _isCompleted = false;

    private float _currentTimer = 0f;
    public int _currentKillCount = 0;

    [Header("UI Reference")]
    [SerializeField] private GameObject _questUIParent;

    [Header("Reroll Settings")]
    [SerializeField] private int _rerollCost = 100; // 리롤 비용

    void Awake()
    {
        if (_Instance == null)
        {
            _Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        // 오브젝트 파괴 시 이벤트 구독 해제 (메모리 누수 방지)
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 항상 켜져 있는 부모를 태그로 찾음
        GameObject foundParent = GameObject.FindWithTag("QuestUI");

        if (foundParent != null)
        {
            _questUIParent = foundParent;

            // --- 수정 및 추가된 로직 ---

            // 1. 메인 씬(거점)으로 돌아왔을 때의 처리
            if (scene.name == "01_MainScene")
            {
                // 만약 퀘스트 조건을 달성한 상태에서 거점으로 돌아왔다면 (클리어 성공)
                if (_activeQuest != null && _isCompleted)
                {
                    Debug.Log("<color=green>퀘스트 완료 상태로 거점 복귀. 데이터를 정리합니다.</color>");
                    FinishQuestData(); // 데이터 완전히 비우기
                }
                // 조건을 달성하지 못하고 거점으로 왔다면 (사망 또는 중도 포기)
                else if (_activeQuest != null)
                {
                    CancelQuest();
                }
            }

            // 2. UI 상태 갱신 (여기서 _activeQuest가 null이면 UI가 닫힘)
            UpdateUIState();
        }
    }

    private void FinishQuestData()
    {
        _activeQuest = null;
        _isCompleted = false;
        _currentTimer = 0f;
        _currentKillCount = 0;
    }

    // UI의 표시 여부를 결정하는 핵심 함수
    private void UpdateUIState()
    {
        if (_questUIParent == null || _questUIParent.transform.childCount == 0) return;
        Transform panel = _questUIParent.transform.GetChild(0);
        if (panel != null)
        {
            bool shouldShow = (_activeQuest != null && !_isCompleted);
            panel.gameObject.SetActive(shouldShow);
        }
    }

    void Update()
    {
        // 퀘스트가 진행 중이고 아직 완료되지 않았을 때만 시간 체크
        if (_activeQuest == null || _isCompleted) return;

        // 제한 시간이 설정된 퀘스트
        if (_activeQuest._timeLimit > 0)
        {
            _currentTimer += Time.deltaTime;

            // 제한 시간 초과 시 처리
            if (_currentTimer >= _activeQuest._timeLimit)
            {
                FailQuest("시간 초과!");
            }
        }
    }

    public void CheckQuestOnStageClear()
    {
        if (_activeQuest == null || _isCompleted) return;

        Debug.Log("<color=cyan>QuestManager: 스테이지 클리어 감지. 최종 조건 검토 중...</color>");

        // 조건 1: 킬 카운트 달성 여부
        bool isKillCountOk = (_currentKillCount >= _activeQuest._targetValue);
        // 조건 2: 단순 스테이지 클리어 목적 퀘스트인지 여부
        bool isStageClearQuest = (_activeQuest._conditionType == QuestConditionType.StageClear);
        // 조건 3: 시간 초과 여부
        bool isTimeOk = (_activeQuest._timeLimit <= 0 || _currentTimer < _activeQuest._timeLimit);

        if ((isStageClearQuest || isKillCountOk) && isTimeOk)
        {
            Debug.Log($"<color=yellow> 최종 확인: 퀘스트 조건 만족! ({_activeQuest._questName})</color>");
            CompleteImmediately();
        }
        else
        {
            Debug.Log("<color=red>최종 확인: 퀘스트 조건 미달.</color>");
        }
    }

    public void UpdateProgress(QuestConditionType type, int currentValue)
    {
        if (_activeQuest == null || _isCompleted) return;
        if (_activeQuest._conditionType == type)
        {
            _currentKillCount = currentValue;
            // 실시간 달성 시 즉시 완료 
            if (_currentKillCount >= _activeQuest._targetValue) CompleteImmediately();
        }
    }

    // 퀘스트 실패 (초기화)
    public void CancelQuest()
    {
        if (_activeQuest == null) return;

        Debug.Log("<color=orange>퀘스트 취소: 플레이어 사망 또는 강제 종료</color>");

        // 데이터 초기화
        _activeQuest = null;
        _isCompleted = false;
        _currentTimer = 0f;
        _currentKillCount = 0;

        // UI 갱신 (UpdateUIState 내부에서 _activeQuest가 null이면 UI를 끔)
        UpdateUIState();
    }

    private void FailQuest(string reason)
    {
        Debug.Log($"<color=red>퀘스트 실패: {reason}</color>");
        CancelQuest();
    }

    // 의뢰소에서 퀘스트 수주 시 호출
    public void AcceptQuest(QuestData quest)
    {
        _activeQuest = quest;
        _isCompleted = false;
        _currentTimer = 0f;      // 타이머 리셋
        _currentKillCount = 0;   // 카운트 리셋

        if (_activeQuest._setHp > 0 && PlayerManager.Instance != null)
        {
            PlayerManager.Instance.MaxHP = _activeQuest._setHp;
            // UI 갱신을 위해 PlayerManager에 이미 있는 Heal(0) 활용
            PlayerManager.Instance.Heal(0);
        }

        UpdateUIState();
    }

    // 클리어 처리
    private void CompleteImmediately()
    {
        if (_isCompleted) return;
        _isCompleted = true;

        if (Economy.Instance != null) Economy.Instance.AddGold(_activeQuest._rewardGold);
        ApplyPlayerRewards();
        UpdateUIState();
    }

    private void ApplyPlayerRewards()
    {
        if (PlayerManager.Instance == null) return;

        // 공격력 보상
        if (_activeQuest._bonusAttackPower > 0)
        {
            PlayerManager.Instance.AttackDamage += _activeQuest._bonusAttackPower;
        }

        // 이동 속도 보상
        if (_activeQuest._bonusMoveSpeed > 0)
        {
            PlayerManager.Instance.MoveSpeed += _activeQuest._bonusMoveSpeed;
        }

        // 최대 체력 보상
        if (_activeQuest._bonusHp > 0)
        {
            PlayerManager.Instance.MaxHP += _activeQuest._bonusHp;
            // 늘어난 만큼 현재 체력도 회복 (기존 Heal 함수 활용)
            PlayerManager.Instance.Heal(_activeQuest._bonusHp);
        }
    }

    //  퀘스트 랜덤 목록 생성
    // UI에서 퀘스트 세 개 뽑을 때 호출
    public List<QuestData> GetNewQuestSelection(int count)
    {
        if (QuestDatabase._Instance == null) return new List<QuestData>();
        return QuestDatabase._Instance.GetRandomQuests(count);
    }

    //  리롤 시도 로직
    // UI의 리롤 버튼에서 호출, 돈이 있으면 true를 반환하고 소지금 감소
    public bool TryReroll()
    {
        if (Economy.Instance != null && Economy.Instance.CanAfford(_rerollCost))
        {
            Economy.Instance.SpendGold(_rerollCost);
            Debug.Log($"리롤 성공! {_rerollCost} 골드 소모.");
            return true;
        }

        Debug.Log("골드가 부족하여 리롤할 수 없습니다.");
        return false;
    }

    //  현재 진행률 계산 UI 바
    // "5/10 마리 처치" 처럼 0.5f 같은 수치를 반환
    public float GetProgressPercentage()
    {
        if (_activeQuest == null) return 0f;
        return Mathf.Clamp01((float)_currentKillCount / _activeQuest._targetValue);
    }
    // 남은 시간 비율
    public float GetTimePercentage()
    {
        if (_activeQuest == null || _activeQuest._timeLimit <= 0) return 1f;
        return Mathf.Clamp01(1f - (_currentTimer / _activeQuest._timeLimit));
    }
}