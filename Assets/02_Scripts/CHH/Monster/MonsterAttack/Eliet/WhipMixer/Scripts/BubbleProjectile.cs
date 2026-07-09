// BubbleProjectile.cs
using UnityEngine;

public class BubbleProjectile : MonoBehaviour
{
    [SerializeField] float _liveTime = 10f;
    [SerializeField] float _hitRadius = 0.5f; // 총알 반경
    [SerializeField] LayerMask _groundLayer;

    public float Damage { get; set; }

    private float _currentLiveTime = 0f;

    float _baseX;
    float _amplitude, _frequency, _riseSpeed, _duration;
    float _elapsed = 0f;

    public void Init(float amplitude, float frequency, float riseSpeed, float duration)
    {
        _baseX = transform.position.x;
        _amplitude = amplitude; _frequency = frequency;
        _riseSpeed = riseSpeed; _duration = duration;
    }

    void Update()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, _hitRadius);
        foreach (var hit in hits)
        {
            // 총알 자신은 제외
            if (hit.gameObject == gameObject) continue;

            HandleHit(hit);
        }

        _currentLiveTime += Time.deltaTime;

        if (_currentLiveTime >= _liveTime)
        {
            Destroy(gameObject);
        }

        _elapsed += Time.deltaTime;
        if (_elapsed >= _duration) { Destroy(gameObject); return; }

        float x = _baseX + Mathf.Sin(_elapsed * _frequency * Mathf.PI * 2f) * _amplitude;
        float y = transform.position.y + _riseSpeed * Time.deltaTime;
        transform.position = new Vector3(x, y, transform.position.z);


    }

    private void HandleHit(Collider hitCollider)
    {
        if (hitCollider.gameObject.layer == _groundLayer)
        {
            Destroy(gameObject);
        }
        PlayerBase pb = hitCollider.GetComponentInParent<PlayerBase>();
        if (pb != null)
        {
            // 플레이어에게 데미지 주는 로직 추가
            pb.OnDamaged(transform.position,Damage);
            Destroy(gameObject);
        }
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _hitRadius);
    }
}