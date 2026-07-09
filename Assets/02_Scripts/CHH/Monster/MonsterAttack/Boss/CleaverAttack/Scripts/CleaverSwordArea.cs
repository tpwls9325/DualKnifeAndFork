
using UnityEngine;

public class CleaverSwordArea : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] float _liveTime = 1.5f;
    [SerializeField] float _hitRadius = 0.5f; // 총알 반경

    private Rigidbody _rb;
    private Vector3 _spawnPoint;
    private GameObject _parryingEffect;
    
    private bool _isReflected = false;
    private float _currentLiveTime = 0f;

    public float Damage { get; set; }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _spawnPoint = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 pos = transform.position;
        pos.y = _spawnPoint.y;  // 시작 Z값으로 고정
        transform.position = pos;
    }

    private void HandleHit(Collider hitCollider)
    {
        // 1. 플레이어 감지 (레이어 상관없이 컴포넌트로만 찾음)
        PlayerBase pb = hitCollider.GetComponentInParent<PlayerBase>();

        if (pb != null)
        {
            if (_isReflected) return; // 이미 반사된 총알이면 플레이어와 중복 처리 안 함

            if (pb.IsParryWindow)
            {
                pb.OnParrySuccess();

                _isReflected = true;
                if (gameObject.transform.rotation.y > 0)
                {
                    gameObject.transform.rotation = Quaternion.Euler(0, -90f, 90f);
                    // 오른쪽에서 왔으면 왼쪽으로 반사    
                }
                else
                {
                    gameObject.transform.rotation = Quaternion.Euler(0, 90f, 90f); // 왼쪽에서 왔으면 오른쪽으로 반사
                }
                    // 생성지점(몬스터 위치) 바라보기
                    _currentLiveTime = 0f; // 수명 타이머 초기화

                _rb.linearVelocity = Vector3.zero; // 기존에 날아가던 힘 삭제

                _parryingEffect = EffectPoolManager.Instance.SpawnFromPool("MonsterParrying", transform.position, Quaternion.identity);
                if (_parryingEffect != null)
                {
                    _parryingEffect.transform.position = transform.position;
                    _parryingEffect.SetActive(true);
                }

                // 생성지점(몬스터 위치)으로 다시 날아가는 벡터 계산
                Vector3 reflectDir = (_spawnPoint - transform.position).normalized;
                reflectDir.z = 0; // Z축 튀는 현상 방지

                _rb.AddForce(reflectDir * 15f, ForceMode.Impulse);
            }
            else
            {
                SoundManager.Instance.PlaySFX("MonsterAttack", 1f);
                pb.OnDamaged(transform.position, Damage);
                Destroy(gameObject); // 데미지를 입히면 파괴
            }
            return; // 찾았으니 아래 로직 무시
        }

        // 2. 몬스터 감지
        MonsterController mc = hitCollider.GetComponentInParent<MonsterController>();
        if (mc != null)
        {
            // 총알이 반사된 상태일 때만 몬스터를 공격함
            if (_isReflected)
            {

                mc.OnDamaged(transform.position, Damage);
                mc.OnParried(); // 몬스터가 패링 당하는 효과도 같이 호출
                Destroy(gameObject);
            }
        }
    }

    void Update()
    {
        // 물리 엔진에 의존하지 않고 매 프레임 주변을 스캔하여 확실하게 충돌 감지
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
    }
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _hitRadius);
    }
}
