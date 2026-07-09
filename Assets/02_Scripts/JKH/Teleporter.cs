using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Teleporter : MonoBehaviour, IChildTriggerReceiver
{
    public enum PortalType
    {
        NORMAL,
        TOFIELD,
        TOBASE
    }

    [Header("텔레포트 목적지")]
    [SerializeField] private Transform destinationPoint;

    [Header("트리거 루트 (비워두면 자기 자신 기준)")]
    [SerializeField] private Transform triggerRoot;

    [Header("포탈 타입")]
    [SerializeField] private PortalType portalType = PortalType.NORMAL;

    [Header("UI 연출")]
    [SerializeField] private GameObject _portalMoveUI;
    [SerializeField] private float _displayTime = 0.5f;

    private string targetTag = "Player";
    private Transform _currentPlayerTransform;
    private CharacterController _currentPlayerCC;
    private HashSet<Collider> _overlappingChildColliders = new HashSet<Collider>();
    private bool _isTeleportProcessing;

    private void Awake()
    {
        SetupChildRelays();

        if (_portalMoveUI != null) _portalMoveUI.SetActive(false);

    }


    private void Update()
    {
        if (_isTeleportProcessing)
            return;

        if (_overlappingChildColliders.Count <= 0)
            return;

        if (Keyboard.current == null || !Keyboard.current.upArrowKey.wasPressedThisFrame)
            return;

        if (_currentPlayerTransform == null)
            return;

        if (destinationPoint == null)
        {
            return;
        }

        _isTeleportProcessing = true;

        if (_portalMoveUI != null)
        {
            StopCoroutine(nameof(CoPortalUISequence));
            StartCoroutine(CoPortalUISequence());
        }

        if (_currentPlayerCC != null)
            _currentPlayerCC.enabled = false;

        _currentPlayerTransform.position = destinationPoint.position;

        if (_currentPlayerCC != null)
            _currentPlayerCC.enabled = true;

        ApplyPortalTypeEffect();

        ClearPlayerState();

        StartCoroutine(CoReleaseTeleportProcess());
    }

    private IEnumerator CoPortalUISequence()
    {
        _portalMoveUI.SetActive(true);
        yield return new WaitForSeconds(_displayTime);
        _portalMoveUI.SetActive(false);
    }

    public void OnChildTriggerEnter(Collider childCollider, Collider other)
    {
        if (!other.CompareTag(targetTag))
            return;

        if (_isTeleportProcessing)
            return;

        if (_currentPlayerTransform == null)
        {
            _currentPlayerCC = other.GetComponent<CharacterController>();

            if (_currentPlayerCC == null)
                _currentPlayerCC = other.GetComponentInParent<CharacterController>();

            if (_currentPlayerCC != null)
                _currentPlayerTransform = _currentPlayerCC.transform;
            else
                _currentPlayerTransform = other.transform;
        }

        _overlappingChildColliders.Add(childCollider);
    }

    public void OnChildTriggerExit(Collider childCollider, Collider other)
    {
        if (!other.CompareTag(targetTag))
            return;

        if (_isTeleportProcessing)
            return;

        _overlappingChildColliders.Remove(childCollider);

        if (_overlappingChildColliders.Count > 0)
            return;

        ClearPlayerState();
    }

    private void ClearPlayerState()
    {
        _overlappingChildColliders.Clear();
        _currentPlayerTransform = null;
        _currentPlayerCC = null;
    }

    private IEnumerator CoReleaseTeleportProcess()
    {
        yield return null;
        _isTeleportProcessing = false;
    }

    private void ApplyPortalTypeEffect()
    {
        if (PlayerManager.Instance == null)
            return;

        switch (portalType)
        {
            case PortalType.NORMAL:
                break;

            case PortalType.TOFIELD:

                GameManager.Instance.EnterBattle(1);
                break;

            case PortalType.TOBASE:

                GameManager.Instance.OnStageClear();
                break;
        }
    }

    private void SetupChildRelays()
    {
        Transform root = triggerRoot == null ? transform : triggerRoot;
        Collider[] childColliders = root.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < childColliders.Length; i++)
        {
            Collider col = childColliders[i];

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
