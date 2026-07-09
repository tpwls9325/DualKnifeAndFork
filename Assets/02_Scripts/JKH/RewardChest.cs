using System.Collections;
using UnityEngine;

public class RewardChest : MonoBehaviour, IChildTriggerReceiver
{
    [Header("상자 뚜껑 피벗")]
    [SerializeField] private Transform chestLid;

    [Header("뚜껑 열림 각도")]
    [SerializeField] private Vector3 lidOpenEulerAngle = new Vector3(-90f, 0f, 0f);

    [Header("뚜껑 열림 시간")]
    [SerializeField] private float lidOpenDuration = 0.35f;

    [Header("획득 골드")]
    [SerializeField] private int rewardGold = 100;

    [Header("획득 후 상자 비활성화까지 시간")]
    [SerializeField] private float disableDelayAfterReward = 1f;

    [Header("트리거 루트 (비워두면 자기 자신 기준)")]
    [SerializeField] private Transform triggerRoot;

    private Quaternion _lidClosedRotation;
    private bool _hasLidClosedRotation;
    private bool _isRewardClaimed;
    private bool _isProcessing;

    private void Awake()
    {
        CacheLidClosedRotation();
        SetupChildRelays();
    }

    private void OnEnable()
    {

        if (!_isRewardClaimed)
        {
            _isProcessing = false;
            RestoreLidClosedRotation();
        }
    }


    private void OnTriggerEnter(Collider other)
    {
        TryClaimReward(other);
    }

    public void OnChildTriggerEnter(Collider childCollider, Collider other)
    {
        TryClaimReward(other);
    }

    public void OnChildTriggerExit(Collider childCollider, Collider other)
    {

    }

    public void ResetChestState()
    {
        StopAllCoroutines();

        _isRewardClaimed = false;
        _isProcessing = false;

        CacheLidClosedRotation();
        RestoreLidClosedRotation();
        SetupChildRelays();
    }

    private void TryClaimReward(Collider other)
    {
        if (_isRewardClaimed || _isProcessing)
            return;

        if (!IsPlayer(other))
            return;

        StartCoroutine(CoClaimReward());
    }

    private IEnumerator CoClaimReward()
    {
        _isProcessing = true;
        _isRewardClaimed = true;

        AddRewardGold();

        yield return StartCoroutine(CoOpenLid());

        if (disableDelayAfterReward > 0f)
            yield return new WaitForSeconds(disableDelayAfterReward);

        _isProcessing = false;
        gameObject.SetActive(false);
    }

    private void AddRewardGold()
    {
        if (Economy.Instance == null)
        {
            return;
        }

        Economy.Instance.AddGold(rewardGold);
    }

    private IEnumerator CoOpenLid()
    {
        if (chestLid == null)
            yield break;

        CacheLidClosedRotation();

        Quaternion startRotation = chestLid.localRotation;
        Quaternion endRotation = _lidClosedRotation * Quaternion.Euler(lidOpenEulerAngle);

        if (lidOpenDuration <= 0f)
        {
            chestLid.localRotation = endRotation;
            yield break;
        }

        float timer = 0f;

        while (timer < lidOpenDuration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / lidOpenDuration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            chestLid.localRotation = Quaternion.Lerp(startRotation, endRotation, easedT);

            yield return null;
        }

        chestLid.localRotation = endRotation;
    }

    private void CacheLidClosedRotation()
    {
        if (_hasLidClosedRotation)
            return;

        if (chestLid == null)
            return;

        _lidClosedRotation = chestLid.localRotation;
        _hasLidClosedRotation = true;
    }

    private void RestoreLidClosedRotation()
    {
        if (chestLid == null)
            return;

        CacheLidClosedRotation();

        if (!_hasLidClosedRotation)
            return;

        chestLid.localRotation = _lidClosedRotation;
    }

    private bool IsPlayer(Collider other)
    {
        if (other == null)
            return false;

        PlayerBase playerBase = other.GetComponent<PlayerBase>();
        if (playerBase == null)
            playerBase = other.GetComponentInParent<PlayerBase>();

        if (playerBase != null)
            return true;

        Transform current = other.transform;

        while (current != null)
        {
            if (current.CompareTag("Player"))
                return true;

            current = current.parent;
        }

        return false;
    }

    private void SetupChildRelays()
    {
        Transform root = triggerRoot == null ? transform : triggerRoot;

        if (root == null)
            return;

        Collider[] childColliders = root.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < childColliders.Length; i++)
        {
            Collider col = childColliders[i];

            if (col == null)
                continue;

            if (col.transform == transform)
                continue;

            if (!col.isTrigger)
                continue;

            ChildTriggerRelay relay = col.GetComponent<ChildTriggerRelay>();

            if (relay == null)
                relay = col.gameObject.AddComponent<ChildTriggerRelay>();

            relay.Initialize(this);
        }
    }
}
