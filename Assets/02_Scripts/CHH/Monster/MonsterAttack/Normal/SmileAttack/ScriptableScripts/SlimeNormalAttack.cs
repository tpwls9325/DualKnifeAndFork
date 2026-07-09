using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName = "SlimeNormalAttack", menuName = "Scriptable Objects/Attack Patterns/Slime/SlimeNormalAttack")]
public class SlimeNormalAttack : MonsterAttackStrategy
{
    [SerializeField] string _attackStateName = "Slime_NormalAttack"; // 돌진 본 공격 애니메이터 상태 이름 (Windup 다음 상태)
    [SerializeField] LayerMask _groundLayer;
    [SerializeField] float _maxWindupTimeout = 3f;            // Windup → Attack 전환 안전 타임아웃 (트리거/트랜지션 누락 대비)      
    [SerializeField] float _dashSpeed = 5f;
    [SerializeField] float _dashRange = 5f;                    // 돌진 거리
    [SerializeField] float _recoveryDuration = 0.2f;   // 돌진 후 회복(commit) 시간. 이 동안에는 회전/추적 잠금 유지.
    [SerializeField] float _raycastDistance = 1f; // 돌진 중 벽 충돌 감지용 레이캐스트 길이

    [Range(0f, 1f)] [SerializeField] float _attackSoundVolume = 1f;
    private bool _isHit;

    public override IEnumerator ExecuteAttack(GameObject attacker, GameObject target)
    {
        MeshCollider mc = attacker.GetComponentInChildren<MeshCollider>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        Rigidbody rb = attacker.GetComponent<Rigidbody>();

        if (mc == null || controller == null || rb == null)
        {
            Debug.LogError("필수 컴포넌트가 없습니다.");
            yield break;
        }

        Transform attackerTransform = attacker.transform;
        MonsterData attackerData = controller.Data;
        Animator anim = attackerData.AnimController;

        // 움직임 차단
        controller.Movement.IsLocked = true;
        rb.isKinematic = true;
        _isHit = false;

        // 타게팅 고정
        Vector3 dashDirection;
        if (target != null)
        {
            Vector3 toTarget = target.transform.position - attackerTransform.position;
            toTarget.y = 0f;
            dashDirection = toTarget.sqrMagnitude > 0.0001f
                ? toTarget.normalized
                : attackerTransform.forward;
            attackerTransform.rotation = Quaternion.LookRotation(dashDirection);
        }
        else
        {
            dashDirection = attackerTransform.forward;
        }
        // 전조 애니메이션 시작
        anim.SetTrigger("NormalAttack1");

        // 3) 전조 → Attack 상태 진입 대기.

        int attackStateHash = Animator.StringToHash(_attackStateName);
        float waitElapsed = 0f;
        bool entered = false;


        while (waitElapsed < _maxWindupTimeout)
        {
            // 트랜지션 중이면 "다음 상태"가 Attack 인지 확인 → 이미 전환이 시작된 것으로 간주
            if (anim.IsInTransition(0))
            {
                if (anim.GetNextAnimatorStateInfo(0).shortNameHash == attackStateHash)
                {
                    entered = true;
                    break;
                }
            }
            else
            {
                if (anim.GetCurrentAnimatorStateInfo(0).shortNameHash == attackStateHash)
                {
                    entered = true;
                    break;
                }
            }

            waitElapsed += Time.deltaTime;
            yield return null;
        }

        // 타임아웃까지 Attack 상태로 진입하지 못하면 경고 로그 출력 후 안전하게 종료
        if (!entered)
        {
            Debug.LogWarning($" '{_attackStateName}' 상태로 진입하지 못했습니다. 상태 이름과 트랜지션 설정을 확인하세요.");
            // 락만 풀고 안전하게 종료
            rb.isKinematic = false;
            controller.Movement.IsLocked = false;
            yield break;
        }

        // 4) Attack 상태 진입 확인 후, 콜라이더 트리거화 (충돌 감지 → 데미지 적용)
        mc.isTrigger = true;
        if (anim.IsInTransition(0))
            yield return new WaitUntil(() => !anim.IsInTransition(0));

        float dashDuration = anim.GetCurrentAnimatorStateInfo(0).length;

        // 5) Attack 애니메이션 재생되는 동안 대쉬 이동 수행
        float timer = 0f;
        float movedistance = 0f;
        float capsuleRadius = 0.5f;

        while (timer < dashDuration)
        {
            timer += Time.deltaTime;

            // 벽 감지
            bool blocked = false;

            // SphereCast로 벽과 충돌하는지 두껍게 검사
            if (Physics.SphereCast(
                    controller.transform.position + Vector3.up * 1f,
                    capsuleRadius,
                    dashDirection,
                    out RaycastHit hit,
                    _raycastDistance,
                    _groundLayer)) // 아예 매개변수에 _groundLayer를 넣어서 비트연산 오류 해결
            {
                blocked = true;
            }

            if (blocked || movedistance >= _dashRange || _isHit)
            {
                // 벽에 막히면 while문 이동 중지. 남은 애니메이션이 끝날 때까지 대기
                yield return null;
                continue;
            }

            float step = _dashSpeed * Time.deltaTime;
            attackerTransform.position += dashDirection * step;
            movedistance += step;
            yield return null;
        }

        yield return new WaitUntil(() =>
        {
            var s = anim.GetCurrentAnimatorStateInfo(0);
            return s.shortNameHash != attackStateHash || s.normalizedTime >= 1f;
        });

        // 7) (선택) 회복 시간 — "갔다가 돌아옴" 체감 줄이려면 다시 켜기 권장
        yield return new WaitForSeconds(_recoveryDuration);


        mc.isTrigger = false;
        rb.isKinematic = false;
        controller.Movement.IsLocked = false;
    }


    public override void OnPlayerTrigger(GameObject attacker, GameObject target)
    {
        PlayerBase pb = target.GetComponent<PlayerBase>();
        MonsterController controller = attacker.GetComponent<MonsterController>();
        if (pb.IsParryWindow)
        {
            controller.OnParried();
            //if (pb is KnifePlayer knife)
            //{
            //    PlayerManager.Instance._currentKnifeSkillGauge += 20f; // 패링 성공 시 스킬 게이지 증가 (예시값)
            //}
            //else if (pb is ForkPlayer fork)
            //{
            //    PlayerManager.Instance._currentForkSkillGauge += 20f; // 패링 성공 시 스킬 게이지 증가 (예시값)
            //}
            pb.OnParrySuccess();
          
        }
        else
        {
            pb.OnDamaged(attacker.transform.position, controller.Data.AttackDamage); // 예시 데미지값
            
        }
        _isHit = true;

    }

    public override void OnSoundTrigger(GameObject attacker, GameObject target)
    {
        SoundManager.Instance.PlaySFX("MonsterAttack", _attackSoundVolume);
    }
}