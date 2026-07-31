using UnityEngine;

// UŒ‚s“®‚Ìƒx[ƒX‚Æ‚È‚é’ŠÛSO
public abstract class AttackBehaviorSO : ScriptableObject
{
    public abstract void ExecuteAttack(Transform enemyTransform, Transform target, int attackPower);
}

//// yÀ‘•—áAz‹ßÚUŒ‚iƒƒOo—Í‚â”»’è‚Ì”­¶j
//[CreateAssetMenu(fileName = "MeleeAttack", menuName = "Enemy/Behaviors/Melee Attack")]
//public class MeleeAttackSO : AttackBehaviorSO
//{
//    public override void ExecuteAttack(Transform enemyTransform, Transform target, int attackPower)
//    {
//        Debug.Log($"{enemyTransform.name} ‚Ì‹ßÚ‚Ğ‚Á‚©‚«UŒ‚I ƒ_ƒ[ƒW: {attackPower}");
//        // ‚±‚±‚ÅUŒ‚”»’èiOverlapSphere‚È‚Çj‚ğ¶¬‚·‚é
//    }
//}

// yÀ‘•—áBz’e‚ğ”ò‚Î‚·‰“‹——£UŒ‚
//[CreateAssetMenu(fileName = "RangedShootAttack", menuName = "Enemy/Behaviors/Ranged Attack")]
//public class RangedShootAttackSO : AttackBehaviorSO
//{
//    [SerializeField] private GameObject bulletPrefab;

//    public override void ExecuteAttack(Transform enemyTransform, Transform target, int attackPower)
//    {
//        Debug.Log($"{enemyTransform.name} ‚ª’e‚ğ”­ËI");
//        // ’e‚ğInstantiate‚µ‚Ä”ò‚Î‚·ˆ—
//    }
//}