using System.Collections;
using UnityEngine;

// 몬스터 공격 패턴의 기본 틀
public abstract class MonsterAttackStrategy : ScriptableObject
{
    public abstract IEnumerator ExecuteAttack(GameObject attacker, GameObject target);
    public virtual void OnAttackHit(GameObject attacker, GameObject target) { }
    public virtual void OnPlayerTrigger(GameObject attacker, GameObject target) { }
    public virtual void OnSoundTrigger(GameObject attacker, GameObject target) { }

}

