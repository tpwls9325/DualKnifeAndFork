using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

public class StageSelector : MonoBehaviour
{
    [Header("시작 시 포커스할 버튼")]
    [SerializeField] private List<Button> _stageButtons = new List<Button>();

    private GameObject _player;

    private void Awake()
    {
        _player = GameObject.FindWithTag("Player");
    }

    private void OnEnable()
    {
        RefreshStageButtons();

        // 플레이어 조작 비활성화
        PlayerBase player = Object.FindFirstObjectByType<PlayerBase>();
        if (player != null)
        {
            player.DisableInput();
        }

        StartCoroutine(FocusFirstButtonRoutine());
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        // 패널이 닫힐 때 플레이어 조작 다시 켜기
        PlayerBase player = Object.FindFirstObjectByType<PlayerBase>();
        if (player != null) player.EnableInput();
    }

    private void RefreshStageButtons()
    {
        if (GameManager.Instance == null) return;

        int maxCleared = GameManager.Instance.maxClearedStageIndex;

        for (int i = 0; i < _stageButtons.Count; i++)
        {
            if (_stageButtons[i] == null) continue;

            // 스테이지 해금 로직
            _stageButtons[i].interactable = (i == 0 || i <= maxCleared);

            // 해금이 안 된 버튼은 방향키 이동 차단
            var nav = _stageButtons[i].navigation;
            nav.mode = _stageButtons[i].interactable ? Navigation.Mode.Automatic : Navigation.Mode.None;
            _stageButtons[i].navigation = nav;
        }
    }

    void Update()
    {
        // C 키를 눌렀을 때 패널 닫기
        if (Keyboard.current.cKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame) // esc 키 추가
        {
            // 패널이 닫힐 때 플레이어 조작 다시 켜기
            PlayerBase player = Object.FindFirstObjectByType<PlayerBase>();
            if (player != null) player.EnableInput();

            gameObject.SetActive(false);
            return;
        }

        // X 키를 눌렀을 때 실행
        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            ExecuteSelectedButton();
        }
    }

    private void ExecuteSelectedButton()
    {
        // 현재 포커스 된 게임 오브젝트 가져오기
        GameObject currentSelected = EventSystem.current.currentSelectedGameObject;

        if (currentSelected != null)
        {
            // 선택된 오브젝트에 Button 컴포넌트 확인
            Button btn = currentSelected.GetComponent<Button>();
            if (btn != null && btn.interactable)
            {
                int index = _stageButtons.IndexOf(btn);
                MoveToBattleScene(index);
            }
        }
    }

    public void MoveToBattleScene(int stageIndex)
    {
        if (GameManager.Instance == null) return;

        // 리스트 인덱스(0, 1, 2)를 실제 스테이지 번호(1, 2, 3)로 변환
        int realStageNumber = stageIndex + 1;

        // 직접 SceneManager를 부르지 않고, GameManager의 안전한 메서드 호출
        GameManager.Instance.EnterBattle(realStageNumber);
    }

    private IEnumerator FocusFirstButtonRoutine()
    {
        yield return new WaitForSecondsRealtime(0.1f);

        // 첫 번째 버튼 무조건 켜져있음 (항상 포커스)
        if (_stageButtons.Count > 0 && _stageButtons[0] != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            _stageButtons[0].Select();
        }
    }
}