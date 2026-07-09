using System.Collections;
using UnityEngine;


[CreateAssetMenu(fileName = "RollingPinNormalAttack2", menuName = "Scriptable Objects/Attack Patterns/RollingPin/RollingPinNormalAttack2")]
public class RollingPinNormalAttack2 : MonsterAttackStrategy
{
    public override IEnumerator ExecuteAttack(GameObject attacker, GameObject target)
    {
        MeshRenderer mr = attacker.GetComponentInChildren<MeshRenderer>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        Rigidbody rb = attacker.GetComponent<Rigidbody>();

        // null 체크
        if (mr == null || controller == null || rb == null)
        {
            Debug.LogError("필수 컴포넌트가 없습니다.");
            yield break;
        }

        Transform attackerTransform = attacker.transform;
        MonsterData attackerData = controller.Data;


        // 2. 공격 실행: 애니메이션 트리거
        controller.Movement.IsLocked = true; // 공격 예고 동안 이동 잠금
        rb.isKinematic = true; // 공격 중 물리충돌/ 이동 방지
        attackerData.AnimController.SetBool("NormalAttack2", true);
        int waitFrame = 0;
        yield return new WaitUntil(() =>
        {
            waitFrame++;
            return attackerData.AnimController.IsInTransition(0) || waitFrame > 2;
        }); // 애니메이션이 전환되거나 2프레임이 지날 때까지 대기
        yield return new WaitUntil(() => !attackerData.AnimController.IsInTransition(0)); // 애니메이션이 전환이 끝날 때까지 대기

        float attackDuration = attackerData.AnimController.GetCurrentAnimatorStateInfo(0).length; // 애니메이션 길이만큼 대기
        yield return new WaitForSeconds(attackDuration);

        attackerData.AnimController.SetBool("NormalAttack2", false);

        waitFrame = 0;
        yield return new WaitUntil(() =>
        {
            waitFrame++;
            return attackerData.AnimController.IsInTransition(0) || waitFrame > 2;
        }); // 애니메이션이 전환되거나 2프레임이 지날 때까지 대기
        yield return new WaitUntil(() => !attackerData.AnimController.IsInTransition(0)); // 애니메이션이 전환이 끝날 때까지 대기

        rb.isKinematic = false;
        controller.Movement.IsLocked = false;
    }

    public override void OnPlayerTrigger(GameObject attacker, GameObject target)
    {
        PlayerBase pb = target.GetComponent<PlayerBase>();
        MonsterController controller = attacker.GetComponent<MonsterController>();

        if (pb == null)
        {
            Debug.LogError("타겟에 PlayerBase 컴포넌트가 없습니다.");
            return;
        }

        pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage);
    }
    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("Swing", 0.8f);
    }
}
