using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrapDamageZone : MonoBehaviour, IChildTriggerReceiver
{
    [Header("이동 목적지")]
    [SerializeField] private Transform destinationPoint;

    [Header("트리거 루트 (비워두면 자기 자신 기준)")]
    [SerializeField] private Transform triggerRoot;

    [Header("함정 대상 태그")]
    [SerializeField] private string playerTag = "Player";

    [Header("플레이어 함정 데미지")]
    [SerializeField] private float trapDamage = 10f;

    [Header("몬스터 즉사 데미지")]
    [SerializeField] private float monsterInstantKillDamage = 100000f;

    private readonly HashSet<Transform> _processedTargets = new HashSet<Transform>();

    private void Awake()
    {
        SetupChildRelays();
    }


    public void OnChildTriggerEnter(Collider childCollider, Collider other)
    {
        TrapTarget trapTarget = GetTrapTarget(other);

        if (trapTarget == null)
            return;

        if (_processedTargets.Contains(trapTarget.RootTransform))
            return;

        if (trapTarget.IsPlayer && destinationPoint == null)
        {
            return;
        }

        _processedTargets.Add(trapTarget.RootTransform);

        if (trapTarget.PlayerBase != null)
            trapTarget.PlayerBase.OnEnteredTrap();

        ApplyTrapEffect(trapTarget);

        if (trapTarget.PlayerBase != null)
            trapTarget.PlayerBase.OnExitTrap();

        StartCoroutine(CoResetTrapProcess(trapTarget.RootTransform));
    }

    public void OnChildTriggerExit(Collider childCollider, Collider other)
    {

    }

    private void ApplyTrapEffect(TrapTarget trapTarget)
    {
        if (trapTarget == null)
            return;

        if (trapTarget.IsMonster && trapTarget.MonsterController != null)
        {
            trapTarget.MonsterController.OnDamaged(
                trapTarget.RootTransform.position,
                monsterInstantKillDamage
            );

            return;
        }

        if (trapTarget.IsPlayer)
        {
            if (trapTarget.PlayerBase != null)
                trapTarget.PlayerBase.TakeDamage(trapDamage);

            TeleportPlayer(trapTarget);
        }
    }

    private void TeleportPlayer(TrapTarget trapTarget)
    {
        if (trapTarget == null)
            return;

        if (destinationPoint == null)
            return;

        if (trapTarget.CharacterController != null)
            trapTarget.CharacterController.enabled = false;

        trapTarget.RootTransform.position = destinationPoint.position;

        if (trapTarget.CharacterController != null)
            trapTarget.CharacterController.enabled = true;

        Physics.SyncTransforms();
    }

    private IEnumerator CoResetTrapProcess(Transform targetRoot)
    {
        yield return null;

        if (targetRoot != null)
            _processedTargets.Remove(targetRoot);
    }

    private class TrapTarget
    {
        public bool IsPlayer;
        public bool IsMonster;

        public Transform RootTransform;
        public PlayerBase PlayerBase;
        public MonsterController MonsterController;
        public CharacterController CharacterController;
    }

    private TrapTarget GetTrapTarget(Collider other)
    {
        if (other == null)
            return null;

        PlayerBase playerBase = other.GetComponent<PlayerBase>();
        if (playerBase == null)
            playerBase = other.GetComponentInParent<PlayerBase>();

        if (playerBase != null)
        {
            TrapTarget playerTarget = new TrapTarget();
            playerTarget.IsPlayer = true;
            playerTarget.RootTransform = playerBase.transform;
            playerTarget.PlayerBase = playerBase;
            playerTarget.CharacterController = playerBase.GetComponent<CharacterController>();

            if (playerTarget.CharacterController == null)
                playerTarget.CharacterController = other.GetComponentInParent<CharacterController>();

            return playerTarget;
        }

        MonsterController monsterController = other.GetComponent<MonsterController>();
        if (monsterController == null)
            monsterController = other.GetComponentInParent<MonsterController>();

        if (monsterController != null)
        {

            if (IsBossMonster(monsterController))
                return null;

            TrapTarget monsterTarget = new TrapTarget();
            monsterTarget.IsMonster = true;
            monsterTarget.RootTransform = monsterController.transform;
            monsterTarget.MonsterController = monsterController;

            return monsterTarget;
        }

        if (HasTagInParents(other.transform, playerTag))
        {
            CharacterController cc = other.GetComponent<CharacterController>();
            if (cc == null)
                cc = other.GetComponentInParent<CharacterController>();

            Transform rootTransform = cc != null ? cc.transform : GetTaggedParent(other.transform, playerTag);

            if (rootTransform == null)
                rootTransform = other.transform;

            TrapTarget tagPlayerTarget = new TrapTarget();
            tagPlayerTarget.IsPlayer = true;
            tagPlayerTarget.RootTransform = rootTransform;
            tagPlayerTarget.CharacterController = cc;

            return tagPlayerTarget;
        }

        return null;
    }

    private bool IsBossMonster(MonsterController monsterController)
    {
        if (monsterController == null)
            return false;

        if (monsterController.Data == null)
            return false;

        return monsterController.Data.Type == MonsterType.BOSS;
    }

    private bool HasTagInParents(Transform target, string tagName)
    {
        if (target == null)
            return false;

        if (string.IsNullOrEmpty(tagName))
            return false;

        Transform current = target;

        while (current != null)
        {
            if (current.CompareTag(tagName))
                return true;

            current = current.parent;
        }

        return false;
    }

    private Transform GetTaggedParent(Transform target, string tagName)
    {
        if (target == null)
            return null;

        if (string.IsNullOrEmpty(tagName))
            return null;

        Transform current = target;

        while (current != null)
        {
            if (current.CompareTag(tagName))
                return current;

            current = current.parent;
        }

        return null;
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
