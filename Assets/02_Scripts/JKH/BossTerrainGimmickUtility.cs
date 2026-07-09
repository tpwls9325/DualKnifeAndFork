using System.Collections.Generic;
using UnityEngine;

public static class BossTerrainGimmickUtility
{
    public static int TriggerByHitbox(Collider hitboxCollider)
    {
        return TriggerByHitbox(hitboxCollider, null, ~0);
    }

    public static int TriggerByHitbox(Collider hitboxCollider, GameObject attacker)
    {
        return TriggerByHitbox(hitboxCollider, attacker, ~0);
    }

    public static int TriggerByHitbox(Collider hitboxCollider, GameObject attacker, LayerMask layerMask)
    {
        if (hitboxCollider == null)
            return 0;

        Collider[] overlappedColliders = GetOverlappedColliders(hitboxCollider, layerMask);

        return TriggerTargetsFromColliders(overlappedColliders, attacker);
    }

    public static int TriggerByCollider(Collider terrainCollider)
    {
        return TriggerByCollider(terrainCollider, null);
    }

    public static int TriggerByCollider(Collider terrainCollider, GameObject attacker)
    {
        if (terrainCollider == null)
            return 0;

        BossTerrainGimmickTarget target = terrainCollider.GetComponentInParent<BossTerrainGimmickTarget>();

        if (target == null)
            return 0;

        target.TriggerByBossAttack(attacker);
        return 1;
    }

    public static int ForceReturnAllBossTerrainGimmicks(float forceReturnDuration)
    {
        BossTerrainGimmickTarget[] targets =
            UnityEngine.Object.FindObjectsByType<BossTerrainGimmickTarget>(FindObjectsSortMode.None);

        if (targets == null || targets.Length == 0)
            return 0;

        int returnCount = 0;

        for (int i = 0; i < targets.Length; i++)
        {
            BossTerrainGimmickTarget target = targets[i];

            if (target == null)
                continue;

            if (!target.gameObject.activeInHierarchy)
                continue;

            target.ForceReturnToOriginal(forceReturnDuration);
            returnCount++;
        }

        return returnCount;
    }

    private static Collider[] GetOverlappedColliders(Collider hitboxCollider, LayerMask layerMask)
    {
        if (hitboxCollider is BoxCollider boxCollider)
        {
            return GetBoxOverlaps(boxCollider, layerMask);
        }

        if (hitboxCollider is SphereCollider sphereCollider)
        {
            return GetSphereOverlaps(sphereCollider, layerMask);
        }

        if (hitboxCollider is CapsuleCollider capsuleCollider)
        {
            return GetCapsuleOverlaps(capsuleCollider, layerMask);
        }

        Bounds bounds = hitboxCollider.bounds;

        return Physics.OverlapBox(
            bounds.center,
            bounds.extents,
            hitboxCollider.transform.rotation,
            layerMask,
            QueryTriggerInteraction.Collide
        );
    }

    private static Collider[] GetBoxOverlaps(BoxCollider boxCollider, LayerMask layerMask)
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
            layerMask,
            QueryTriggerInteraction.Collide
        );
    }

    private static Collider[] GetSphereOverlaps(SphereCollider sphereCollider, LayerMask layerMask)
    {
        Transform sphereTransform = sphereCollider.transform;

        Vector3 center = sphereTransform.TransformPoint(sphereCollider.center);
        float radius = sphereCollider.radius * GetMaxAbsScale(sphereTransform.lossyScale);

        return Physics.OverlapSphere(
            center,
            radius,
            layerMask,
            QueryTriggerInteraction.Collide
        );
    }

    private static Collider[] GetCapsuleOverlaps(CapsuleCollider capsuleCollider, LayerMask layerMask)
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
            layerMask,
            QueryTriggerInteraction.Collide
        );
    }

    private static int TriggerTargetsFromColliders(Collider[] colliders, GameObject attacker)
    {
        if (colliders == null || colliders.Length == 0)
            return 0;

        HashSet<BossTerrainGimmickTarget> triggeredTargets = new HashSet<BossTerrainGimmickTarget>();

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider currentCollider = colliders[i];

            if (currentCollider == null)
                continue;

            BossTerrainGimmickTarget target = currentCollider.GetComponentInParent<BossTerrainGimmickTarget>();

            if (target == null)
                continue;

            if (triggeredTargets.Contains(target))
                continue;

            target.TriggerByBossAttack(attacker);
            triggeredTargets.Add(target);
        }

        return triggeredTargets.Count;
    }

    private static Vector3 GetAbsVector3(Vector3 value)
    {
        return new Vector3(
            Mathf.Abs(value.x),
            Mathf.Abs(value.y),
            Mathf.Abs(value.z)
        );
    }

    private static float GetMaxAbsScale(Vector3 value)
    {
        value = GetAbsVector3(value);
        return Mathf.Max(value.x, value.y, value.z);
    }
}
