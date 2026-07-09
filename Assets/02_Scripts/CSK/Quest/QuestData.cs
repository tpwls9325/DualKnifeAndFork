using UnityEngine;

public enum QuestConditionType
{
    None,
    TimeLimit,
    KillCount,
    StageClear
}

public enum QuestSpecialEffect { None, SetHp, SpeedUp, AttackUp }

[CreateAssetMenu(fileName = "NewQuestData", menuName = "Quest/QuestData")]
public class QuestData : ScriptableObject
{
    [Header("기본 정보")]
    public string _questName;
    [TextArea] public string _description;

    [Header("달성 조건")]
    public QuestConditionType _conditionType;
    public int _targetValue;
    public float _timeLimit; // 0이면 무제한
    public float _killCount;

    [Header("특수 조건")]
    public int _setHp;

    [Header("특수 보상")]
    public int _bonusAttackPower;
    public float _bonusMoveSpeed;
    public float _bonusHp;
    public int _rewardGold;
}