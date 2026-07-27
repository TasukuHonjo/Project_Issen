// 【実装例A】近接攻撃（ログ出力や判定の発生）
using UnityEngine;

[CreateAssetMenu(fileName = "MeleeAttack", menuName = "Enemy/Attack Behaviors/Melee Attack")]
public class MeleeAttackSO : AttackBehaviorSO
{
    public override void ExecuteAttack(Transform enemyTransform, Transform target, int attackPower)
    {
        Debug.Log($"{enemyTransform.name} の近接ひっかき攻撃！ ダメージ: {attackPower}");
        // ここで攻撃判定（OverlapSphereなど）を生成する
    }
}