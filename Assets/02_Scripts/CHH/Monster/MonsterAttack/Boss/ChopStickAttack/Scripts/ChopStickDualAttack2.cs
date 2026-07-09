using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ChopStickDualAttack2",
    menuName = "Scriptable Objects/Attack Patterns/Chopstick/ChopStickDualAttack2")]
public class ChopStickDualAttack2 : ChopStickBossPattern
{

    [SerializeField] private float _dashSpeed = 15f;
    [SerializeField] private float _telegraphDelay = 0.5f;

    [SerializeField] private Vector3 _rotationOffset = new Vector3(-20f, 0f, 0f); // 에셋 baked 오프셋 보정
    [SerializeField][Range(0f, 1f)] private float _soundVolume = 1f;

    private bool _effectFlag = false;


    public override IEnumerator ExecutePattern(
        MonsterController unitA, MonsterController unitB, GameObject target, Transform[] waypoints = null)
    {
        // ── 1. 이 패턴 자체를 릴레이에 등록 ──
        MonsterAnimationRelay relayA = unitA.GetComponentInChildren<MonsterAnimationRelay>();
        MonsterAnimationRelay relayB = unitB.GetComponentInChildren<MonsterAnimationRelay>();

        relayA?.SetCurrentAttackStrategy(this);
        relayB?.SetCurrentAttackStrategy(this);

        unitA.Combat.IsAttacking = true;
        unitB.Combat.IsAttacking = true;

        if (waypoints == null || waypoints.Length < 2)
        {
            Debug.LogWarning("[ChopStickDualAttack2] 웨이포인트가 부족합니다.");
            yield break;
        }

        Vector3[] positions = System.Array.ConvertAll(waypoints, w => w.position);

        int currentA = GetClosestIndex(unitA.transform.position, positions);
        int currentB = GetClosestIndex(unitB.transform.position, positions);

        var validPairs = new List<(int destA, int destB)>();
        for (int a = 0; a < positions.Length; a++)
        {
            if (a == currentA) continue;
            for (int b = 0; b < positions.Length; b++)
            {
                if (b == currentB) continue;
                if (a == b) continue;
                validPairs.Add((a, b));
            }
        }

        if (validPairs.Count == 0)
        {
            CleanUp(unitA, unitB, relayA, relayB);
            yield break;
        }

        var selected = validPairs[Random.Range(0, validPairs.Count)];
        Vector3 destA = positions[selected.destA];
        Vector3 destB = positions[selected.destB];

        GameObject lineA = CreateDirectionLine(unitA.transform.position, destA);
        GameObject lineB = CreateDirectionLine(unitB.transform.position, destB);

        yield return new WaitForSeconds(_telegraphDelay);

        Destroy(lineA);
        Destroy(lineB);

        // ── 4. 동시 돌진 ──
        bool doneA = false, doneB = false;
        SoundManager.Instance.PlaySFX("Rush", _soundVolume);
        unitA.StartCoroutine(DashTo(unitA, destA, () => doneA = true));
        unitB.StartCoroutine(DashTo(unitB, destB, () => doneB = true));

        yield return new WaitUntil(() => doneA && doneB);

        CleanUp(unitA, unitB, relayA, relayB);
    }


    private GameObject CreateDirectionLine(Vector3 start, Vector3 end)
    {
        GameObject lineObj = new GameObject("DashLine");
        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.startWidth = 0.05f;
        lr.endWidth = 0.05f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = Color.yellow;
        lr.endColor = Color.yellow;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        return lineObj;
    }

    private CapsuleCollider FindCapsuleColliderRecursive(GameObject obj)
    {
        CapsuleCollider col = obj.GetComponent<CapsuleCollider>();
        if (col != null)
            return col;

        foreach (Transform child in obj.transform)
        {
            col = FindCapsuleColliderRecursive(child.gameObject);
            if (col != null)
                return col;
        }

        return null;
    }

    private IEnumerator DashTo(MonsterController unit, Vector3 dest, System.Action onDone)
    {
        Rigidbody rb = unit.GetComponent<Rigidbody>();
        CapsuleCollider col = FindCapsuleColliderRecursive(unit.gameObject);
        Transform relayTransform = unit.GetComponentInChildren<MonsterAnimationRelay>()?.transform;
        Debug.Log($"{relayTransform.gameObject.name}" + $" | {unit.name} | Rigidbody: {rb != null} | Collider: {col != null}");

        unit.Movement.IsLocked = true;
        if (rb != null) rb.isKinematic = true;
        if (col != null) col.enabled = false;

        Vector3 dashDir = (dest - unit.transform.position).normalized;
        dashDir.z = 0f;

        // Animator 덮어쓰기 방지: LateUpdate 이후 매 프레임 회전 강제 적용
        Quaternion targetRot = Quaternion.LookRotation(dashDir) * Quaternion.Euler(_rotationOffset);

        // bool dashing = true; ← 이 줄 삭제
        unit.Movement.RotationOverrideTarget = relayTransform;
        unit.Movement.RotationOverrideValue = targetRot;


        while (Vector3.Distance(unit.transform.position, dest) > 0.05f)
        {
            Vector3 next = Vector3.MoveTowards(
                unit.transform.position, dest, _dashSpeed * Time.fixedDeltaTime);
            if (rb != null)
                rb.MovePosition(next);
            else
                unit.transform.position = next;

            yield return new WaitForFixedUpdate();
        }

        if (rb != null) rb.MovePosition(dest);
        yield return new WaitForFixedUpdate();

        if (rb != null) rb.isKinematic = false;
        if (col != null) col.enabled = true;
        unit.Movement.RotationOverrideTarget = null;
        unit.Movement.IsLocked = false;
        onDone?.Invoke();
    }



    private void CleanUp(MonsterController unitA, MonsterController unitB,
                         MonsterAnimationRelay relayA, MonsterAnimationRelay relayB)
    {
        unitA.Combat.IsAttacking = false;
        unitB.Combat.IsAttacking = false;
        relayA?.SetCurrentAttackStrategy(null);
        relayB?.SetCurrentAttackStrategy(null);
    }

    // ── 돌진 중 MeshCollider가 플레이어에 닿으면 호출됨 ──
    public override void OnPlayerTrigger(GameObject attacker, GameObject target)
    {
        Debug.Log($"[ChopStickDualAttack2] {attacker.name} hit {target.name}");
        PlayerBase pb = target.GetComponent<PlayerBase>();
        MonsterController controller = attacker.GetComponent<MonsterController>();

        if (pb == null || controller == null) return;

        pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage);
    }

    private int GetClosestIndex(Vector3 pos, Vector3[] positions)
    {
        int closest = 0;
        float minDist = float.MaxValue;
        for (int i = 0; i < positions.Length; i++)
        {
            float dist = Vector3.Distance(pos, positions[i]);
            if (dist < minDist)
            {
                minDist = dist;
                closest = i;
            }
        }
        return closest;
    }

}
