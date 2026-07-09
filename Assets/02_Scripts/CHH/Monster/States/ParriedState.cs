// ParriedState.cs
using Unity.VectorGraphics;
using UnityEngine;

public class ParriedState : IMonsterState
{
    private bool _flag;
    private GameObject _parryingEffect;

    public void Enter(MonsterController controller)
    {
        _flag = false;
        controller.Data.AnimController.SetTrigger("Parried");
        _parryingEffect = EffectPoolManager.Instance != null
            ? EffectPoolManager.Instance.SpawnFromPool("MonsterParring",
                  controller.transform.position, Quaternion.identity)
            : null;

        if (_parryingEffect != null)
        {
            MeshRenderer mr = controller.GetComponentInChildren<MeshRenderer>();
            Vector3 spawnPos = mr != null ? mr.transform.position
                                          : controller.transform.position;

            _parryingEffect.transform.position = spawnPos;
            _parryingEffect.SetActive(true);

            ParticleSystem ps = _parryingEffect.GetComponent<ParticleSystem>();
            if (ps != null) ps.Play();
        }
        else
        {
            Debug.LogWarning("[ParriedState] 'MonsterParring' 이펙트를 풀에서 가져오지 못했습니다.");
        }

        // 2) 그로기 게이지 처리 — BOSS 한정으로 차감 + BOSS 한정으로 GROGGY 진입
        if (controller.Data.Type == MonsterType.BOSS || controller.Data.Type == MonsterType.ELITE)
        {
            controller.Data.GroggyGauge = Mathf.Max(0, controller.Data.GroggyGauge - 5);
        }
        else if (controller.Data.Type == MonsterType.NORMAL)
        {
            controller.Data.GroggyGauge = 0;
        }

        if (controller.Data.GroggyGauge <= 0)
        {
            controller.ChangeState(MonsterState.GROGGY);
            return;
        }

        _flag = true;
    }

    public void Update(MonsterController controller)
    {
        if (!_flag) return;

        _flag = false;    // ★ 다음 패링 사이클 위해 리셋
        controller.ChangeState(MonsterState.IDLE);
    }

    public void Exit(MonsterController controller)
    {
        // 인스턴스 재사용 시 다음 진입의 시작 상태를 깨끗이 비움
        _flag = false;
    }
}