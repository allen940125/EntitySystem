using UnityEngine;

namespace GameFramework.Actors
{ 
    [CreateAssetMenu(fileName = "Action3DMovementSO", menuName = "Data/Characters/Player/Action3DMovementSO")]
    public class Action3DMovementSO : ScriptableObject
    {
        [field: Header("玩家地上狀態資料")]
        [field: SerializeField] public PlayerGroundedData GroundedData { get; private set; }
        
        [field: Header("玩家天空狀態資料")]
        [field: SerializeField] public PlayerAirborneData AirborneData { get; private set; }
        
        [field: Header("玩家水中狀態資料")]
        [field: SerializeField] public PlayerSwimmingData SwimmingData { get; private set; }
    }
}