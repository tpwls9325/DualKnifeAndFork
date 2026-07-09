using MaykerStudio.Demo;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ForkPlayer : PlayerBase
{
    //[Header("Attack Settings")]
    //[SerializeField] private float _attackRange = 5f;     // 공격 거리
    //[SerializeField] private float _attackRadius = 1f;    // 공격 반경
    //[SerializeField] private float _hitDuration = 0.4f;    // 판정 지속 시간
    //[SerializeField] private float _attackCooldown = 0.25f;  // 공격 쿨타임

    //[SerializeField] private GameObject _attack1ForkVFX;
    //[SerializeField] private GameObject _attack2ForkVFX;
    //[SerializeField] private GameObject _attack3ForkVFX;

    private WeaponStat Stat => _physicsData.forkStat;

    //[Header("Spacing Penalty")]
    //[SerializeField] private float _minSweetSpotDistance = 4.0f; // 스윗스팟 최소 거리
    //[SerializeField] private float _penaltyDamageMultiplier = 0.1f; // 근거리 데미지 10프로 패널티
    //[SerializeField] private float _pushBackForce = 5f; // 밀치는 힘

    private float _lastAttackTime;
    [SerializeField] private GameObject _chopstickPrefab; // 젓가락 투사체
    [SerializeField] private Transform _firePoint;

    private void Start()
    {
        InitStateMachine(_animator);
    }

    private void Update()
    {
        base.Update();
        //UpdateForkLine();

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
    //    float rangeMult = (combo == 3) ? 1.5f : 1f; // 3단 공격은 범위 증가
    //    float damageMult = 1f + (combo * 0.3f);

    //    StartCoroutine(DetectionRoutine(damageMult, rangeMult));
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

    //        float checkRadius = (isDownAttack || isUpAttack) ? Stat.attackRadius : (Stat.attackRange * 0.75f);
    //        Collider[] colliders = Physics.OverlapSphere(spawnPos, checkRadius, _enemyLayer);


    //        foreach (var col in colliders)
    //        {
    //            if (!hitEnemies.Contains(col))
    //            {
    //                hitEnemies.Add(col);
    //                var monster = col.GetComponentInParent<MonsterController>();
    //                if (monster == null) continue;

    //                if (isDownAttack || isUpAttack)
    //                {
    //                    // --- 하단,상단 공격: 나이프와 동일하게 거리 패널티 없이 고정 데미지
    //                    float finalDamage = PlayerManager.Instance.AttackDamage * damageMultiplier;
    //                    monster.OnDamaged(transform.position, finalDamage);
    //                    VFXAttackMonster(monster.transform.position);

    //                    if (isDownAttack)
    //                    {
    //                        // 하단공격 반동
    //                        ApplyPogoRebound();
    //                        yield break;
    //                    }
    //                    else
    //                    {
    //                        yield break;
    //                    }
    //                }
    //                else
    //                {
    //                    // --- 정면 공격: 기존의 포크 거리 패널티/보너스 로직 유지
    //                    float distance = Vector3.Distance(transform.position, col.transform.position);

    //                    if (isSkill)
    //                    {
    //                        float finalDamage = (PlayerManager.Instance.AttackDamage) * damageMultiplier;
    //                        monster.OnDamaged(transform.position, finalDamage, true);
    //                        VFXAttackMonster(monster.transform.position);

    //                    }
    //                    else
    //                    {
    //                        if (distance < Stat.minSweetSpotDistance)
    //                        {
    //                            float finalDamage = PlayerManager.Instance.AttackDamage * Stat.penaltyMultiplier;
    //                            monster.OnDamaged(transform.position, finalDamage);
    //                        }
    //                        else
    //                        {
    //                            float finalDamage = (PlayerManager.Instance.AttackDamage) * damageMultiplier;
    //                            monster.OnDamaged(transform.position, finalDamage);
    //                            VFXAttackMonster(monster.transform.position);

    //                            if (!hasGainedGauge && _currentComboStep == 3 && !isMultHit)
    //                            {
    //                                PlayerManager.Instance._currentForkSkillGauge =
    //                                    Mathf.Min(PlayerManager.Instance._currentForkSkillGauge + ForkGaugeGainAmount, MaxSkillGauge);
    //                                hasGainedGauge = true;
    //                            }
    //                        }
    //                    }
    //                }
    //            }
    //        }
    //        if (isMultHit) { yield return new WaitForSeconds(0.1f); timer += 0.1f; }
    //        else yield return null;
    //    }
    //}

    protected override WeaponStat GetWeaponStat() => Stat;

    public override void OnHitMonster(MonsterController monster, Collider col, float damageMultiplier, bool isDown, bool isUp, bool isSkill)
    {
        Vector3 playerPos = transform.position;
        Vector3 monsterPos = col.transform.position;
        playerPos.y = 0;
        monsterPos.y = 0;

        float distance = Vector3.Distance(playerPos,monsterPos);
        float finalDamage;
        bool hasGainedGauge = false;

        // 상/하단 공격이나 스킬은 거리 패널티 무시
        if (isDown || isUp || isSkill)
        {
            finalDamage = PlayerManager.Instance.AttackDamage * damageMultiplier;
            monster.OnDamaged(transform.position, finalDamage, isSkill);
            VFXAttackMonster(monster.transform.position);
            if (isDown) ApplyPogoRebound();
        }
        else // 정면 평타만 거리 체크
        {
            if (distance < Stat.minSweetSpotDistance)
            {
                finalDamage = PlayerManager.Instance.AttackDamage * Stat.penaltyMultiplier;
                monster.OnDamaged(transform.position, finalDamage);
            }
            else
            {
                finalDamage = PlayerManager.Instance.AttackDamage * damageMultiplier;
                monster.OnDamaged(transform.position, finalDamage);
                VFXAttackMonster(monster.transform.position);

                if (!hasGainedGauge && _currentComboStep == 3)
                {
                    PlayerManager.Instance._currentForkSkillGauge =
                        Mathf.Min(PlayerManager.Instance._currentForkSkillGauge + ForkGaugeGainAmount, MaxSkillGauge);
                    hasGainedGauge = true;
                }
            }
        }
    }


    private void HandleSkill()
    {
        if (PlayerManager.Instance._currentForkSkillGauge >= MaxSkillGauge && _skillAction.triggered)
        {
            PlayerManager.Instance._currentForkSkillGauge = 0;
            ChangeInternalState(PlayerState.SKILL_SPINTHRUST);
        }
    }

    public override void ExecuteAttackVFX()
    {
        //// 입력 값 확인 (Y축 입력이 0.5보다 크면 상단 공격)
        //bool isUpAttack = MoveInput.y > 0.5f;
        //bool isDownAttack = !IsGrounded && MoveInput.y < -0.5f;

        AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
        bool isUpAttack = stateInfo.IsName("AttackUp");
        bool isDownAttack = stateInfo.IsName("AttackDown");
        bool isAirAttack = stateInfo.IsName("AirAttack");

        if (isAirAttack) return;

        SpawnForkEffect(isUpAttack, isDownAttack);

        if (isUpAttack)
        {
            StartCoroutine(DetectionRoutine(1.0f, false, false, true)); // isUpAttack = true 전달
        }
        else if (isDownAttack)
        {
            // 기존 하단 공격 로직
            StartCoroutine(DetectionRoutine(1.0f, false, true, false));
        }
        else
        {
            // 일반 정면 공격
            //AlignToTarget(Stat.attackRange);
            if (CurrentComboStep == 1) StartCoroutine(DetectionRoutine(1.0f));
            else if (CurrentComboStep == 2) StartCoroutine(DetectionRoutine(1.0f));
            else if (CurrentComboStep == 3)
            {
                if (PlayerManager.Instance.CurrentUpgradeType == WeaponType.CHOPSTICK)
                {
                    // 강화된 3단 공격
                    ExecuteUpgradeAttack();

                }
                else
                    StartCoroutine(DetectionRoutine(1.5f));

            }
        }
    }

    protected void UpdateForkLine()
    {
        if (_rangeVisualizer == null) return;
        _rangeVisualizer.gameObject.SetActive(true);
        _rangeVisualizer.positionCount = 3;

        // Gradient를 사용하여 구간별 색상 지정 가능
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] {
            new GradientColorKey(Color.red, 0.0f),                          // 시작점(패널티)
            new GradientColorKey(Color.red, Stat.minSweetSpotDistance / Stat.attackRange), // 패널티 끝
            new GradientColorKey(Color.yellow, 1.0f)                        // 최대 사거리
            },
            new GradientAlphaKey[] {
            new GradientAlphaKey(0.8f, 0.0f),
            new GradientAlphaKey(0.2f, 1.0f)
            }
        );
        _rangeVisualizer.colorGradient = gradient;

        // 점 위치 설정
        _rangeVisualizer.SetPosition(0, Vector3.zero); // 시작점
        _rangeVisualizer.SetPosition(1, new Vector3(0, 0, Stat.minSweetSpotDistance)); // 패널티 경계
        _rangeVisualizer.SetPosition(2, new Vector3(0, 0, Stat.attackRange)); // 최대 사거리
    }

    public override void ExecuteUpgradeAttack()
    {
        GameObject go = EffectPoolManager.Instance.SpawnFromPool("ForkUpgradeAttack", _firePoint.position, Quaternion.identity);
        if (go != null)
        {
            Projectile projectile = go.GetComponentInChildren<Projectile>();
            if (projectile != null)
            {
                // 2. 투사체 설정 (발사 방향, 속도, 데미지 배율 전달)
                // 정면 방향으로 20의 속도, 1.5배의 데미지 배율 설정
                projectile.Setup(this, new Vector3(LastDirection, 0, 0), 20f, 1.5f, _enemyLayer);
            }
        }

        // 3. (선택사항) 발사 시 근접한 적도 같이 때리고 싶다면 기존 루틴 호출
        StartCoroutine(DetectionRoutine(1.0f));    
    }


    private void SpawnForkEffect(bool isUpAttack, bool isDownAttack)
    {
        Vector3 vfxPos = transform.position + new Vector3(LastDirection * 3.0f, 0.0f, 0);
        Vector3 vfxPosUp = transform.position + new Vector3(0, 1.5f, 0);
        Vector3 vfxPosDown = transform.position + new Vector3(0, -1.5f, 0);

        GameObject spawnedVFX = null;

        if (isUpAttack || isDownAttack)
        {
            if (isUpAttack)
            {
                Quaternion vfxRot = LastDirection == 1 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("ForkAttack2", vfxPosUp, vfxRot); // 풀에 등록된 상단 공격 이펙트 이름
                spawnedVFX.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
            }
            else if (isDownAttack)
            {
                Quaternion vfxRot = LastDirection == 1 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("ForkAttackDown", vfxPosDown, vfxRot); // 풀에 등록된 하단 공격 이펙트 이름
            }
            return;
        }

        // 1. 1번과 3번의 스폰 방식을 분리합니다.
        if (CurrentComboStep == 1)
        {
            // 1번은 기존대로 정면 스폰 후 내부 Z축 제어
            spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("ForkAttack1", vfxPos, Quaternion.identity);

            if (spawnedVFX != null)
            {
                foreach (var ps in spawnedVFX.GetComponentsInChildren<ParticleSystem>())
                {
                    var main = ps.main;
                    float baseRotationZ = 90f;
                    main.startRotationZ = Mathf.Deg2Rad * (LastDirection == -1 ? (baseRotationZ + 180f) : baseRotationZ);
                }
            }
        }
        else if (CurrentComboStep == 2)
        {
            vfxPos = transform.position + new Vector3(LastDirection * 1.5f, 0.0f, 0);
            Quaternion vfxRot = LastDirection == 1 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
            spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("ForkAttack2", vfxPos, vfxRot);
            spawnedVFX.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f); 
        }
        else if (CurrentComboStep == 3)
        {
            if (PlayerManager.Instance.CurrentUpgradeType == WeaponType.CHOPSTICK)
            {
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("ForkAttack1", vfxPos, Quaternion.identity);
                if (spawnedVFX != null)
                {
                    foreach (var ps in spawnedVFX.GetComponentsInChildren<ParticleSystem>())
                    {
                        var main = ps.main;
                        float baseRotationZ = 90f;
                        main.startRotationZ = Mathf.Deg2Rad * (LastDirection == -1 ? (baseRotationZ + 180f) : baseRotationZ);
                    }
                }
            }
            else
            {
                spawnedVFX = EffectPoolManager.Instance.SpawnFromPool("ForkAttack3", vfxPos, Quaternion.identity);
                if (spawnedVFX != null)
                {
                    foreach (var ps in spawnedVFX.GetComponentsInChildren<ParticleSystem>())
                    {
                        var main = ps.main;
                        float baseRotationZ = 135f;
                        main.startRotationZ = Mathf.Deg2Rad * (LastDirection == -1 ? (baseRotationZ + 90f) : baseRotationZ);
                    }
                }
            }

        }

        //if (spawnedVFX != null)
        //{
        //    spawnedVFX.transform.SetParent(transform);
        //}

    }

    public void ExecuteSkillSpinThrustVFX()
    {
        Vector3 vfxPos = transform.position + new Vector3(LastDirection * 3.0f, 0.0f, 0);
        Quaternion vfxRot = LastDirection == 1 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        GameObject spawnedVFX_1 = EffectPoolManager.Instance.SpawnFromPool("ForkSkillThrust", vfxPos, vfxRot);
        spawnedVFX_1.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f); 
        if (spawnedVFX_1 != null)
        {
            foreach (var ps in spawnedVFX_1.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                float baseRotationZ = 90f;
                main.startRotationZ = Mathf.Deg2Rad * (LastDirection == -1 ? (baseRotationZ + 180f) : baseRotationZ);
            }
        }
        GameObject spawnedVFX_2 = EffectPoolManager.Instance.SpawnFromPool("ForkSkillSpin", vfxPos, vfxRot);
    }

}
