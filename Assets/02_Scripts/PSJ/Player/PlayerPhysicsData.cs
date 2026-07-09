using UnityEngine;

[System.Serializable]
public struct WeaponStat
{
    public float attackRange;       // 공격 거리
    public float attackRadius;       // 공격 반경
    public float hitDuration;       // 판정 지속시간
    public float attackCooldown;    // 공격 쿨타임
    public float comboResetTime;

    [Header("Special (Fork Only)")]
    public float minSweetSpotDistance;  // 포크 전용 패널티 거리
    public float penaltyMultiplier;      // 포크 전용 데미지 배율
}

[CreateAssetMenu(fileName = "PlayerPhysicsData", menuName = "Scriptable Objects/PlayerPhysics")]
public class PlayerPhysicsData : ScriptableObject
{
    [Header("Movement & Jump")]
    public float jumpHeight = 3.5f;
    public float gravity = -9.81f;

    [Header("Dash Settings")]
    public float dashSpeed = 20f;
    public float dashTime = 0.2f;

    [Header("Weapon Stats")]
    public WeaponStat knifeStat;
    public WeaponStat forkStat;

    [Header("Skill Settings")]
    public float MaxSkillGauge = 100f;
    public float knifeGaugeGainAmount = 20f;
    public float forkGaugeGainAmount = 20f;

}