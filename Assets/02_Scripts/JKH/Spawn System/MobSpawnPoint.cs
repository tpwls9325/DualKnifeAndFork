using System;
using System.Collections;
using UnityEngine;

public class MobSpawnPoint : MonoBehaviour
{

    [Header("냉장고 연출")]
    [SerializeField] private GameObject fridgeObject;

    [Header("냉장고 위쪽 문 피벗")]
    [SerializeField] private Transform fridgeTopDoor;

    [Header("냉장고 아래쪽 문 피벗")]
    [SerializeField] private Transform fridgeBottomDoor;

    [Header("냉장고 이동 시간")]
    [SerializeField] private float fridgeMoveDuration = 0.8f;

    [Header("냉장고 문 여닫기 시간")]
    [SerializeField] private float doorMoveDuration = 0.35f;

    [Header("위쪽 문 Y축 열림 각도")]
    [SerializeField] private float topDoorOpenAngleY = 90f;

    [Header("아래쪽 문 Y축 열림 각도")]
    [SerializeField] private float bottomDoorOpenAngleY = 90f;

    [Header("몬스터 스폰 후 문 닫기 전 대기")]
    [SerializeField] private float afterSpawnDelay = 0.2f;

    public Transform SpawnTransform => transform;

    private Vector3 _fridgeStartPosition;
    private Quaternion _fridgeStartRotation;

    private Quaternion _topDoorClosedRotation;
    private Quaternion _bottomDoorClosedRotation;

    private void Awake()
    {
        if (fridgeObject != null)
        {
            _fridgeStartPosition = fridgeObject.transform.position;
            _fridgeStartRotation = fridgeObject.transform.rotation;
            fridgeObject.SetActive(false);
        }

        if (fridgeTopDoor != null)
        {
            _topDoorClosedRotation = fridgeTopDoor.localRotation;
        }

        if (fridgeBottomDoor != null)
        {
            _bottomDoorClosedRotation = fridgeBottomDoor.localRotation;
        }
    }

    public IEnumerator CoSpawnMonsterWithFridge(SpawnableMonsterData monsterData, Action<GameObject> onSpawned)
    {
        if (monsterData == null || monsterData.monsterPrefab == null)
            yield break;

        if (fridgeObject == null)
        {

            GameObject directSpawned = MonsterPoolManager.Instance.Spawn(
                monsterData.monsterPrefab,
                SpawnTransform.position,
                SpawnTransform.rotation
            );

            onSpawned?.Invoke(directSpawned);
            yield break;
        }

        fridgeObject.SetActive(true);
        fridgeObject.transform.position = _fridgeStartPosition;
        fridgeObject.transform.rotation = _fridgeStartRotation;

        if (fridgeTopDoor != null)
            fridgeTopDoor.localRotation = _topDoorClosedRotation;

        if (fridgeBottomDoor != null)
            fridgeBottomDoor.localRotation = _bottomDoorClosedRotation;

        yield return StartCoroutine(CoMoveFridge(
            _fridgeStartPosition,
            SpawnTransform.position,
            fridgeMoveDuration,
            EaseOutQuad
        ));

        Quaternion topDoorOpenRotation = _topDoorClosedRotation * Quaternion.Euler(0f, topDoorOpenAngleY, 0f);
        Quaternion bottomDoorOpenRotation = _bottomDoorClosedRotation * Quaternion.Euler(0f, bottomDoorOpenAngleY, 0f);

        yield return StartCoroutine(CoRotateDoors(
            _topDoorClosedRotation,
            topDoorOpenRotation,
            _bottomDoorClosedRotation,
            bottomDoorOpenRotation,
            doorMoveDuration
        ));

        GameObject spawnedMonster = MonsterPoolManager.Instance.Spawn(
            monsterData.monsterPrefab,
            SpawnTransform.position,
            SpawnTransform.rotation
        );

        onSpawned?.Invoke(spawnedMonster);

        if (afterSpawnDelay > 0f)
            yield return new WaitForSeconds(afterSpawnDelay);

        yield return StartCoroutine(CoRotateDoors(
            topDoorOpenRotation,
            _topDoorClosedRotation,
            bottomDoorOpenRotation,
            _bottomDoorClosedRotation,
            doorMoveDuration
        ));

        yield return StartCoroutine(CoMoveFridge(
            SpawnTransform.position,
            _fridgeStartPosition,
            fridgeMoveDuration,
            EaseInQuad
        ));

        fridgeObject.SetActive(false);
    }

    private IEnumerator CoMoveFridge(Vector3 startPos, Vector3 endPos, float duration, Func<float, float> easingFunc)
    {
        if (fridgeObject == null)
            yield break;

        if (duration <= 0f)
        {
            fridgeObject.transform.position = endPos;
            yield break;
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / duration);
            float easedT = easingFunc(t);

            fridgeObject.transform.position = Vector3.Lerp(startPos, endPos, easedT);

            yield return null;
        }

        fridgeObject.transform.position = endPos;
    }

    private IEnumerator CoRotateDoors(
        Quaternion topStartRot,
        Quaternion topEndRot,
        Quaternion bottomStartRot,
        Quaternion bottomEndRot,
        float duration
    )
    {
        if (fridgeTopDoor == null && fridgeBottomDoor == null)
            yield break;

        if (duration <= 0f)
        {
            if (fridgeTopDoor != null)
                fridgeTopDoor.localRotation = topEndRot;

            if (fridgeBottomDoor != null)
                fridgeBottomDoor.localRotation = bottomEndRot;

            yield break;
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / duration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            if (fridgeTopDoor != null)
                fridgeTopDoor.localRotation = Quaternion.Lerp(topStartRot, topEndRot, easedT);

            if (fridgeBottomDoor != null)
                fridgeBottomDoor.localRotation = Quaternion.Lerp(bottomStartRot, bottomEndRot, easedT);

            yield return null;
        }

        if (fridgeTopDoor != null)
            fridgeTopDoor.localRotation = topEndRot;

        if (fridgeBottomDoor != null)
            fridgeBottomDoor.localRotation = bottomEndRot;
    }

    private float EaseOutQuad(float t)
    {
        return 1f - ((1f - t) * (1f - t));
    }

    private float EaseInQuad(float t)
    {
        return t * t;
    }
}
