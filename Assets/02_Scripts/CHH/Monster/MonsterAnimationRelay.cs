using UnityEngine;

public class MonsterAnimationRelay : MonoBehaviour, IChildTriggerReceiver
{
    private MonsterController _controller;
    private MonsterAttackStrategy _currentAttackStrategy;

    private void Start()
    {
        // 부모 오브젝트에서 MonsterController 참조
        _controller = GetComponentInParent<MonsterController>();
        
        // 모든 자식의 ChildTriggerRelay 초기화
        InitializeChildTriggerRelays();
    }

    private void InitializeChildTriggerRelays()
    {
        ChildTriggerRelay[] childRelays = GetComponentsInChildren<ChildTriggerRelay>();
        foreach (var relay in childRelays)
        {
            relay.Initialize(this);
        }
    }

    public void SetCurrentAttackStrategy(MonsterAttackStrategy strategy)
    {
        _currentAttackStrategy = strategy;
    }

    // 애니메이션 이벤트에서 호출
    public void OnAttackHit()
    {
        // ScriptableObject의 함수 호출
        _controller.Combat.CurrentAttack?.OnAttackHit(
            _controller.gameObject,
            _controller.Targeting.Target
        );
    }

    public void OnSoundTrigger()
    {
        _controller.Combat.CurrentAttack?.OnSoundTrigger(
            _controller.gameObject,
            _controller.Targeting.Target
        );
    }

    private void OnTriggerEnter(Collider other)
    { 
        HandleTriggerEnter(other);
    }

    // ChildTriggerRelay로부터 호출됨
    public void OnChildTriggerEnter(Collider childCollider, Collider other)
    {
        HandleTriggerEnter(other);
    }

    private void HandleTriggerEnter(Collider other)
    {
        if (_currentAttackStrategy != null && other.CompareTag("Player"))
        {
            _currentAttackStrategy.OnPlayerTrigger(_controller.gameObject, other.gameObject);
        }
    }

    public void OnChildTriggerExit(Collider childCollider, Collider other)
    {
        // 필요하면 여기에 Exit 로직 추가
    }
}