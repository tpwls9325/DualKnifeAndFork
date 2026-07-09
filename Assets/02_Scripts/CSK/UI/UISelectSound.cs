using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; 

public class UISelectSound : MonoBehaviour, ISelectHandler, ISubmitHandler
{
    [Header("개별 사운드 (비워두면 기본음 재생)")]
    public AudioClip _customMoveSound;   // 이 버튼만의 이동음
    public AudioClip _customSubmitSound; // 이 버튼만의 결정음

    // 키보드 방향키로 버튼에 포커스가 갔을 때 실행
    public void OnSelect(BaseEventData eventData)
    {
        if (UISoundManager.Instance != null)
        {
            // 개별 사운드 재생, 없으면 매니저의 기본음 재생
            if (_customMoveSound != null)
                UISoundManager.Instance.GetComponent<AudioSource>().PlayOneShot(_customMoveSound);
            else
                UISoundManager.Instance.PlayMoveSound();
        }
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (UISoundManager.Instance != null)
        {
            // 개별 사운드 재생, 없으면 매니저의 기본음 재생
            if (_customSubmitSound != null)
                UISoundManager.Instance.GetComponent<AudioSource>().PlayOneShot(_customSubmitSound);
            else
                UISoundManager.Instance.PlaySubmitSound();
        }
    }
}