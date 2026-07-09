using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement; 
using System.Collections;

public class TitleSceneManager : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject _panelTitle;
    [SerializeField] private MainMenuPanel _mainMenuPanel; 
    [SerializeField] private SettingPanel _settingPanel;   

    [Header("Audio Settings")]
    [SerializeField] private AudioSource _bgmSource;       // 인스펙터에서 SceneManager의 AudioSource 연결
    public AudioSource BgmSource => _bgmSource;
    [Range(0.1f, 3f)]
    [SerializeField] private float _fadeDuration = 1.0f;

    private InputSystem_Actions _inputActions;
    private bool _isTitleActive = true;

    private void Awake()
    {
        _inputActions = new InputSystem_Actions();
    }

    private void Start()
    {
        UpdateCursorState(true);

        _mainMenuPanel.gameObject.SetActive(false);
        _settingPanel.gameObject.SetActive(false);

        // 메인 메뉴 패널의 이벤트에 함수 연결
        _mainMenuPanel.OnStartGame += () => StartCoroutine(FadeOutAndLoadScene("01_BaseCamp"));
        _mainMenuPanel.OnClickSettings += OpenSettings;
    }

    private void UpdateCursorState(bool isVisible)
    {
        Cursor.visible = isVisible;
        Cursor.lockState = isVisible ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private void OnEnable()
    {
        _inputActions.Enable();
        _inputActions.UI.Click.performed += OnAnyInputPerformed;
        _inputActions.UI.AnyKey.performed += OnAnyInputPerformed;
    }

    private void OnDisable()
    {
        _inputActions.UI.Click.performed -= OnAnyInputPerformed;
        _inputActions.UI.AnyKey.performed -= OnAnyInputPerformed;
        _inputActions.Disable();
    }

    private void OnAnyInputPerformed(InputAction.CallbackContext context)
    {
        if (_isTitleActive)
        {
            UpdateCursorState(true);
            _isTitleActive = false;
            _mainMenuPanel.gameObject.SetActive(true);
        }
    }

    private void OpenSettings()
    {
        _settingPanel.gameObject.SetActive(true);
    }

    private IEnumerator FadeOutAndLoadScene(string sceneName)
    {
        UpdateCursorState(false);

        if (_bgmSource != null)
        {
            float startVolume = _bgmSource.volume;
            float timer = 0f;

            while (timer < _fadeDuration)
            {
                timer += Time.deltaTime;
                // 인스펙터에서 설정한 시간동안 볼륨을 0으로 줄임
                _bgmSource.volume = Mathf.Lerp(startVolume, 0f, timer / _fadeDuration);
                yield return null;
            }

            _bgmSource.Stop();
        }
        SceneManager.LoadScene(sceneName);
    }
}