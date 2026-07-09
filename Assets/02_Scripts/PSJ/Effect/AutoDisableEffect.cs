using UnityEngine;

public class AutoDisableEffect : MonoBehaviour
{
    [SerializeField] private float _disableTime = 1.0f;

    private void OnEnable()
    {
        // 켜지는 순간 카운트다운 시작
        Invoke(nameof(Disable), _disableTime);
    }

    private void Disable()
    {
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        CancelInvoke();
    }
}