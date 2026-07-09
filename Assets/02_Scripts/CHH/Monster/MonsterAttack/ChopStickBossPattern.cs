using System.Collections;
using UnityEngine;

// MonsterAttackStrategy를 상속하여 MonsterAnimationRelay에 직접 등록 가능하게 함
public abstract class ChopStickBossPattern : MonsterAttackStrategy
{
    // 단일 유닛용 ExecuteAttack은 이 클래스에서 사용하지 않음
    public override IEnumerator ExecuteAttack(GameObject attacker, GameObject target)
    {
        yield break;
    }

    public abstract IEnumerator ExecutePattern(
        MonsterController unitA,
        MonsterController unitB,
        GameObject target,
        Transform[] waypoints = null);
}