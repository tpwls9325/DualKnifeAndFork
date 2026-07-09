using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "ChopStickDualAttack1", menuName = "Scriptable Objects/Attack Patterns/Chopstick/ChopStickDualAttack1")]
public class ChopStickDualAttack1 : ChopStickBossPattern
{
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private float _bulletSpeed = 10f;

    [SerializeField] private float _WindupTime = 1f;
    [SerializeField] private float _flipDuration = 0.3f; // 180도 도는 데 걸리는 시간
    [SerializeField] private Vector3 _bulletRotationOffset = Vector3.zero; // 인스펙터에서 조정


    [SerializeField][Range(0f, 1f)] private float _soundVolume = 1f;


    public override IEnumerator ExecutePattern(MonsterController unitA, MonsterController unitB, GameObject target, Transform[] waypoints = null)
    {
        if (_bulletPrefab == null || target == null) yield break;

        // 예고 라인 생성
        GameObject lineA = CreateAimLine(unitA.transform.position, target.transform.position - unitA.transform.position);
        GameObject lineB = CreateAimLine(unitB.transform.position, target.transform.position - unitB.transform.position);

        yield return new WaitForSeconds(_WindupTime);

        // 라인 제거 후 발사
        Destroy(lineA);
        Destroy(lineB);

        bool doneA = false, doneB = false;
        unitA.StartCoroutine(FlipAndFire(unitA, target, () => doneA = true));
        unitB.StartCoroutine(FlipAndFire(unitB, target, () => doneB = true));
        yield return new WaitUntil(() => doneA && doneB);
    }


    private IEnumerator FlipAndFire(MonsterController unit, GameObject target, System.Action onDone = null)
    {
        Rigidbody rb = unit.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        Quaternion startRot = unit.transform.rotation;
        Quaternion endRot = startRot * Quaternion.AngleAxis(180f, Vector3.right);

        float elapsed = 0f;
        while (elapsed < _flipDuration)
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / _flipDuration);
            if (rb != null)
                rb.MoveRotation(Quaternion.Slerp(startRot, endRot, t));
            yield return new WaitForFixedUpdate();
        }

        if (rb != null) rb.MoveRotation(endRot);

        FireBullet(unit, target); // 180도 다 돌고 나서 발사

        if (rb != null) rb.isKinematic = false;
        onDone?.Invoke();
    }


    private void FireBullet(MonsterController unit, GameObject target)
    {
        SoundManager.Instance.PlaySFX("Swing", _soundVolume);
        Vector3 spawnPos = unit.transform.position;
        Vector3 dir = (target.transform.position - unit.transform.position);
        dir.z = 0f;  // ← 추가
        dir = dir.normalized;
        Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(_bulletRotationOffset);

        GameObject bullet = Instantiate(_bulletPrefab, spawnPos, rot);
        bullet.GetComponent<ChopStickBullet>().Damage = unit.Data.AttackDamage;
        Rigidbody rb = bullet.GetComponent<Rigidbody>();
        if (rb != null)
            rb.linearVelocity = dir * _bulletSpeed;
    }

    private GameObject CreateAimLine(Vector3 start, Vector3 direction)
    {
        GameObject lineObj = new GameObject("AimLine");
        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.startWidth = 0.05f;
        lr.endWidth = 0.05f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = Color.red;
        lr.endColor = Color.red;
        lr.SetPosition(0, start);
        lr.SetPosition(1, start + direction * 10f); // 10f는 라인 길이
        return lineObj;
    }


}