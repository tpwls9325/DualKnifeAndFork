using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    private float _speed;
    private float _damageMultiplier;
    private float _lifeTime = 2.0f;
    private LayerMask _enemyLayer;
    private PlayerBase _owner;

    // 관통을 위해 이미 맞은 적을 저장 (중복 데미지 방지)
    private HashSet<Collider> _hitEnemies = new HashSet<Collider>();

    private void OnEnable()
    {
        _hitEnemies.Clear();
        CancelInvoke();
        Invoke(nameof(Disable), _lifeTime);
    }

    public void Setup(PlayerBase owner, Vector3 direction, float speed, float damageMult, LayerMask layer)
    {
        _owner = owner;
        _speed = speed;
        _damageMultiplier = damageMult;
        _enemyLayer = layer;

        // 투사체가 날아갈 방향 설정
        transform.right = direction;
    }

    private void Update()
    {
        transform.Translate(Vector3.right * _speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // 설정된 레이어와 충돌했는지 확인
        if (((1 << other.gameObject.layer) & _enemyLayer) != 0)
        {
            if (_hitEnemies.Contains(other)) return;

            var monster = other.GetComponentInParent<MonsterController>();
            if (monster != null)
            {
                _hitEnemies.Add(other);

                // [핵심] PlayerBase의 공통 피격 로직을 사용하여 데미지 전달
                // 3단 강화 공격 배율(damageMultiplier)을 적용
                _owner.OnHitMonster(monster, other, _damageMultiplier, false, false, false);

                // 관통형이므로 Destroy하지 않고 이펙트만 생성
                // EffectPoolManager.Instance.PlayHitEffect(transform.position);
            }
        }

        // 벽에 부딪히면 제거
        //Destroy(gameObject,5.0f);
        if (other.gameObject.layer == 3)
        {
            Disable();
        }
    }


    private void Disable()
    {
        gameObject.SetActive(false);
        
    }

}