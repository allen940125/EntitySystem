using UnityEngine;

[CreateAssetMenu(fileName = "JumpAbility", menuName = "Abilities/Jump")]
public class JumpAbilitySO : AbilitySO
{
    public Vector3 jumpForce = new Vector3(0f, 8f, 0f);

    private void Reset()
    {
        // 預設跳躍必須在地面上，且不能在定身/暈眩/死亡時跳
        requiredStates = EntityStateFlags.Grounded;
        blockStates = EntityStateFlags.Dead | EntityStateFlags.Stunned | EntityStateFlags.Rooted;
    }

    public override void Activate(AbilityRunner runner)
    {
        if (runner.TryGetComponent(out GameFramework.Actors.EntityMotor motor))
        {
            motor.Jump(jumpForce);
        }
    }
}