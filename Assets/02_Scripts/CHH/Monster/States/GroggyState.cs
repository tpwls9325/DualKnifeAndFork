using System.Collections;
using UnityEngine;

public class GroggyState : IMonsterState
{
    private float _timer;
    private GameObject _groggyEffect;


    public void Enter(MonsterController controller)
    {
        _timer = 0f;
        if (controller.Data.GroggyEffectSpawnPoint != null)
        {
            _groggyEffect = EffectPoolManager.Instance.SpawnFromPool("MonsterGroggy", controller.Data.GroggyEffectSpawnPoint.position, Quaternion.identity);
        }
    }

    // GroggyState.cs
    public void Update(MonsterController controller)
    {
        // 이펙트 위치 동기화
        if (_groggyEffect != null && controller.Data.GroggyEffectSpawnPoint != null)
        {
            _groggyEffect.transform.position = controller.Data.GroggyEffectSpawnPoint.position;
        }

        _timer += Time.deltaTime;
        if (_timer >= controller.Data.GroggyTime)
        {
            controller.Combat.IsAttacking = false;
            controller.ChangeState(MonsterState.IDLE);
        }
    }

    public void Exit(MonsterController controller)
    {
        controller.Data.GroggyGauge = controller.Data.MaxGroggyGauge;
        _groggyEffect?.SetActive(false);

        MeshRenderer mr = controller.GetComponentInChildren<MeshRenderer>();
        if (mr != null)
        {
            mr.enabled = true;
        }
    }
}