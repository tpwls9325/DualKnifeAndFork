using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LoopMovingTerrainBlock : MonoBehaviour, IChildTriggerReceiver
{
    [Header("이동 대상 루트 (비워두면 자기 자신)")]
    [SerializeField] private Transform movingRoot;

    [Header("목적지 좌표 오브젝트 목록")]
    [SerializeField] private List<Transform> moveDestinations = new List<Transform>();

    [SerializeField, HideInInspector] private Transform moveDestination;

    [Header("이동 속도")]
    [SerializeField] private float moveSpeed = 2f;

    [Header("가동 대기 시간")]
    [SerializeField] private float activationDelay = 0f;

    private const float ArriveDistance = 0.01f;

    [Header("탑승 감지 트리거 루트")]
    [SerializeField] private Transform passengerTriggerRoot;

    private Vector3 _originalLocalPosition;
    private bool _isOriginalPositionCaptured;
    private Coroutine _moveCoroutine;
    private Vector3 _lastMovingRootWorldPosition;

    private readonly Dictionary<Transform, PassengerRuntimeData> _passengers = new Dictionary<Transform, PassengerRuntimeData>();
    private readonly List<Transform> _removePassengerTargets = new List<Transform>();

    private readonly List<Collider> _passengerTriggerColliders = new List<Collider>();

    private class PassengerRuntimeData
    {
        public Transform rootTransform;
        public CharacterController characterController;
        public Rigidbody rigidbody;
        public int contactCount;
    }

    private void Awake()
    {
        MigrateLegacyDestinationIfNeeded();
        InitializeIfNeeded();
        SetupPassengerTriggerRelays();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        MigrateLegacyDestinationIfNeeded();

    }
#endif

    private void OnEnable()
    {
        MigrateLegacyDestinationIfNeeded();
        InitializeIfNeeded();
        ResetToOriginalPosition();
        UpdateLastMovingRootWorldPosition();

        RebuildPassengersInsidePassengerTriggers();

        StartMoveLoop();
    }

    private void OnDisable()
    {
        StopMoveLoop();
        _passengers.Clear();
    }

    public void OnChildTriggerEnter(Collider childCollider, Collider other)
    {
        PassengerRuntimeData passenger = GetPassengerFromCollider(other);

        if (passenger == null || passenger.rootTransform == null)
            return;

        if (_passengers.TryGetValue(passenger.rootTransform, out PassengerRuntimeData existingPassenger))
        {
            existingPassenger.contactCount++;
            return;
        }

        passenger.contactCount = 1;
        _passengers.Add(passenger.rootTransform, passenger);
    }

    public void OnChildTriggerExit(Collider childCollider, Collider other)
    {
        PassengerRuntimeData passenger = GetPassengerFromCollider(other);

        if (passenger == null || passenger.rootTransform == null)
            return;

        if (!_passengers.TryGetValue(passenger.rootTransform, out PassengerRuntimeData existingPassenger))
            return;

        existingPassenger.contactCount--;

        if (existingPassenger.contactCount <= 0)
            _passengers.Remove(passenger.rootTransform);
    }

    private void MigrateLegacyDestinationIfNeeded()
    {
        if (moveDestinations == null)
            moveDestinations = new List<Transform>();

        if (moveDestination == null)
            return;

        if (moveDestinations.Count > 0)
            return;

        moveDestinations.Add(moveDestination);
    }

    private void InitializeIfNeeded()
    {
        if (movingRoot == null)
            movingRoot = transform;

        if (_isOriginalPositionCaptured)
            return;

        if (movingRoot == null)
            return;

        _originalLocalPosition = movingRoot.localPosition;
        _isOriginalPositionCaptured = true;
    }

    private void StartMoveLoop()
    {
        if (_moveCoroutine != null)
            StopCoroutine(_moveCoroutine);

        if (movingRoot == null)
            return;

        if (!HasAnyValidDestination())
        {
            return;
        }

        _moveCoroutine = StartCoroutine(CoMoveLoop());
    }

    private void StopMoveLoop()
    {
        if (_moveCoroutine == null)
            return;

        StopCoroutine(_moveCoroutine);
        _moveCoroutine = null;
    }

    private IEnumerator CoMoveLoop()
    {
        float safeMoveSpeed = Mathf.Max(0.01f, moveSpeed);
        float safeArriveDistance = ArriveDistance;

        if (activationDelay > 0f)
        {
            yield return new WaitForSeconds(activationDelay);
            UpdateLastMovingRootWorldPosition();

            RebuildPassengersInsidePassengerTriggers();
        }

        while (true)
        {
            if (movingRoot == null)
                yield break;

            if (!HasAnyValidDestination())
                yield break;

            for (int i = 0; i < moveDestinations.Count; i++)
            {
                Transform destination = moveDestinations[i];

                if (destination == null)
                    continue;

                yield return StartCoroutine(CoMoveToDestination(destination, safeMoveSpeed, safeArriveDistance));
            }

            ResetToOriginalPosition();

            RebuildPassengersInsidePassengerTriggers();

            UpdateLastMovingRootWorldPosition();

            yield return null;
        }
    }

    private IEnumerator CoMoveToDestination(Transform destination, float safeMoveSpeed, float safeArriveDistance)
    {
        if (destination == null)
            yield break;

        while (true)
        {
            if (movingRoot == null || destination == null)
                yield break;

            Vector3 destinationLocalPosition = GetDestinationLocalPosition(destination);

            if (Vector3.Distance(movingRoot.localPosition, destinationLocalPosition) <= safeArriveDistance)
                break;

            movingRoot.localPosition = Vector3.MoveTowards(
                movingRoot.localPosition,
                destinationLocalPosition,
                safeMoveSpeed * Time.deltaTime
            );

            CarryPassengersByMovingRootDelta();

            yield return null;
        }

        if (movingRoot == null || destination == null)
            yield break;

        movingRoot.localPosition = GetDestinationLocalPosition(destination);
        CarryPassengersByMovingRootDelta();
    }

    private bool HasAnyValidDestination()
    {
        if (moveDestinations == null)
            return false;

        for (int i = 0; i < moveDestinations.Count; i++)
        {
            if (moveDestinations[i] != null)
                return true;
        }

        return false;
    }

    private Vector3 GetDestinationLocalPosition(Transform destination)
    {
        if (movingRoot == null || destination == null)
            return _originalLocalPosition;

        Transform parent = movingRoot.parent;

        if (parent == null)
            return destination.position;

        return parent.InverseTransformPoint(destination.position);
    }

    private void ResetToOriginalPosition()
    {
        if (movingRoot == null)
            return;

        if (!_isOriginalPositionCaptured)
            InitializeIfNeeded();

        movingRoot.localPosition = _originalLocalPosition;

        Physics.SyncTransforms();
    }

    private void UpdateLastMovingRootWorldPosition()
    {
        if (movingRoot == null)
            return;

        _lastMovingRootWorldPosition = movingRoot.position;
    }

    private void CarryPassengersByMovingRootDelta()
    {
        if (movingRoot == null)
            return;

        Vector3 currentWorldPosition = movingRoot.position;
        Vector3 worldDelta = currentWorldPosition - _lastMovingRootWorldPosition;
        _lastMovingRootWorldPosition = currentWorldPosition;

        if (worldDelta.sqrMagnitude <= 0.0000001f)
            return;

        RebuildPassengersInsidePassengerTriggers();

        MovePassengers(worldDelta);
    }

    private void MovePassengers(Vector3 worldDelta)
    {
        if (_passengers.Count == 0)
            return;

        _removePassengerTargets.Clear();

        foreach (KeyValuePair<Transform, PassengerRuntimeData> pair in _passengers)
        {
            PassengerRuntimeData passenger = pair.Value;

            if (!IsValidPassenger(passenger))
            {
                _removePassengerTargets.Add(pair.Key);
                continue;
            }

            MovePassenger(passenger, worldDelta);
        }

        for (int i = 0; i < _removePassengerTargets.Count; i++)
        {
            Transform target = _removePassengerTargets[i];

            if (target == null)
                continue;

            _passengers.Remove(target);
        }
    }

    private void MovePassenger(PassengerRuntimeData passenger, Vector3 worldDelta)
    {
        if (passenger == null || passenger.rootTransform == null)
            return;

        if (passenger.characterController != null &&
            passenger.characterController.enabled &&
            passenger.characterController.gameObject.activeInHierarchy)
        {
            passenger.characterController.Move(worldDelta);
            return;
        }

        if (passenger.rigidbody != null &&
            passenger.rigidbody.gameObject.activeInHierarchy)
        {
            Vector3 newPosition = passenger.rigidbody.position + worldDelta;
            passenger.rigidbody.position = newPosition;
            passenger.rootTransform.position = newPosition;
            Physics.SyncTransforms();
            return;
        }

        passenger.rootTransform.position += worldDelta;
        Physics.SyncTransforms();
    }

    private PassengerRuntimeData GetPassengerFromCollider(Collider other)
    {
        if (other == null)
            return null;

        if (movingRoot != null && other.transform.IsChildOf(movingRoot))
            return null;

        PlayerBase playerBase = other.GetComponent<PlayerBase>();
        if (playerBase == null)
            playerBase = other.GetComponentInParent<PlayerBase>();

        if (playerBase != null)
        {
            PassengerRuntimeData passenger = new PassengerRuntimeData();
            passenger.rootTransform = playerBase.transform;
            passenger.characterController = playerBase.Controller;

            if (passenger.characterController == null)
                passenger.characterController = playerBase.GetComponent<CharacterController>();

            if (passenger.characterController == null)
                passenger.characterController = other.GetComponentInParent<CharacterController>();

            passenger.rigidbody = playerBase.GetComponent<Rigidbody>();
            return passenger;
        }

        MonsterController monsterController = other.GetComponent<MonsterController>();
        if (monsterController == null)
            monsterController = other.GetComponentInParent<MonsterController>();

        if (monsterController != null)
        {
            Rigidbody monsterRigidbody = monsterController.GetComponent<Rigidbody>();

            if (monsterRigidbody != null && !monsterRigidbody.useGravity)
                return null;

            PassengerRuntimeData passenger = new PassengerRuntimeData();
            passenger.rootTransform = monsterController.transform;
            passenger.rigidbody = monsterRigidbody;
            return passenger;
        }

        return null;
    }

    private bool IsValidPassenger(PassengerRuntimeData passenger)
    {
        if (passenger == null)
            return false;

        if (passenger.rootTransform == null)
            return false;

        if (!passenger.rootTransform.gameObject.activeInHierarchy)
            return false;

        return true;
    }

    private void RebuildPassengersInsidePassengerTriggers()
    {
        _passengers.Clear();

        if (_passengerTriggerColliders.Count == 0)
            SetupPassengerTriggerRelays();

        for (int i = 0; i < _passengerTriggerColliders.Count; i++)
        {
            Collider triggerCollider = _passengerTriggerColliders[i];

            if (!IsUsablePassengerTriggerCollider(triggerCollider))
                continue;

            Collider[] overlappedColliders = GetOverlappedColliders(triggerCollider);

            for (int j = 0; j < overlappedColliders.Length; j++)
            {
                Collider other = overlappedColliders[j];

                if (other == null)
                    continue;

                if (other == triggerCollider)
                    continue;

                PassengerRuntimeData passenger = GetPassengerFromCollider(other);

                if (passenger == null || passenger.rootTransform == null)
                    continue;

                if (_passengers.TryGetValue(passenger.rootTransform, out PassengerRuntimeData existingPassenger))
                {
                    existingPassenger.contactCount++;
                    continue;
                }

                passenger.contactCount = 1;
                _passengers.Add(passenger.rootTransform, passenger);
            }
        }
    }

    private bool IsUsablePassengerTriggerCollider(Collider triggerCollider)
    {
        if (triggerCollider == null)
            return false;

        if (!triggerCollider.enabled)
            return false;

        if (!triggerCollider.gameObject.activeInHierarchy)
            return false;

        if (!triggerCollider.isTrigger)
            return false;

        return true;
    }

    private Collider[] GetOverlappedColliders(Collider sourceCollider)
    {
        if (sourceCollider == null)
            return new Collider[0];

        if (sourceCollider is BoxCollider boxCollider)
            return GetBoxOverlaps(boxCollider);

        if (sourceCollider is SphereCollider sphereCollider)
            return GetSphereOverlaps(sphereCollider);

        if (sourceCollider is CapsuleCollider capsuleCollider)
            return GetCapsuleOverlaps(capsuleCollider);

        Bounds bounds = sourceCollider.bounds;

        return Physics.OverlapBox(
            bounds.center,
            bounds.extents,
            sourceCollider.transform.rotation,
            ~0,
            QueryTriggerInteraction.Collide
        );
    }

    private Collider[] GetBoxOverlaps(BoxCollider boxCollider)
    {
        Transform boxTransform = boxCollider.transform;

        Vector3 center = boxTransform.TransformPoint(boxCollider.center);
        Vector3 halfExtents = Vector3.Scale(
            boxCollider.size * 0.5f,
            GetAbsVector3(boxTransform.lossyScale)
        );

        return Physics.OverlapBox(
            center,
            halfExtents,
            boxTransform.rotation,
            ~0,
            QueryTriggerInteraction.Collide
        );
    }

    private Collider[] GetSphereOverlaps(SphereCollider sphereCollider)
    {
        Transform sphereTransform = sphereCollider.transform;

        Vector3 center = sphereTransform.TransformPoint(sphereCollider.center);
        float radius = sphereCollider.radius * GetMaxAbsScale(sphereTransform.lossyScale);

        return Physics.OverlapSphere(
            center,
            radius,
            ~0,
            QueryTriggerInteraction.Collide
        );
    }

    private Collider[] GetCapsuleOverlaps(CapsuleCollider capsuleCollider)
    {
        Transform capsuleTransform = capsuleCollider.transform;

        Vector3 center = capsuleTransform.TransformPoint(capsuleCollider.center);
        Vector3 lossyScale = GetAbsVector3(capsuleTransform.lossyScale);

        float radiusScale;
        float heightScale;
        Vector3 axis;

        switch (capsuleCollider.direction)
        {
            case 0:
                axis = capsuleTransform.right;
                radiusScale = Mathf.Max(lossyScale.y, lossyScale.z);
                heightScale = lossyScale.x;
                break;

            case 1:
                axis = capsuleTransform.up;
                radiusScale = Mathf.Max(lossyScale.x, lossyScale.z);
                heightScale = lossyScale.y;
                break;

            default:
                axis = capsuleTransform.forward;
                radiusScale = Mathf.Max(lossyScale.x, lossyScale.y);
                heightScale = lossyScale.z;
                break;
        }

        float radius = capsuleCollider.radius * radiusScale;
        float height = Mathf.Max(capsuleCollider.height * heightScale, radius * 2f);
        float halfLineLength = Mathf.Max(0f, (height * 0.5f) - radius);

        Vector3 pointA = center + axis * halfLineLength;
        Vector3 pointB = center - axis * halfLineLength;

        return Physics.OverlapCapsule(
            pointA,
            pointB,
            radius,
            ~0,
            QueryTriggerInteraction.Collide
        );
    }

    private Vector3 GetAbsVector3(Vector3 value)
    {
        return new Vector3(
            Mathf.Abs(value.x),
            Mathf.Abs(value.y),
            Mathf.Abs(value.z)
        );
    }

    private float GetMaxAbsScale(Vector3 value)
    {
        value = GetAbsVector3(value);
        return Mathf.Max(value.x, value.y, value.z);
    }

    private void SetupPassengerTriggerRelays()
    {
        Transform root = passengerTriggerRoot != null ? passengerTriggerRoot : movingRoot;

        if (root == null)
            root = transform;

        Collider[] childColliders = root.GetComponentsInChildren<Collider>(true);

        _passengerTriggerColliders.Clear();

        for (int i = 0; i < childColliders.Length; i++)
        {
            Collider col = childColliders[i];

            if (col == null)
                continue;

            if (!col.isTrigger)
                continue;

            if (!_passengerTriggerColliders.Contains(col))
                _passengerTriggerColliders.Add(col);

            ChildTriggerRelay relay = col.GetComponent<ChildTriggerRelay>();

            if (relay == null)
                relay = col.gameObject.AddComponent<ChildTriggerRelay>();

            relay.Initialize(this);
        }
    }
}
