using UnityEngine;

public class EnemyBase : MonoBehaviour
{
    [Header("参照データ (ScriptableObjects)")]
    [SerializeField] private EnemyDataSO statusData;
    [SerializeField] private MoveBehaviorSO moveBehavior;
    [SerializeField] private AttackBehaviorSO attackBehavior;

    [Header("動作確認用（現在の状態）")]
    private int currentHp;
    private Transform playerTarget;

    // この敵専用の移動状態データを保持
    private EnemyMoveState moveState;

    private void Awake()
    {
        if (statusData != null)
        {
            currentHp = statusData.hp;
        }

        // 簡易的にプレイヤーを取得
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) playerTarget = player.transform;

        // 移動モジュールの初期化（自分専用の State を取得）
        if (moveBehavior != null)
        {
            moveState = moveBehavior.Init(gameObject);
        }
    }

    // 物理移動（Rigidbody2D）を行うため FixedUpdate に変更
    private void FixedUpdate()
    {
        if (moveBehavior != null && moveState != null)
        {
            moveBehavior.ExecuteMove(moveState, playerTarget, statusData.speed);
        }
    }

    // 攻撃のタイミングで呼ぶメソッド
    public void PerformAttack()
    {
        if (attackBehavior != null)
        {
            attackBehavior.ExecuteAttack(transform, playerTarget, statusData.attack);
        }
    }

    public void TakeDamage(int damage)
    {
        int actualDamage = Mathf.Max(1, damage - statusData.defense);
        currentHp -= actualDamage;
        if (currentHp <= 0) Destroy(gameObject);
    }
}