// MonsterCombat.cs
using UnityEngine;
using System.Collections;
using TMPro;

public class MonsterCombat : MonoBehaviour
{
    private MonsterController _controller;
    private bool _isAttacking;
    private float _attackCooldownTimer;
    private bool _isPhase2 = false;
    private bool _phase2TriggeredOnce = false;


    public MonsterAttackStrategy CurrentAttack { get; private set; }
    public bool IsAttacking { get { return _isAttacking; } set { _isAttacking = value; } }
    public bool IsPhase2 { get { return _isPhase2; } }

    private void Start()
    {
        _controller = GetComponent<MonsterController>();
        // 첫 진입 시 즉시 공격 가능하도록
        _attackCooldownTimer = _controller.Data.AttackInterval;
    }

    public bool CanAttack()
    {
        return _attackCooldownTimer >= _controller.Data.AttackInterval && !IsAttacking;
    }

    public void ResetCooldown()
    {
        _attackCooldownTimer = 0f;
    }

    public void ResetController()
    {
        _controller = GetComponent<MonsterController>();
    }

    private void Update()
    {
        if (_controller == null || _controller.Data == null) return;
        if (IsAttacking) return;
        if (_attackCooldownTimer < _controller.Data.AttackInterval)
            _attackCooldownTimer += Time.deltaTime;
    }


    public void StopAttack()
    {
        IsAttacking = false;
        ResetCooldown();
    }

    public IEnumerator ExecuteAttack()
    {
        if (_controller == null || _controller.Targeting.Target == null)
        {
            ResetCooldown();
            yield break;
        }
            

        if (_controller.Data == null)
        {
            Debug.LogError("MonsterData가 할당되지 않았습니다.");
            ResetCooldown();
            yield break;
        }

        IsAttacking = true;


        // 페이즈2 진입 체크
        float hpRatio = _controller.Data.HP / _controller.Data.MaxHp;
        if (!_phase2TriggeredOnce && hpRatio <= _controller.Data.Phase2Threshold && _controller.Data.Phase2TransitionPattern != null)
        {
            _phase2TriggeredOnce = true;
            _isPhase2 = true;
            

            // 1회용 전환 패턴 실행
            CurrentAttack = _controller.Data.Phase2TransitionPattern;
            _controller.GetComponentInChildren<MonsterAnimationRelay>().SetCurrentAttackStrategy(CurrentAttack);
            yield return StartCoroutine(CurrentAttack.ExecuteAttack(
                _controller.gameObject, _controller.Targeting.Target));

            // 애니메이터 속도 올리기
            _controller.Data.AnimController.speed = _controller.Data.Phase2SpeedMultiplier;

            IsAttacking = false;
            ResetCooldown();
            yield break; // 이번 턴은 전환 패턴으로 끝
        }

        if (Random.value < _controller.Data.ParryingAttackChance)
        {
            if (_controller.Data.ParryableAttack != null && _controller.Data.ParryableAttack.Count > 0)
            {
                int attackIndex = Random.Range(0, _controller.Data.ParryableAttack.Count);
                CurrentAttack = _controller.Data.ParryableAttack[attackIndex];
                _controller.GetComponentInChildren<MonsterAnimationRelay>().SetCurrentAttackStrategy(CurrentAttack);
                yield return StartCoroutine(_controller.Data.ParryableAttack[attackIndex].ExecuteAttack(
                    _controller.gameObject, _controller.Targeting.Target));

            }
        }
        else
        {
            if (_controller.Data.NormalAttack != null && _controller.Data.NormalAttack.Count > 0)
            {
                int attackIndex = Random.Range(0, _controller.Data.NormalAttack.Count);
                CurrentAttack = _controller.Data.NormalAttack[attackIndex];
                _controller.GetComponentInChildren<MonsterAnimationRelay>().SetCurrentAttackStrategy(CurrentAttack);
                yield return StartCoroutine(_controller.Data.NormalAttack[attackIndex].ExecuteAttack(
                    _controller.gameObject, _controller.Targeting.Target));

            }
        }

        IsAttacking = false;
        ResetCooldown(); // 공격 끝난 시점부터 쿨타임 시작
    }

    public void ResetCombat()
    {
        IsAttacking = false;
        _attackCooldownTimer = 0f;
        _isPhase2 = false;
        _phase2TriggeredOnce = false;
        CurrentAttack = null;
    }
}