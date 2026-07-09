using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class OneWayPlatform : MonoBehaviour
{
    [Header("실제 발판 콜라이더들의 루트 오브젝트")]
    [SerializeField] private Transform colliderRoot;

    [Header("플랫폼 위 판정 여유값")]
    [SerializeField] private float standMargin = 0.01f;

    [Header("착지 감지 여유값")]
    [SerializeField] private float landingCatchMargin = 0.5f;

    [Header("착지 유지 여유값")]
    [SerializeField] private float groundedKeepMargin = 0.45f;

    [Header("상승/하강 판정 최소 이동값")]
    [SerializeField] private float verticalMoveThreshold = 0.001f;

    private Collider[] _platformColliders;

    private readonly Dictionary<Transform, ActorRuntimeData> _actorDataMap = new Dictionary<Transform, ActorRuntimeData>();
    private readonly List<ActorRuntimeData> _currentActors = new List<ActorRuntimeData>();

    private readonly List<Collider> _tempCollisionColliders = new List<Collider>();
    private readonly List<Collider> _tempBoundsColliders = new List<Collider>();
    private readonly List<Transform> _removeActorTargets = new List<Transform>();

    private int _fixedTick;

    private class ActorRuntimeData
    {
        public Transform rootTransform;

        public bool isMonster;

        public CharacterController characterController;
        public Rigidbody rigidbody;

        public Collider[] collisionColliders;

        public Collider[] boundsColliders;

        public readonly HashSet<Collider> groundedPlatforms = new HashSet<Collider>();

        public float prevBottomY;
        public bool hasPrevBottomY;

        public int lastSeenTick;
    }

    private void Start()
    {
        CachePlatformColliders();
    }

    private void FixedUpdate()
    {
        _fixedTick++;
        UpdatePlatformLogic();
    }

    private void OnDisable()
    {
        ResetAllIgnoredCollisions();
    }

    private void OnDestroy()
    {
        ResetAllIgnoredCollisions();
    }

    private void CachePlatformColliders()
    {
        if (colliderRoot == null)
        {
            _platformColliders = new Collider[0];
            return;
        }

        Collider[] foundColliders = colliderRoot.GetComponentsInChildren<Collider>(true);
        List<Collider> validColliders = new List<Collider>();

        for (int i = 0; i < foundColliders.Length; i++)
        {
            Collider col = foundColliders[i];

            if (!IsValidSceneCollider(col))
                continue;

            if (!col.enabled)
                continue;

            if (col.isTrigger)
                continue;

            validColliders.Add(col);
        }

        _platformColliders = validColliders.ToArray();

        if (_platformColliders.Length == 0)
        {
        }
    }

    private void UpdatePlatformLogic()
    {
        if (_platformColliders == null || _platformColliders.Length == 0)
            return;

        CollectCurrentActors();

        for (int i = 0; i < _currentActors.Count; i++)
        {
            ActorRuntimeData actor = _currentActors[i];

            if (actor == null)
                continue;

            UpdateActorPlatformCollision(actor);
        }

        CleanupUnusedActorData();
    }

    private void CollectCurrentActors()
    {
        _currentActors.Clear();

        HashSet<Transform> registeredRoots = new HashSet<Transform>();

        CollectPlayers(registeredRoots);
        CollectMonsters(registeredRoots);
    }

    private void CollectPlayers(HashSet<Transform> registeredRoots)
    {
        PlayerBase[] players = UnityEngine.Object.FindObjectsByType<PlayerBase>(FindObjectsSortMode.None);

        for (int i = 0; i < players.Length; i++)
        {
            PlayerBase player = players[i];

            if (player == null)
                continue;

            if (!player.gameObject.activeInHierarchy)
                continue;

            Transform root = player.transform;

            if (registeredRoots.Contains(root))
                continue;

            CharacterController characterController = player.Controller;
            Rigidbody rigidbody = player.GetComponent<Rigidbody>();

            AddActor(
                root,
                false,
                characterController,
                rigidbody,
                registeredRoots
            );
        }
    }

    private void CollectMonsters(HashSet<Transform> registeredRoots)
    {
        MonsterController[] monsters = UnityEngine.Object.FindObjectsByType<MonsterController>(FindObjectsSortMode.None);

        for (int i = 0; i < monsters.Length; i++)
        {
            MonsterController monster = monsters[i];

            if (monster == null)
                continue;

            if (!monster.gameObject.activeInHierarchy)
                continue;

            Transform root = monster.transform;

            if (registeredRoots.Contains(root))
                continue;

            Rigidbody rigidbody = monster.GetComponent<Rigidbody>();

            AddActor(
                root,
                true,
                null,
                rigidbody,
                registeredRoots
            );
        }
    }

    private void AddActor(
        Transform root,
        bool isMonster,
        CharacterController characterController,
        Rigidbody rigidbody,
        HashSet<Transform> registeredRoots
    )
    {
        if (root == null)
            return;

        Collider[] collisionColliders = GetCollisionColliders(root);
        Collider[] boundsColliders = GetBoundsColliders(root, isMonster);

        if ((boundsColliders == null || boundsColliders.Length == 0) && characterController == null)
            return;

        ActorRuntimeData actorData = GetOrCreateActorData(root);

        actorData.rootTransform = root;
        actorData.isMonster = isMonster;
        actorData.characterController = characterController;
        actorData.rigidbody = rigidbody;
        actorData.collisionColliders = collisionColliders;
        actorData.boundsColliders = boundsColliders;

        if (actorData.lastSeenTick != _fixedTick - 1)
        {
            actorData.hasPrevBottomY = false;
        }

        actorData.lastSeenTick = _fixedTick;

        _currentActors.Add(actorData);
        registeredRoots.Add(root);
    }

    private ActorRuntimeData GetOrCreateActorData(Transform root)
    {
        if (_actorDataMap.TryGetValue(root, out ActorRuntimeData actorData))
            return actorData;

        actorData = new ActorRuntimeData();
        actorData.rootTransform = root;
        _actorDataMap.Add(root, actorData);

        return actorData;
    }

    private Collider[] GetCollisionColliders(Transform root)
    {
        _tempCollisionColliders.Clear();

        if (root == null)
            return _tempCollisionColliders.ToArray();

        Collider[] foundColliders = root.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < foundColliders.Length; i++)
        {
            Collider col = foundColliders[i];

            if (!IsValidSceneCollider(col))
                continue;

            if (!col.enabled)
                continue;

            if (!col.gameObject.activeInHierarchy)
                continue;

            if (col.isTrigger)
                continue;

            _tempCollisionColliders.Add(col);
        }

        return _tempCollisionColliders.ToArray();
    }

    private Collider[] GetBoundsColliders(Transform root, bool isMonster)
    {
        _tempBoundsColliders.Clear();

        if (root == null)
            return _tempBoundsColliders.ToArray();

        Collider[] foundColliders = root.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < foundColliders.Length; i++)
        {
            Collider col = foundColliders[i];

            if (!IsValidSceneCollider(col))
                continue;

            if (!col.enabled)
                continue;

            if (!col.gameObject.activeInHierarchy)
                continue;

            if (!isMonster && col.isTrigger)
                continue;

            _tempBoundsColliders.Add(col);
        }

        return _tempBoundsColliders.ToArray();
    }

    private void UpdateActorPlatformCollision(ActorRuntimeData actor)
    {
        if (actor == null)
            return;

        if (!IsValidActorRoot(actor.rootTransform))
            return;

        if (!TryGetActorBounds(actor, out Bounds actorBounds))
            return;

        float actorBottomY = actorBounds.min.y;
        float verticalVelocity = GetActorVerticalVelocity(actor, actorBottomY);

        bool isMovingUp = verticalVelocity > verticalMoveThreshold;
        bool isMovingDownOrStill = verticalVelocity <= verticalMoveThreshold;

        for (int i = 0; i < _platformColliders.Length; i++)
        {
            Collider platformCollider = _platformColliders[i];

            if (!IsUsablePlatformCollider(platformCollider))
                continue;

            float platformTopY = platformCollider.bounds.max.y;

            bool shouldCollide = ShouldActorCollideWithPlatform(
                actor,
                platformCollider,
                actorBottomY,
                platformTopY,
                isMovingUp,
                isMovingDownOrStill
            );

            UpdateGroundedPlatformState(actor, platformCollider, shouldCollide);
            SetCollisionBetweenActorAndPlatform(actor, platformCollider, shouldCollide);
        }

        if (TryGetActorBounds(actor, out Bounds updatedBounds))
        {
            actor.prevBottomY = updatedBounds.min.y;
        }
        else
        {
            actor.prevBottomY = actorBottomY;
        }

        actor.hasPrevBottomY = true;
    }

    private bool TryGetActorBounds(ActorRuntimeData actor, out Bounds bounds)
    {
        bounds = new Bounds();

        if (actor == null)
            return false;

        if (actor.characterController != null &&
            actor.characterController.enabled &&
            actor.characterController.gameObject.activeInHierarchy)
        {
            bounds = actor.characterController.bounds;
            return true;
        }

        if (actor.boundsColliders == null || actor.boundsColliders.Length == 0)
            return false;

        bool hasBounds = false;

        for (int i = 0; i < actor.boundsColliders.Length; i++)
        {
            Collider col = actor.boundsColliders[i];

            if (!IsValidSceneCollider(col))
                continue;

            if (!col.enabled)
                continue;

            if (!col.gameObject.activeInHierarchy)
                continue;

            if (!hasBounds)
            {
                bounds = col.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(col.bounds);
            }
        }

        return hasBounds;
    }

    private float GetActorVerticalVelocity(ActorRuntimeData actor, float currentBottomY)
    {
        if (actor == null)
            return 0f;

        if (actor.characterController != null &&
            actor.characterController.enabled &&
            actor.characterController.gameObject.activeInHierarchy)
        {
            return actor.characterController.velocity.y;
        }

        if (actor.rigidbody != null && !actor.rigidbody.isKinematic)
        {
            return actor.rigidbody.linearVelocity.y;
        }

        if (actor.hasPrevBottomY)
        {
            return (currentBottomY - actor.prevBottomY) / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
        }

        return 0f;
    }

    private bool ShouldActorCollideWithPlatform(
        ActorRuntimeData actor,
        Collider platformCollider,
        float actorBottomY,
        float platformTopY,
        bool isMovingUp,
        bool isMovingDownOrStill
    )
    {
        if (actor == null)
            return false;

        if (platformCollider == null)
            return false;

        if (isMovingUp)
            return false;

        bool isAlreadyGroundedOnThisPlatform = actor.groundedPlatforms.Contains(platformCollider);

        if (isAlreadyGroundedOnThisPlatform)
        {
            bool stillCloseToPlatformTop = actorBottomY >= platformTopY - groundedKeepMargin;

            if (stillCloseToPlatformTop && isMovingDownOrStill)
            {
                return true;
            }

            return false;
        }

        bool bottomIsOnOrAboveTop = actorBottomY >= platformTopY - standMargin;

        bool wasAbovePlatform = actor.hasPrevBottomY &&
                                actor.prevBottomY >= platformTopY - standMargin;

        bool isFallingOntoPlatform = actor.hasPrevBottomY &&
                                     wasAbovePlatform &&
                                     actorBottomY >= platformTopY - landingCatchMargin;

        return isMovingDownOrStill && (bottomIsOnOrAboveTop || isFallingOntoPlatform);
    }

    private void UpdateGroundedPlatformState(
        ActorRuntimeData actor,
        Collider platformCollider,
        bool shouldCollide
    )
    {
        if (actor == null)
            return;

        if (platformCollider == null)
            return;

        if (shouldCollide)
        {
            actor.groundedPlatforms.Add(platformCollider);
        }
        else
        {
            actor.groundedPlatforms.Remove(platformCollider);
        }
    }

    private void SetCollisionBetweenActorAndPlatform(
        ActorRuntimeData actor,
        Collider platformCollider,
        bool shouldCollide
    )
    {
        if (actor == null)
            return;

        if (!IsValidSceneCollider(platformCollider))
            return;

        if (actor.collisionColliders == null || actor.collisionColliders.Length == 0)
            return;

        bool shouldIgnore = !shouldCollide;

        for (int i = 0; i < actor.collisionColliders.Length; i++)
        {
            Collider actorCollider = actor.collisionColliders[i];

            if (!IsValidSceneCollider(actorCollider))
                continue;

            if (!actorCollider.enabled)
                continue;

            if (!actorCollider.gameObject.activeInHierarchy)
                continue;

            if (actorCollider.isTrigger)
                continue;

            if (actorCollider == platformCollider)
                continue;

            Physics.IgnoreCollision(actorCollider, platformCollider, shouldIgnore);
        }
    }

    private bool IsUsablePlatformCollider(Collider platformCollider)
    {
        if (!IsValidSceneCollider(platformCollider))
            return false;

        if (!platformCollider.enabled)
            return false;

        if (!platformCollider.gameObject.activeInHierarchy)
            return false;

        if (platformCollider.isTrigger)
            return false;

        return true;
    }

    private void CleanupUnusedActorData()
    {
        _removeActorTargets.Clear();

        foreach (KeyValuePair<Transform, ActorRuntimeData> pair in _actorDataMap)
        {
            Transform actorRoot = pair.Key;
            ActorRuntimeData actor = pair.Value;

            if (actorRoot == null || actor == null)
            {
                _removeActorTargets.Add(actorRoot);
                continue;
            }

            if (!actorRoot.gameObject.activeInHierarchy)
            {
                ResetIgnoredCollisionsForActor(actor);
                _removeActorTargets.Add(actorRoot);
                continue;
            }

            if (actor.lastSeenTick < _fixedTick - 5)
            {
                ResetIgnoredCollisionsForActor(actor);
                _removeActorTargets.Add(actorRoot);
            }
        }

        for (int i = 0; i < _removeActorTargets.Count; i++)
        {
            Transform target = _removeActorTargets[i];

            if (target == null)
                continue;

            _actorDataMap.Remove(target);
        }
    }

    private void ResetIgnoredCollisionsForActor(ActorRuntimeData actor)
    {
        if (actor == null)
            return;

        actor.groundedPlatforms.Clear();

        if (actor.collisionColliders == null)
            return;

        if (_platformColliders == null)
            return;

        for (int i = 0; i < actor.collisionColliders.Length; i++)
        {
            Collider actorCollider = actor.collisionColliders[i];

            if (!IsValidSceneCollider(actorCollider))
                continue;

            for (int j = 0; j < _platformColliders.Length; j++)
            {
                Collider platformCollider = _platformColliders[j];

                if (!IsValidSceneCollider(platformCollider))
                    continue;

                Physics.IgnoreCollision(actorCollider, platformCollider, false);
            }
        }
    }

    private void ResetAllIgnoredCollisions()
    {
        if (_platformColliders == null)
            return;

        foreach (KeyValuePair<Transform, ActorRuntimeData> pair in _actorDataMap)
        {
            ActorRuntimeData actor = pair.Value;
            ResetIgnoredCollisionsForActor(actor);
        }
    }

    private bool IsValidActorRoot(Transform root)
    {
        if (root == null)
            return false;

        if (!root.gameObject.activeInHierarchy)
            return false;

        return true;
    }

    private bool IsValidSceneCollider(Collider collider)
    {
        if (collider == null)
            return false;

        if (collider.gameObject == null)
            return false;

        Scene scene = collider.gameObject.scene;

        if (!scene.IsValid())
            return false;

        if (!scene.isLoaded)
            return false;

        return true;
    }
}
