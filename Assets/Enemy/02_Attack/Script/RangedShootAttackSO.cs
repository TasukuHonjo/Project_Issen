using UnityEngine;

[CreateAssetMenu(fileName = "RangedShootAttack", menuName = "Enemy/Attack Behaviors/Ranged Attack")]
public class RangedShootAttackSO : AttackBehaviorSO
{
    [SerializeField] private GameObject bulletPrefab;

    public override void ExecuteAttack(Transform enemyTransform, Transform target, int attackPower)
    {
        Debug.Log($"{enemyTransform.name} ‚ª’e‚ğ”­ËI");
        // ’e‚ğInstantiate‚µ‚Ä”ò‚Î‚·ˆ—
    }
}