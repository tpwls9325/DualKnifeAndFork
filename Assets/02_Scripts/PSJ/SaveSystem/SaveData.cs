using UnityEngine;
using System.Collections.Generic;

public class SaveData
{
    public float currentMaxHP;
    public float currentAttackDamage;
    public float currentMoveSpeed;
    public int gold;

    public Vector3 playerPosition;
    public Quaternion playerRotation;

    public WeaponType currentUpgradeType;
    public bool isDashUpgradeUnlocked;

    public int currentStageIndex;

    public int savedHpIndex;
    public int savedDamageIndex;
    public int savedMoveSpeedIndex;
}
