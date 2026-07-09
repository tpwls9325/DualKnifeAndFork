using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KnifePlayer : PlayerBase
{
    //[Header("Attack Settings")]
    //[SerializeField] private float _attackRange = 2.0f;     // 공격 거리
    //[SerializeField] private float _attackRadius = 1.0f;    // 공격 반경
    //[SerializeField] private float _hitDuration = 0.4f;    // 기본공격판정 지속 시간
    //[SerializeField] private float _hitDownDuration = 0.2f;    // 하단공격판정 지속 시간
    //[SerializeField] private float _attackCooldown = 0.25f;                    // 공격 쿨타임

    //private float _comboResetTime = 0.5f;

    private WeaponStat Stat => _physicsData.knifeStat;
    private float _lastAttackTime;


    //[SerializeField] private GameObject _attack1KnifeVFX;
    //[SerializeField] private GameObject _attack2KnifeVFX;
    //[SerializeField] private GameObject _attack3KnifeVFX;


    private void Start()
    {
        InitStateMachine(_animator);
    }

    private void Update()
    {
        base.Update();
        //UpdateKnifeLine();
        //UpdateStateMachine();

        if (_currentComboStep > 0 && Time.time - _lastAttackTime > Stat.comboResetTime)
        {
            if (_currentState < PlayerState.ATTACK1 || _currentState > PlayerState.ATTACK3)
            {
                //Debug.Log("Combo Resetting...");
                ResetCombo();
            }
        }

        HandleAttack();

        HandleSkill();

    }

    private void HandleAttack()
    {
        //if (_currentState >= PlayerState.ATTACK1 && _currentState <= PlayerState.ATTACK3) return;
        if (!IsGrounded) return;

        if (AttackAction.triggered)
        {
            float timeSinceLastAttack = Time.time - _lastAttackTime;

            if (timeSinceLastAttack > Stat.attackCooldown)
            {
                if (MoveInput.y > 0.5f)
                {
                    _lastAttackTime = Time.time; // 마지막 공격 시간 갱신

                    ChangeInternalState(PlayerState.UP_ATTACK);
                    return;
                }

                if (_currentComboStep < 3)
                {
                    _currentComboStep++;
                    _lastAttackTime = Time.time; // 마지막 공격 시간 갱신

                    // 상태 전환 (공격 1, 2, 3)
                    ChangeInternalState((PlayerState)((int)PlayerState.ATTACK1 + _currentComboStep - 1));

                }
            }
        }
    }

    //private void Attack(int combo)
    //{
    //    //Debug.Log($"현재 공격 단계: {combo}");
    //    float damageMultiplier = 1f + (combo * 0.2f);   // 콤보 단계에 따른 데미지 증가
    //    _dashForce = 5f + (combo * 2f);                 // 콤보 단계에 따른 대시 속도 증가
    //    StartCoroutine(DetectionRoutine(damageMultiplier));
    //}

    private void ResetCombo()
    {
        //Debug.Log("콤보 시간 초과: 1단으로 초기화");
        _currentComboStep = 0;
        SetState(PlayerState.IDLE);
        _animator.ResetTrigger("Attack1");
    }

    //public IEnumerator DetectionRoutine(float damageMultiplier, 
    //    bool isMultHit = false, bool isDownAttack = false, bool isUpAttack = false, bool isSkill = false)
    //{
    //    float timer = 0f;
    //    // 한 번의 공격동안 맞은 적들을 저장(중복방지)
    //    HashSet<Collider> hitEnemies = new HashSet<Collider>();

    //    Vector3 attackDir;
    //    if (isDownAttack) attackDir = Vector3.down;
    //    else if (isUpAttack) attackDir = Vector3.up;
    //    else attackDir = new Vector3(_lastNonZeroDirection, 0, 0);

    //    bool hasGainedGauge = false;

    //    while (timer < Stat.hitDuration)
    //    {
    //        if (!gameObject.activeInHierarchy || !_characterController.enabled) yield break;

    //        timer += Time.deltaTime;

    //        if (isMultHit)
    //        {
    //            hitEnemies.Clear();
    //        }

    //        Vector3 spawnPos = transform.position;
    //        if (isDownAttack) spawnPos += Vector3.down * 1.8f;
    //        else if (isUpAttack) spawnPos += Vector3.up * 2.0f;
    //        else spawnPos += attackDir * (Stat.attackRange * 0.65f);

    //        Collider[] colliders = Physics.OverlapSphere(spawnPos, Stat.attackRadius, _enemyLayer);

    //        if (colliders.Length > 0 && !hasGainedGauge && _currentComboStep == 3)
    //        {
    //            PlayerManager.Instance._currentKnifeSkillGauge
    //                = Mathf.Min(PlayerManager.Instance._currentKnifeSkillGauge + KnifeGaugeGainAmount, MaxSkillGauge);
    //            hasGainedGauge = true; // 이번 공격에서는 더 이상 게이지 안 올라감
    //            //Debug.Log($"게이지 획득! 현재 게이지: {knifeCurrentSkillGauge}/{knifeMaxSkillGauge}");
    //        }

    //        foreach (var col in colliders)
    //        {
    //            if (!hitEnemies.Contains(col))
    //            {
    //                var monster = col.GetComponentInParent<MonsterController>();
    //                float finalDamage = PlayerManager.Instance.AttackDamage * damageMultiplier;
    //                hitEnemies.Add(col);
    //                if (monster != null)
    //                {
    //                    // 데미지를 입히는 시점에만 반동 로직 실행
    //                    monster.OnDamaged(transform.position, finalDamage, isSkill);
    //                    VFXAttackMonster(monster.transform.position);

    //                    // 하단 공격인 경우에만 위로 튕겨줌
    //                    if (isDownAttack)
    //                    {
    //                        ApplyPogoRebound();
    //                        yield break;
    //                    }
    //                }
    //            }
    //        }

    //        if (isMultHit)
    //        {
    //            yield return new WaitForSeconds(0.1f);
    //            timer += 0.1f;
    //        }
    //        else
    //        {
    //            yield return null;
    //        }
    //    }
    //}

    protected override WeaponStat GetWeaponStat() => Stat;

    public override void OnHitMonster(MonsterController monster, Collider col, float damageMultiplier, bool isDown, bool isUp, bool isSkill)
    {
        float finalDamage = PlayerManager.Instance.AttackDamage * damageMultiplier;
        bool hasGainedGauge = false;

        monster.OnDamaged(transform.position, finalDamage, isSkill);
        VFXAttackMonster(monster.transform.position);

        if (!hasGainedGauge && _currentComboStep == 3)
        {
            PlayerManager.Instance._currentKnifeSkillGauge =
                Mathf.Min(PlayerManager.Instance._currentKnifeSkillGauge + KnifeGaugeGainAmount, MaxSkillGauge);
            hasGainedGauge = true;
        }

        if (isDown) ApplyPogoRebound();
    }


    private void HandleSkill()
    {
        if (PlayerManager.Instance._currentKnifeSkillGauge >= MaxSkillGauge 
            && _skillAction.triggered)
        {
            PlayerManager.Instance._currentKnifeSkillGauge = 0; // 게이지 소모
            ChangeInternalState(PlayerState.SKILL_WHIRLWIND); // 스킬 상태로 전이
        }
    }

    // 애니메이션 이벤트에서 호출
    public override void ExecuteAttackVFX()
    {
        //// 입력 값 확인 (Y축 입력이 0.5보다 크면 상단 공격)
        //bool isUpAttack = MoveInput.y > 0.5f;
        //bool isDownAttack = !IsGrounded && MoveInput.y < -0.5f;

        // 애니메이션 이름으로 공격 방향 판별
        AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
        bool isUpAttack = stateInfo.IsName("AttackUp");
        bool isDownAttack = stateInfo.IsName("AttackDown");
        bool isAirAttack = stateInfo.IsName("AirAttack");

        if (isAirAttack) return;

        SpawnSlashEffect(isUpAttack, isDownAttack);

        if (isUpAttack)
        {
            //_animator.SetTrigger("AttackUp");

            StartCoroutine(DetectionRoutine(1.0f, false, false, true, false)); // isUpAttack = true 전달
        }
        else if (isDownAttack)
        {
            // 기존 하단 공격 로직
            StartCoroutine(DetectionRoutine(1.0f, false, true, false, false));
        }
        else
        {
            // 일반 정면 공격
            //AlignToTarget(Stat.attackRange);
            if (CurrentComboStep == 1) StartCoroutine(DetectionRoutine(1.0f));
            else if (CurrentComboStep == 2) StartCoroutine(DetectionRoutine(1.0f));
            else if (CurrentComboStep == 3)
            {
                if (PlayerManager.Instance.CurrentUpgradeType != WeaponType.DEFAULT)
                {
                    // 강화된 3단 공격
                    ExecuteUpgradeAttack();
                }
                else
                { 
                    StartCoroutine(DetectionRoutine(1.5f));
                }
            }
        }
    }

    protected void UpdateKnifeLine()
    {
        if (_rangeVisualizer == null) return;

        _rangeVisualizer.gameObject.SetActive(true);
        _rangeVisualizer.positionCount = 2;
        _rangeVisualizer.useWorldSpace = false;

        _rangeVisualizer.SetPosition(0, Vector3.zero);
        _rangeVisualizer.SetPosition(1, new Vector3(0, 0, Stat.attackRange));

        _rangeVisualizer.startColor = Color.cyan;
        _rangeVisualizer.endColor = new Color(0, 1, 1, 0); // 끝으로 갈수록 투명하게
    }

    public override void ExecuteUpgradeAttack()
    {
        // 1. 판정 범위 설정 (중식도 찍기 범위)
        Vector3 checkPos = transform.position + new Vector3(LastDirection * 2f, 0, 0);
        Vector3 halfExtents = new Vector3(2.5f, 2f, 2.0f); // 박스의 절반 크기

        // 2. 박스 범위 내의 적들을 검출
        Collider[] colliders = Physics.OverlapBox(checkPos, halfExtents, transform.rotation, _enemyLayer);

        foreach (var col in colliders)
        {
            // 3. 부모로부터 MonsterController 가져오기 (DetectionRoutine 방식과 동일)
            var monster = col.GetComponentInParent<MonsterController>();
            if (monster == null) continue;

            // 4. [핵심] PlayerBase의 OnHitMonster를 호출하여 데미지 및 효과 적용
            // damageMultiplier를 2.0f 정도로 높게 설정하여 강화 공격임을 명시
            OnHitMonster(monster, col, 2.0f, false, false, false);

            // 5. 나이프 강화 공격만의 특수 효과 (그로기/스턴 등) 적용
            // 몬스터 컨트롤러에 그로기 함수가 있다면 여기서 호출합니다.
            float finalDamage = PlayerManager.Instance.AttackDamage * 1.5f;
            monster.OnStunSkilled(col.transform.position, finalDamage);
            Debug.Log($"{monster.name}에게 강화 공격 및 그로기 적용");
        }
    }

    private void SpawnSlashEffect(bool isUpAttack, bool isDownAttack)
    {
        // 플레이어가 바라보는 방향에 맞춰 이펙트 생성 위치와 회전값 설정
        Vector3 vfxPos = transform.position + new Vector3(LastDirection * 1.5f, 0f, 0);
        Vector3 vfxPosUp = transform.position + new Vector3(0 , 1.5f, 0);
        Vector3 vfxPosDown = transform.position + new Vector3(0 , -1.5f, 0);
        Quaternion vfxRot = LastDirection == 1 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);

        GameObject spawnedVFX = null;

        if (isUpAttack || isDownAttack)
        {
            if (isUpAttack)
            {
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("KnifeUpAttack", vfxPosUp, vfxRot); // 풀에 등록된 상단 공격 이펙트 이름
            }
            else if (isDownAttack)
            {
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("KnifeDownAttack", vfxPosDown, vfxRot); // 풀에 등록된 하단 공격 이펙트 이름
            }
            return;
        }

        if (CurrentComboStep == 1)
        {
            spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("KnifeSlash1", vfxPos, vfxRot); // 풀에 등록된 1타 이펙트 이름
        }
        else if (CurrentComboStep == 2)
        {
            spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("KnifeSlash2", vfxPos, vfxRot); // 풀에 등록된 2타 이펙트 이름
        }
        else if (CurrentComboStep == 3)
        {
            // 3단 공격 이펙트 스폰
            if (PlayerManager.Instance.CurrentUpgradeType != WeaponType.DEFAULT)
            {
                vfxPos += new Vector3(LastDirection * 0.5f, 0, 0); // 강화된 3단 공격은 약간 더 앞으로
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("KnifeSlash3Upgrade", vfxPos, vfxRot);
            }
            else
            {
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("KnifeSlash3", vfxPos, vfxRot);
                if (spawnedVFX != null)
                {
                    ParticleSystem[] particles = spawnedVFX.GetComponentsInChildren<ParticleSystem>();
                    foreach (var ps in particles)
                    {
                        var main = ps.main;
                        main.startLifetime = 1.0f;
                    }
                }

            }
        }

        //if (spawnedVFX != null)
        //{
        //    spawnedVFX.transform.SetParent(transform);
        //}
    }

    public void ExecuteSkillWhirlwindVFX()
    {
        Vector3 vfxPos = transform.position + new Vector3(LastDirection * 2f, 0.5f, 0);
        Quaternion vfxRot = LastDirection == 1 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);

        GameObject spawnedVFX = null;
        spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("KnifeSkill", vfxPos, vfxRot);
        if (spawnedVFX != null)
        {
            ParticleSystem[] particles = spawnedVFX.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in particles)
            {
                var main = ps.main;
            }
        }
    }
}