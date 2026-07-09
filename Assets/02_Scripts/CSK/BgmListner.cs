using UnityEngine;

public class BgmListener : MonoBehaviour
{
    private AudioSource _audioSource;

    private void Start()
    {
        _audioSource = GetComponent<AudioSource>();

        // UISoundManager 인스턴스가 존재하는지 확인 후 볼륨 적용
        if (UISoundManager.Instance != null)
        {
            _audioSource.volume = UISoundManager.Instance.BgmVolume;
            Debug.Log("배경음 볼륨이 적용되었습니다: " + UISoundManager.Instance.BgmVolume);
        }
        else
        {
            Debug.LogWarning("UISoundManager를 찾을 수 없습니다! 기본 볼륨으로 재생합니다.");
        }
    }
}