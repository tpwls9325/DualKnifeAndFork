using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class UIQuestSelector : MonoBehaviour
{
    [Header("Quest UI Elements")]
    public Button[] _questButtons;
    public TMP_Text[] _titleTexts;   // 제목 칸 3개
    public TMP_Text[] _descTexts;    // 내용 칸 3개
    public TMP_Text[] _rewardTexts;  // 보상 칸 3개
    public Button _rerollButton;

    [Header("Status UI Connection")]
    [Tooltip("스테이터스 UI 하단에 위치한 진행 상태 패널")]
    public GameObject _questProgressPanel;

    private List<QuestData> _displayedQuests;
    private int _currentSelectedIndex = 0;
    private bool _hasGenerated = false;
    private GameObject _player;

    private bool _canReroll = true;

    private void Awake()
    {
        _player = GameObject.FindWithTag("Player");
    }

    private void OnEnable()
    {
        //  플레이어 입력 제어
        PlayerBase player = Object.FindFirstObjectByType<PlayerBase>();
        if (player != null) player.DisableInput();

        //  퀘스트 생성 수락한 게 없을 때만 새로
        if (QuestManager._Instance._activeQuest == null && !_hasGenerated)
        {
            RefreshQuests();
            _hasGenerated = true;
            _canReroll = true; 
        }

        //  이미 선택된 퀘스트가 있는지 확인하여 인덱스 및 UI 세팅
        CheckAcceptedQuestStatus();
        UpdateVisualSelection();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        // 플레이어 제어 복구 (기존 로직 유지)
        PlayerBase player = Object.FindFirstObjectByType<PlayerBase>();
        if (player != null) player.EnableInput();
    }

    // 이미 퀘스트를 수락했는지 체크하고 UI 상태를 결정하는 함수
    private void CheckAcceptedQuestStatus()
    {
        var activeQuest = QuestManager._Instance._activeQuest;

        if (activeQuest != null)
        {
            SetRerollButtonVisual(false);

            for (int i = 0; i < _questButtons.Length; i++)
            {
                // 현재 표시된 리스트 중 수락한 퀘스트와 이름이 같은 것을 찾음
                if (i < _displayedQuests.Count && _displayedQuests[i]._questName == activeQuest._questName)
                {
                    _currentSelectedIndex = i; // 포커스 고정
                    _questButtons[i].interactable = true;
                    _questButtons[i].image.color = Color.white;
                }
                else
                {
                    // 나머지는 선택 불가 및 회색 처리
                    _questButtons[i].interactable = false;
                    _questButtons[i].image.color = Color.gray;
                }
            }
        }
        else
        {
            // 수락한 게 없으면 모든 버튼 정상화
            SetRerollButtonVisual(_canReroll);

            for (int i = 0; i < _questButtons.Length; i++)
            {
                _questButtons[i].interactable = true;
                _questButtons[i].image.color = Color.white;
            }
        }
    }

    void Update()
    {
        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            gameObject.SetActive(false);
            return;
        }

        // 퀘스트 수락 전 상태일 때만 조작 가능
        if (QuestManager._Instance._activeQuest == null)
        {
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame && _currentSelectedIndex < 3)
                ChangeSelection(-1);
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame && _currentSelectedIndex < 3)
                ChangeSelection(1);

            // R 키: 리롤
            if (Keyboard.current.rKey.wasPressedThisFrame && _canReroll)
            {
                RerollQuests();
            }
            // X 키: 현재 선택된 퀘스트 수락
            if (Keyboard.current.xKey.wasPressedThisFrame)
                SelectQuest(_currentSelectedIndex);
        }

        UpdateVisualSelection();
    }

    // 리롤 버튼의 비주얼과 상호작용을 제어하는 함수
    private void SetRerollButtonVisual(bool available)
    {
        if (_rerollButton != null)
        {
            _rerollButton.interactable = available;
            // 리롤 불가 시 회색, 가능 시 흰색(원래색)
            _rerollButton.image.color = available ? Color.white : Color.gray;
        }
    }

    private void ChangeSelection(int dir)
    {
        _currentSelectedIndex = Mathf.Clamp(_currentSelectedIndex + dir, 0, 2);
    }

    private void UpdateVisualSelection()
    {
        // 선택된 것만 커지게 함 (수락 후 진입 시 해당 퀘스트가 선택된 상태이므로 커진 상태 유지)
        for (int i = 0; i < _questButtons.Length; i++)
        {
            bool isSelected = (i == _currentSelectedIndex);
            _questButtons[i].transform.localScale = Vector3.one * (isSelected ? 1.15f : 1.0f);
        }
    }

    public void RefreshQuests()
    {
        if (QuestDatabase._Instance == null) return;
        _displayedQuests = QuestDatabase._Instance.GetRandomQuests(3);
        for (int i = 0; i < _questButtons.Length; i++)
        {
            if (i < _displayedQuests.Count)
            {
                // 제목, 내용, 보상을 각각의 텍스트 오브젝트에 할당
                if (i < _titleTexts.Length) _titleTexts[i].text = _displayedQuests[i]._questName;
                if (i < _descTexts.Length) _descTexts[i].text = _displayedQuests[i]._description;
                if (i < _rewardTexts.Length) _rewardTexts[i].text = $"{_displayedQuests[i]._rewardGold} G";
            }
        }
    }

    private void RerollQuests()
    {
        if (QuestManager._Instance.TryReroll())
        {
            // 2. 골드 차감에 성공했을 때만 퀘스트 목록을 갱신
            RefreshQuests();

            // 3. UI 내부적으로도 리롤 기회 소진 처리 (한 번만 가능하게 고정)
            _canReroll = false;
            SetRerollButtonVisual(false);

            Debug.Log("리롤 성공: 골드가 차감되었고 기회를 모두 사용했습니다.");
        }
        else
        {
            Debug.Log("리롤 실패: 골드가 부족하거나 리롤할 수 없는 상태입니다.");
        }
    }

    private void SelectQuest(int index)
    {
        if (_displayedQuests == null || index >= _displayedQuests.Count) return;
        QuestManager._Instance.AcceptQuest(_displayedQuests[index]);

        // 2. 스테이터스 UI 밑의 진행 패널 활성화
        if (_questProgressPanel != null)
        {
            _questProgressPanel.SetActive(true);

            // 만약 텍스트를 바로 갱신해야 한다면 스크립트를 참조해서 호출
            // var progressScript = _questProgressPanel.GetComponent<QuestProgressUI>();
            // if(progressScript != null) progressScript.RefreshDisplay();
        }

        // 수락 후 즉시 UI 상태 업데이트 (회색 처리 등)
        CheckAcceptedQuestStatus();
        gameObject.SetActive(false);
    }

    private void SetPlayerControl(bool state)
    {
        if (_player == null) return;
        var input = _player.GetComponent<PlayerInput>();
        if (input != null)
        {
            if (state)
            {
                if (gameObject.activeInHierarchy) StartCoroutine(RestoreInputDelay(input));
                else input.enabled = true;
            }
            else input.enabled = false;
        }
    }

    private IEnumerator RestoreInputDelay(PlayerInput input)
    {
        yield return null;
        yield return null;
        if (input != null) input.enabled = true;
    }
}