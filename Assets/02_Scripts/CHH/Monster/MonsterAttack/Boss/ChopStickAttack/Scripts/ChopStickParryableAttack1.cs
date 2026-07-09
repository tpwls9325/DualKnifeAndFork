//using UnityEngine;
//using System.Collections;

//[CreateAssetMenu(fileName = "ChopstickParryableAttack1", menuName = "Scriptable Objects/Attack Patterns/Chopstick/ChopstickParryableAttack1")]

//public class ChopstickParryableAttack1 : MonsterAttackStrategy
//{
//    [SerializeField] string _attackStateName = "Chopstick_ParryableAttack1";
//    [SerializeField] float _maxWindupTimeout = 3f;

//    public override IEnumerator ExecuteAttack(GameObject attacker, GameObject target)
//    {
//        MeshCollider mc = attacker.GetComponentInChildren<MeshCollider>();
//        MonsterController controller = attacker.GetComponent<MonsterController>();
//        Rigidbody rb = attacker.GetComponent<Rigidbody>();

//        if (mc == null || controller == null || rb == null)
//        {
//            Debug.LogError("필수 컴포넌트가 없습니다.");
//            yield break;
//        }

//        Transform attackerTransform = attacker.transform;
//        MonsterData attackerData = controller.Data;
//        Animator anim = attackerData.AnimController;

//        controller.Movement.IsLocked = true;
//        rb.isKinematic = true;

//        anim.SetTrigger("ParryableAttack1");

//        int attackStateHash = Animator.StringToHash(_attackStateName);
//        float waitElapsed = 0f;
//        bool entered = false;


//        while (waitElapsed < _maxWindupTimeout)
//        {
//            // 트랜지션 중이면 "다음 상태"가 Attack 인지 확인 → 이미 전환이 시작된 것으로 간주
//            if (anim.IsInTransition(0))
//            {
//                if (anim.GetNextAnimatorStateInfo(0).shortNameHash == attackStateHash)
//                {
//                    entered = true;
//                    break;
//                }
//            }
//            else
//            {
//                if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == attackStateHash)
//                {
//                    entered = true;
//                    break;
//                }
//            }

//            waitElapsed += Time.deltaTime;
//            yield return null;
//        }

//        // 타임아웃까지 Attack 상태로 진입하지 못하면 경고 로그 출력 후 안전하게 종료
//        if (!entered)
//        {
//            Debug.LogWarning($" '{_attackStateName}' 상태로 진입하지 못했습니다. 상태 이름과 트랜지션 설정을 확인하세요.");
//            // 락만 풀고 안전하게 종료
//            rb.isKinematic = false;
//            controller.Movement.IsLocked = false;
//            yield break;
//        }
//        yield return null;
        
//        if (Random.Range(0f, 1f) < 0.3f && controller.Combat.IsPhase2)
//        {
//            Debug.Log($"몬스터 소환");
//        }

//        if (anim.IsInTransition(0))
//            yield return new WaitUntil(() => !anim.IsInTransition(0));

//        //float AttackDuration = anim.GetCurrentAnimatorStateInfo(0).length;
//        yield return new WaitUntil(() =>
//        {
//            var s = anim.GetCurrentAnimatorStateInfo(0);
//            return s.shortNameHash != attackStateHash || s.normalizedTime >= 1f;
//        });

//    }

//    public override void OnPlayerTrigger(GameObject attacker, GameObject target)
//    {
//        PlayerBase pb = target.GetComponent<PlayerBase>();
//        MonsterController controller = attacker.GetComponent<MonsterController>();
//        MeshCollider mc = attacker.GetComponentInChildren<MeshCollider>();

//        Debug.Log("패링공격 1에서 플레이어 트리거 감지");
//        if (controller.Combat.IsAttacking == false)
//        {
//            return;
//        }

//        if (pb == null)
//        {
//            Debug.LogError("타겟에 PlayerBase 컴포넌트가 없습니다.");
//            return;
//        }

//        if (pb.IsParryWindow)
//        {
//            Debug.Log("패링 성공!");
//            pb.OnParrySuccess();
//            controller.Combat.StopAttack();
//            controller.OnParried();
//            attacker.GetComponentInChildren<MeshRenderer>().enabled = true;
//            controller.Data.AnimController.SetTrigger("Parried");
//            controller.Movement.IsLocked = false;
//        }
//        else
//        {
//            Debug.Log("패링 실패!");
//            pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage);
//        }
//    }

//}
