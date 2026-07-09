using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private CharacterController _controller;
    private PlayerPhysicsData _data; // SO 참조

    public float VerticalVelocity { get; set; }
    public bool IsGrounded { get; private set; }

    public void Init(CharacterController controller, PlayerPhysicsData data)
    {
        _controller = controller;
        _data = data;
    }

    public void CheckGround(Transform groundCheck, float radius, LayerMask layer)
    {
        IsGrounded = Physics.CheckSphere(groundCheck.position, radius, layer);
    }

    public void ApplyGravity(bool isAirAttacking, bool isJumpPressed)
    {
        if (IsGrounded && VerticalVelocity < 0)
        {
            VerticalVelocity = -2f;
        }
        else
        {
            // 공중 공격 시 중력 0.5배 (사용자님 로직)
            float gravityMultiplier = isAirAttacking ? 0.5f : 1.0f;

            // 가변 점프: 상승 중 키를 떼면 중력 4배 가속 (사용자님 로직)
            if (VerticalVelocity > 0 && !isJumpPressed)
            {
                VerticalVelocity += _data.gravity * 4f * Time.deltaTime;
            }

            VerticalVelocity += _data.gravity * gravityMultiplier * Time.deltaTime;
        }
    }
    //public void Jump()
    //{
    //    VerticalVelocity = Mathf.Sqrt(_data.jumpHeight * -2f * _data.gravity);
    //}
}