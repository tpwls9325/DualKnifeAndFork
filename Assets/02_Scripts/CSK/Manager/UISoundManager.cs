using UnityEngine;

public class UISoundManager : MonoBehaviour
{
    public static UISoundManager Instance;

    [Header("Audio Player")]
    [SerializeField] private AudioSource _sfxSource; // 효과음 전용 스피커

    [Header("UI Clips")]
    public AudioClip moveSound;   // 키보드 이동 시 (Select)
    public AudioClip submitSound; // 선택 시

    // 설정값들을 보관할 변수
    public float BgmVolume = 0.5f;
    public float SfxVolume = 0.5f;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 씬 변경 시에도 유지

            if (_sfxSource == null) // 스피커 자동 생성
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
                _sfxSource.spatialBlend = 0f; // 2D 소리로 설정
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SetSfxVolume(float volume)
    {
        SfxVolume = volume;
        _sfxSource.volume = SfxVolume; // 현재 소스에 즉시 반영
    }

    public void PlayMoveSound()
    {
        if (moveSound != null) _sfxSource.PlayOneShot(moveSound);
    }

    public void PlaySubmitSound()
    {
        if (submitSound != null) _sfxSource.PlayOneShot(submitSound);
    }
}