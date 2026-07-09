using UnityEngine;

public class PlayerAnimEventRelay : MonoBehaviour
{
    private PlayerBase _playerParent;

    private void Awake()
    {
        // 부모 오브젝트에서 KnifePlayer나 ForkPlayer의 부모 클래스를 가져옵니다.
        _playerParent = GetComponentInParent<PlayerBase>();
    }

    // 애니메이션 이벤트에서 호출할 함수
    public void OnAttackEffect()
    {
        if (_playerParent != null)
        {
            // 부모의 공격 이펙트 실행 함수 호출
            _playerParent.ExecuteAttackVFX();
        }
    }

    public void OnSkillEffect()
    {
        if (_playerParent != null)
        {
            // 부모의 스킬 이펙트 실행 함수 호출
            if (_playerParent is KnifePlayer knifePlayer)
            {
                knifePlayer.ExecuteSkillWhirlwindVFX();
            }
            else if (_playerParent is ForkPlayer forkPlayer)
            {
                forkPlayer.ExecuteSkillSpinThrustVFX();
            }
        }
    }

    public void CanSwap()
    {
        if (_playerParent != null)
        {
            // 부모의 스왑 가능 상태 변경 함수 호출
            PlayerManager.Instance.CanSwap = true;
        }
    }

    public void CantSwap()
    {
        if (_playerParent != null)
        {
            // 부모의 스왑 가능 상태 변경 함수 호출
            PlayerManager.Instance.CanSwap = false;
        }
    }

}