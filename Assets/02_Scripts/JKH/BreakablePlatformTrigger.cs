using UnityEngine;

public class BreakablePlatformTrigger : MonoBehaviour
{
    [SerializeField] private BreakablePlatform platform;

    private void Awake()
    {
        if (platform == null)
            platform = GetComponentInParent<BreakablePlatform>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (platform == null)
            return;

        platform.TryBreak(other);
    }
}
