using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class EscUIManager : MonoBehaviour
{
    public static EscUIManager Instance { get; private set; }

    [Header("설정할 UI 패널")]
    [SerializeField] private GameObject _menuPanel;
    [SerializeField] private GameObject _settingPanel; // 설정 패널 (SettingPanel)

    [Header("처음 선택될 버튼")]
    [SerializeField] private GameObject _firstSelectedButton; // Resume 버튼

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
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
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CloseMenu();
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        bool escPressed = Keyboard.current.escapeKey.wasPressedThisFrame;
        bool cPressed = Keyboard.current.cKey.wasPressedThisFrame;

        // esc키로 열고 c키로 닫기
        if (escPressed || (IsAnyUIActive() && cPressed))
        {
            HandleEscapeInput();
        }

        // UI가 켜져 있을 때만 x키로 버튼 실행
        if (IsAnyUIActive() && Keyboard.current.xKey.wasPressedThisFrame)
        {
            HandleConfirmInput();
        }
    }

    private void HandleEscapeInput()
    {
        // 설정창이 켜져 있다면 설정창만 닫고 메인 메뉴로 포커스 이동
        if (_settingPanel != null && _settingPanel.activeSelf)
        {
            CloseSettings();
        }
        // 설정창은 꺼져 있는데 메인 메뉴가 켜져 있다면 전체 닫기
        else if (_menuPanel != null && _menuPanel.activeSelf)
        {
            CloseMenu();
        }
        // 3. 아무것도 안 켜져 있다면 메인 메뉴 열기
        else
        {
            OpenMenu();
        }
    }

    private void HandleConfirmInput()
    {
        GameObject current = EventSystem.current.currentSelectedGameObject;
        if (current != null)
        {
            Button btn = current.GetComponent<Button>();
            if (btn != null && btn.interactable) btn.onClick.Invoke();
        }
    }

    private bool IsAnyUIActive() => (_menuPanel != null && _menuPanel.activeSelf) || (_settingPanel != null && _settingPanel.activeSelf);

    // 메뉴 열기 전용 함수
    public void OpenMenu()
    {
        if (_menuPanel == null) return;

        _menuPanel.SetActive(true);
        Time.timeScale = 0f; // 게임 일시 정지

        SetPlayerInputActive(false);

        FocusFirstButton();

        UpdateCursorState(true);
    }

    // 메뉴 닫기 전용 함수 (시간 복구 포함)
    public void CloseMenu()
    {
        if (_menuPanel != null) _menuPanel.SetActive(false);
        if (_settingPanel != null) _settingPanel.SetActive(false);

        Time.timeScale = 1f; // 게임 재개
        UpdateCursorState(false);

        StopCoroutine(nameof(RestorePlayerInputRoutine));
        StartCoroutine(RestorePlayerInputRoutine());
    }

    private IEnumerator RestorePlayerInputRoutine()
    {
        // 첫번째 프레임 대기 (메뉴 닫힐떄 플레이어 입력 제어)
        yield return null;
        // 두 번째 프레임까지 대기
        yield return null;

        SetPlayerInputActive(true);
    }

    private void SetPlayerInputActive(bool active)
    {
        // 씬에서 PlayerBase를 가진 오브젝트를 찾습니다.
        // 태그를 쓴다면 "Player" GameObject.FindWithTag("Player")
        PlayerBase player = Object.FindAnyObjectByType<PlayerBase>();

        if (player != null)
        {
            player.enabled = active;

            if (active) player.EnableInput();
            else player.DisableInput();
        }
    }

    public void OpenSettings()
    {
        if (_settingPanel != null)
        {
            _settingPanel.SetActive(true);
            _settingPanel.GetComponent<SettingPanel>()?.RefreshData();

            UpdateCursorState(true);
        }
    }

    public void CloseSettings()
    {
        if (_settingPanel != null)
        {
            _settingPanel.SetActive(false);
            StartCoroutine(FocusFirstButtonRoutine());

            UpdateCursorState(true);
        }
    }

    public void RestartAndReturnToBase()
    {
        // 시간 정지 복구
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ReturnToBase();
        }
    }

    public void FocusFirstButton()
    {
        StartCoroutine(FocusFirstButtonRoutine());
    }

    private IEnumerator FocusFirstButtonRoutine()
    {
        // 한 프레임 대기 (UI 상태 업데이트 완료 보장)
        yield return null;

        if (_firstSelectedButton != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(_firstSelectedButton);

            // 시각적으로도 선택된 것을 확인하기 위해 하이라이트 강제 적용
            var selectable = _firstSelectedButton.GetComponent<Selectable>();
            selectable?.Select();
            selectable?.OnSelect(null);
        }
    }

    private void UpdateCursorState(bool isVisible)
    {
        Cursor.visible = isVisible;
        Cursor.lockState = isVisible ? CursorLockMode.None : CursorLockMode.Locked;
    }

    // 게임 종료 함수
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif

    }
}