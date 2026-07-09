
using UnityEngine;

public enum PlayerState
{
    IDLE,
    MOVE,
    JUMP,
    DASH,
    ATTACK1,
    ATTACK2,
    ATTACK3,
    AIR_ATTACK,
    UP_ATTACK,
    SKILL_WHIRLWIND,
    SKILL_SPINTHRUST,
    PARRY,
    HIT,
    ISDEAD
}

public enum PlayerCondition
{
    BASE,
    COMBAT,
    ISDEAD
}

public enum WeaponType { DEFAULT, CLEAVER, CHOPSTICK }

[System.Serializable]
public struct WeaponModelData
{
    public WeaponType Type;
    public GameObject Model;
}