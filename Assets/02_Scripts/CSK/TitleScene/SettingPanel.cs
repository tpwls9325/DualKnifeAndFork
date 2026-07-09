using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections;

public class SettingPanel : MonoBehaviour
{
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Button _closeButton; 
    [SerializeField] private AudioSource _targetAudioSource;

    public Slider sfxSlider;

    private void Start()
    {
        // 씬이 시작될 때 UISoundManager에 저장된 값을 오디오 소스에 즉시 적용
        ApplySavedVolume();

        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveAllListeners(); // 중복 방지
            _closeButton.onClick.AddListener(Close);
        }
        // 초기값 설정
        if (sfxSlider != null && UISoundManager.Instance != null)
        {
            sfxSlider.value = UISoundManager.Instance.SfxVolume;

            // 슬라이더 값이 변경될 때마다 매니저의 함수 호출
            sfxSlider.onValueChanged.AddListener(delegate { OnSfxSliderChanged(); });
        }
    }

    private void OnEnable()
    {
        // 우선적으로 타이틀 씬 매니져 검색
        TitleSceneManager titleManager = Object.FindFirstObjectByType<TitleSceneManager>();
        if (titleManager != null && titleManager.BgmSource != null)
        {
            _targetAudioSource = titleManager.BgmSource;
        }
        // BGMListner(BGM태그) 검색
        else
        {
            BgmListener mainBgm = Object.FindFirstObjectByType<BgmListener>();

            if (mainBgm != null)
            {
                _targetAudioSource = GameObject.FindWithTag("BGM")?.GetComponent<AudioSource>();
            }
        }

        RefreshData();        
        StartCoroutine(SelectSliderNextFrame());
    }

    private void ApplySavedVolume()
    {
        if (UISoundManager.Instance != null && _targetAudioSource != null)
        {
            _targetAudioSource.volume = UISoundManager.Instance.BgmVolume;
            Debug.Log($"메인 씬 볼륨 적용 완료: {UISoundManager.Instance.BgmVolume}");
        }
    }

    public void RefreshData()
    {
        if (UISoundManager.Instance == null)
        {
            Debug.LogWarning("UISoundManager가 씬에 없습니다!");
            return;
        }

        float savedVolume = UISoundManager.Instance.BgmVolume;

        // UI 슬라이더 위치를 저장된 값으로 동기화
        if (_bgmSlider != null)
        {
            _bgmSlider.onValueChanged.RemoveAllListeners(); // 리스너 중복 방지
            _bgmSlider.value = savedVolume;
            _bgmSlider.onValueChanged.AddListener(OnBgmVolumeChanged);
        }

        // 현재 씬의 오디오 소스 볼륨을 즉시 변경, 타이틀에서 설정한 값이 게임 씬 BGM에도 적용
        if (_targetAudioSource != null)
        {
            _targetAudioSource.volume = savedVolume;
        }
    }

    private void OnBgmVolumeChanged(float value)
    {
        if (UISoundManager.Instance != null)
        {
            UISoundManager.Instance.BgmVolume = value;
        }

        if (_targetAudioSource != null)
        {
            _targetAudioSource.volume = value;
        }
    }

    public void OnSfxSliderChanged()
    {
        UISoundManager.Instance.SetSfxVolume(sfxSlider.value);
    }

    private IEnumerator SelectSliderNextFrame()
    {
        yield return null; // 한 프레임 대기

        if (_bgmSlider != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(_bgmSlider.gameObject);
        }
    }

    // 닫기 로직
    public void Close()
    {
        // 패널 비활성화
        gameObject.SetActive(false);

        if (EscUIManager.Instance != null)
        {
            EscUIManager.Instance.FocusFirstButton();
        }
        else
        {
            MainMenuPanel mainUI = UnityEngine.Object.FindFirstObjectByType<MainMenuPanel>();
            if (mainUI != null)
            {
                mainUI.FocusSettingButton();
            }
        }
    }

    void Update()
    {
        // ESC로 창 닫기
        if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame)
        {
            Close();
        }
    }
}