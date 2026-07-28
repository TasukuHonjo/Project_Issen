using Honjo;
using UnityEngine;

public interface IDamageable
{
    void TakeDamage(int damage);
}

public class EnemyBase : MonoBehaviour, IDamageable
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

    [Header("UI演出")]
    [SerializeField] private DamageText damageTextPrefab; // ダメージテキストのプレハブ
    [SerializeField] private Vector3 damageTextOffset = new Vector3(0f, 1.2f, 0f); // 敵の頭上のオフセット位置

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
        HitFeedbackManager.Instance.PlayHitFeedback();
        //ダメージUIの生成＆実行
        ShowDamageUI(actualDamage);

        if (currentHp <= 0)
        {
            Destroy(gameObject);
        }
    }

    private void ShowDamageUI(int damage)
    {
        if (damageTextPrefab != null)
        {
            // 敵の頭上位置に生成
            Vector3 spawnPosition = transform.position + damageTextOffset;
            DamageText popUp = Instantiate(damageTextPrefab, spawnPosition, Quaternion.identity);

            // 数値をセットして演出開始
            popUp.Setup(damage);
        }
    }
}