using System.Collections;
using Honjo;
using UnityEngine;

public interface IDamageable
{
    void TakeDamage(int damage);
    void TakeDamage(int damage, Vector2 hitDirection);
}

public class EnemyBase : MonoBehaviour, IDamageable
{
    [Header("参照データ (ScriptableObjects)")]
    [SerializeField] private EnemyDataSO statusData;
    [SerializeField] private MoveBehaviorSO moveBehavior;
    [SerializeField] private AttackBehaviorSO attackBehavior;

    [Header("動作確認用（現在の状態）")]
    [SerializeField] private int currentHp;
    private Transform playerTarget;

    [SerializeField] private GameObject staminaItemPrefab; // インスペクターでセット

    // この敵専用の移動状態データを保持
    private EnemyMoveState moveState;

    [Header("UI演出")]
    [SerializeField] private DamageText damageTextPrefab; // ダメージテキストのプレハブ
    [SerializeField] private Vector3 damageTextOffset = new Vector3(0f, 1.2f, 0f); // 敵の頭上のオフセット位置

    [Header("被ダメージ演出・フリーズ設定")]
    [SerializeField] private Transform visualTransform; // 見た目（SpriteRenderer等）のTransform
    [SerializeField] private float shakeDuration = 0.15f; // 見た目が揺れる時間
    [SerializeField] private float shakeMagnitude = 0.15f; // 見た目の揺れの強さ
    [SerializeField] private float freezeDuration = 1.0f; // 被弾時にフリーズ（停止）する時間（秒）

    private Vector3 originalVisualPos;
    private Coroutine shakeCoroutine;
    private Coroutine freezeCoroutine;

    // フリーズ状態管理フラグ
    private bool isFrozen = false;
    private bool isDead = false; // ★ 二重死亡防止フラグ

    private void Awake()
    {
        if (statusData != null)
        {
            currentHp = statusData.hp;
        }

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) playerTarget = player.transform;

        if (moveBehavior != null)
        {
            moveState = moveBehavior.Init(gameObject);
        }

        // ★ visualTransform が未設定、または自分自身が指定されている場合のガード処理
        if (visualTransform == null || visualTransform == transform)
        {
            // 子オブジェクトから最初に見つかった Transform（SpriteRenderer等の見た目）を取得
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.transform != transform)
            {
                visualTransform = sr.transform;
            }
            else
            {
                // 子オブジェクトが無い場合は揺らし演出用の子GameObjectを自動作成
                GameObject visualObj = new GameObject("VisualRoot");
                visualObj.transform.SetParent(transform);
                visualObj.transform.localPosition = Vector3.zero;
                visualTransform = visualObj.transform;
            }
        }

        // 子オブジェクトのローカル初期位置（通常は Vector3.zero）を記憶
        originalVisualPos = visualTransform.localPosition;
    }

    private void FixedUpdate()
    {
        // フリーズ中または死亡中は移動関数を実行しない
        if (isFrozen || isDead) return;

        if (moveBehavior != null && moveState != null)
        {
            moveBehavior.ExecuteMove(moveState, playerTarget, statusData.speed);
        }
    }

    public void PerformAttack()
    {
        // フリーズ中または死亡中は攻撃関数を実行しない
        if (isFrozen || isDead) return;

        if (attackBehavior != null)
        {
            attackBehavior.ExecuteAttack(transform, playerTarget, statusData.attack);
        }
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, Vector2.zero);
    }

    public void TakeDamage(int damage, Vector2 hitDirection)
    {
        // ★ 既に死亡処理中なら何もしない
        if (isDead) return;

        int actualDamage = Mathf.Max(1, damage - statusData.defense);
        currentHp -= actualDamage;

        // 1. 即時フィードバック
        if (HitFeedbackManager.Instance != null)
        {
            HitFeedbackManager.Instance.PlayHitFeedback();
        }

        PlayVisualShake();

        // ★ ダメージUIの生成（現在位置を元に生成）
        ShowDamageUI(actualDamage);

        // 2. 撃破判定
        if (currentHp <= 0)
        {
            isDead = true;
            StartCoroutine(DestroyNextFrameRoutine());
            return;
        }

        // 3. フリーズ処理の実行
        ApplyFreeze();
    }

    private void ShowDamageUI(int damage)
    {
        if (damageTextPrefab != null)
        {
            // 敵の「現在のワールド座標」にオフセットを乗せて確定させる
            Vector3 spawnPosition = transform.position + damageTextOffset;
            DamageText popUp = Instantiate(damageTextPrefab, spawnPosition, Quaternion.identity);
            popUp.Setup(damage);
        }
    }

    private void PlayVisualShake()
    {
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(VisualShakeRoutine());
    }

    private IEnumerator VisualShakeRoutine()
    {
        float timer = 0f;

        while (timer < shakeDuration)
        {
            timer += Time.unscaledDeltaTime;

            Vector2 randomOffset = Random.insideUnitCircle * shakeMagnitude;
            // ★ 本体（transform）ではなく、子要素（visualTransform）のローカル位置だけを揺らす
            visualTransform.localPosition = originalVisualPos + (Vector3)randomOffset;

            yield return null;
        }

        // 元の子ローカル位置に戻す
        visualTransform.localPosition = originalVisualPos;
    }

    private void ApplyFreeze()
    {
        if (freezeCoroutine != null) StopCoroutine(freezeCoroutine);
        freezeCoroutine = StartCoroutine(FreezeRoutine());
    }

    private IEnumerator FreezeRoutine()
    {
        isFrozen = true;

        if (moveState != null && moveState.Rb != null)
        {
            moveState.Rb.linearVelocity = Vector2.zero;
        }

        yield return new WaitForSecondsRealtime(freezeDuration);

        isFrozen = false;
    }

    /// <summary>
    /// ★ 安全に死亡処理を行うルーチン
    /// </summary>
    private IEnumerator DestroyNextFrameRoutine()
    {
        // 1. 当たり判定をオフにして連撃が入らないようにする
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;

        // ★ 1.5. スタミナアイテムの生成処理を追加
        if (staminaItemPrefab != null)
        {
            GameObject item = Instantiate(staminaItemPrefab, transform.position, Quaternion.identity);

            // ドロップ時にぽんっとランダムな方向へ弾き飛ばす演出（Rigidbody2Dがある場合）
            if (item.TryGetComponent<Rigidbody2D>(out var itemRb))
            {
                Vector2 randomDir = Random.insideUnitCircle.normalized;
                itemRb.AddForce(randomDir * 3.0f, ForceMode2D.Impulse);
            }
        }

        // 2. GameObject 自体は消さず、見た目（SpriteRenderer）だけを非表示にする
        // （これで Transform の位置情報が狂うのを防ぎます）
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (var r in renderers)
        {
            r.enabled = false;
        }

        // 1フレーム待ってから完全に削除
        yield return null;
        Destroy(gameObject);
    }
}