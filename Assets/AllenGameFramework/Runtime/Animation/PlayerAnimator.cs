using UnityEngine;

public class PlayerAnimator : MonoBehaviour
{
    public Animator anim;
    
    // 把原本 SO 裡的字串，直接變成這裡的靜態唯讀 Hash
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int InAirHash = Animator.StringToHash("InAir");
    private static readonly int IsSlidingHash = Animator.StringToHash("IsSliding");

}