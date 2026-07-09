using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; 
using UnityEngine.InputSystem;
using System.Collections;
using System;

public class MainMenuPanel : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button _btnStart;
    [SerializeField] private Button _btnSettings;
    [SerializeField] private Button _btnExit;

    public Action OnStartGame;
    public System.Action OnClickSettings;

    private void Start()
    {
        _btnStart.onClick.AddListener(() => OnStartGame?.Invoke());
        _btnSettings.onClick.AddListener(() => OnClickSettings?.Invoke());
        _btnExit.onClick.AddListener(ExitGame);
    }

    private void OnEnable()
    {
        StartCoroutine(SelectFirstButtonLater());
    }

    private IEnumerator SelectFirstButtonLater()
    {
        yield return null; // 한 프레임 대기
        if (_btnStart != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(_btnStart.gameObject);
        }
    }

    private void Update()
    {
        // X키로 현재 선택된 버튼 실행
        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            GameObject current = EventSystem.current.currentSelectedGameObject;
            if (current != null)
            {
                Button btn = current.GetComponent<Button>();
                if (btn != null && btn.interactable) btn.onClick.Invoke();
            }
        }
    }

    public void FocusSettingButton()
    {
        if (_btnSettings != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(_btnSettings.gameObject);
        }
    }

    private void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}