using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Honjo
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerController : MonoBehaviour
    {
        // 最後に操作したデバイスの種類
        public enum ControlDeviceType
        {
            KeyboardMouse,
            Gamepad
        }

        [Header("プレイヤーのパラメータ")]
        [SerializeField] private PlayerParameter playerParameter;
        public PlayerParameter PlayerParameter => playerParameter;

        [Header("外部参照")]
        [SerializeField] private DashIndicator dashIndicator;
        [SerializeField] private StaminaBarUI staminaBarUI;
        [SerializeField] private EffectPool wallHitEffectPool;
        [SerializeField] private PlayerAttack playerAttack;

        [Header("一閃（Squash & Stretch）演出")]
        [SerializeField] private Transform visualTransform; // プレイヤーの見た目（SpriteRenderer等のオブジェクト）
        [SerializeField] private Vector3 dashScale = new Vector3(2.2f, 0.25f, 1f); // X: 伸び(進行方向), Y: 厚み(細さ)
        [SerializeField] private AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f); // 演出カーブ

        [Header("エイムアシスト設定")]
        [SerializeField] private bool enableAimAssist = true;         // アシストのON/OFF
        [SerializeField] private float assistRadius = 8.0f;            // 検索半径
        [SerializeField] private float assistAngle = 60.0f;           // 扇状の画角（例: 60度なら入力の左右30度以内）
        [SerializeField] private float assistHoldTime = 0.25f;         // ★新規：アシストを継続させる時間（秒）
        [SerializeField] private LayerMask enemyLayer;               // 敵のレイヤー
        [Range(0f, 1f)]
        [SerializeField] private float assistStrength = 1.0f;          // 1.0fで完全に敵へ吸い付き、0.0fで補正なし

        private Transform currentAssistTarget = null; // 現在ロック中の敵
        private float assistTimer = 0f;               // アシスト継続用タイマー

        private Rigidbody2D rb;
        private Camera mainCamera;
        private PlayerInput playerInput;

        private Vector2 moveInput;
        private Vector2 lookInput;

        // 現在アクティブな入力デバイス
        private ControlDeviceType currentDevice = ControlDeviceType.KeyboardMouse;

        // ダッシュ・スタミナ状態管理
        private float currentStamina;
        private bool isDashing = false;
        private bool isButtonHolding = false; // ボタン押し込み中フラグ

        public float CurrentStamina => currentStamina;
        public ControlDeviceType CurrentDevice => currentDevice;

        // 最後に決定したダッシュ方向を保持（初期値は上方向）
        private Vector2 lastDashDirection = Vector2.up;

        [Header("エイム表示調整")]
        [SerializeField] private float mouseAimHoldTime = 1.0f; // マウスを止めてから非表示にするまでの維持時間（秒）
        private float mouseAimTimer = 0f;

        private Vector3 originalScale = Vector3.one;
        private Coroutine scaleCoroutine;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            playerInput = GetComponent<PlayerInput>();
            mainCamera = Camera.main;

            // visualTransform 未割り当ての場合は自身を設定
            if (visualTransform == null) visualTransform = transform;
            originalScale = visualTransform.localScale;

            if (playerParameter != null)
            {
                rb.mass = playerParameter.mass;
                rb.linearDamping = playerParameter.linearDamping;
                currentStamina = playerParameter.maxStamina;
            }
            else
            {
                Debug.LogError("PlayerParameter がセットされていません！Inspectorを確認してください。", this);
            }
        }

        private void OnEnable()
        {
            if (playerInput != null)
            {
                playerInput.onControlsChanged += OnControlsChanged;
                UpdateCurrentDevice(playerInput.currentControlScheme);
            }
        }

        private void OnDisable()
        {
            if (playerInput != null)
            {
                playerInput.onControlsChanged -= OnControlsChanged;
            }
        }

        private void OnControlsChanged(PlayerInput input)
        {
            UpdateCurrentDevice(input.currentControlScheme);
        }

        private void UpdateCurrentDevice(string schemeName)
        {
            if (schemeName == "Gamepad")
            {
                currentDevice = ControlDeviceType.Gamepad;
            }
            else
            {
                currentDevice = ControlDeviceType.KeyboardMouse;
            }
        }

        private void Update()
        {
            RecoverStamina();

            // 1. スタミナ条件の判定
            bool hasEnoughStamina = currentStamina >= playerParameter.dashStaminaCost;

            // 2. スタミナバーUIの数値と色の更新
            if (staminaBarUI != null && playerParameter != null)
            {
                staminaBarUI.UpdateStamina(currentStamina, playerParameter.maxStamina, hasEnoughStamina);
            }

            // 3. ダッシュ方向の取得（エイムアシスト補正済み）
            Vector2 dashDir = GetDashDirection();

            // ダッシュ中でない時だけ、エイム入力に合わせて回転させる
            if (!isDashing && dashDir.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(dashDir.y, dashDir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            // 4. 表示フラグの判定
            bool isAiming = IsAiming();
            bool shouldShowIndicator = (isAiming || isButtonHolding || isDashing) && (hasEnoughStamina || isDashing);

            bool isStaminaNotFull = playerParameter != null && currentStamina < playerParameter.maxStamina;
            bool shouldShowStamina = shouldShowIndicator || isStaminaNotFull;

            // 5. インジケーターの表示制御
            if (dashIndicator != null)
            {
                dashIndicator.UpdateIndicator(dashDir);
                dashIndicator.SetVisible(shouldShowIndicator);
            }

            // 6. スタミナバーUIの表示制御
            if (staminaBarUI != null)
            {
                staminaBarUI.SetVisible(shouldShowStamina);
            }
        }

        /// <summary>
        /// 現在エイム操作を行っているか判定
        /// </summary>
        private bool IsAiming()
        {
            // ■ ゲームパッド操作時：右スティックを倒していればエイム中
            if (currentDevice == ControlDeviceType.Gamepad)
            {
                return lookInput.sqrMagnitude > 0.05f;
            }

            // ■ キーボード＆マウス操作時
            if (Mouse.current != null)
            {
                bool isMouseMoving = Mouse.current.delta.ReadValue().sqrMagnitude > 0.1f;
                bool isRightClicking = Mouse.current.rightButton.isPressed;

                if (isMouseMoving || isRightClicking)
                {
                    mouseAimTimer = mouseAimHoldTime;
                }
                else if (mouseAimTimer > 0f)
                {
                    mouseAimTimer -= Time.deltaTime;
                }

                return mouseAimTimer > 0f;
            }

            return false;
        }

        private void FixedUpdate()
        {
            if (isDashing) return;

            if (moveInput != Vector2.zero)
            {
                rb.AddForce(moveInput * playerParameter.moveForce, ForceMode2D.Force);
            }

            if (rb.linearVelocity.magnitude > playerParameter.maxSpeed)
            {
                rb.linearVelocity = rb.linearVelocity.normalized * playerParameter.maxSpeed;
            }
        }

        private void OnMove(InputValue value)
        {
            moveInput = value.Get<Vector2>().normalized;
        }

        private void OnLook(InputValue value)
        {
            lookInput = value.Get<Vector2>();
        }

        private void OnAttack(InputValue value)
        {
            if (value.isPressed)
            {
                if (!isDashing && currentStamina >= playerParameter.dashStaminaCost)
                {
                    isButtonHolding = true;
                }
            }
            else
            {
                if (isButtonHolding)
                {
                    isButtonHolding = false;
                    StartCoroutine(DashRoutine());
                }
            }
        }

        private IEnumerator DashRoutine()
        {
            isDashing = true;
            rb.linearDamping = playerParameter.dashLinearDamping;
            currentStamina -= playerParameter.dashStaminaCost;

            if (playerAttack != null) playerAttack.SetAttackActive(true);

            Vector2 dashDirection = GetDashDirection();

            rb.AddForce(dashDirection * playerParameter.dashForce, ForceMode2D.Impulse);

            if (scaleCoroutine != null) StopCoroutine(scaleCoroutine);
            scaleCoroutine = StartCoroutine(IssenScaleRoutine(playerParameter.dashDuration));

            float timer = 0f;

            while (timer < playerParameter.dashDuration)
            {
                timer += Time.fixedDeltaTime;

                float moveDistance = rb.linearVelocity.magnitude * Time.fixedDeltaTime;

                if (moveDistance > 0.001f)
                {
                    RaycastHit2D hit = Physics2D.CircleCast(
                        rb.position,
                        playerParameter.playerRadius,
                        rb.linearVelocity.normalized,
                        moveDistance,
                        playerParameter.wallLayer
                    );

                    if (hit.collider != null)
                    {
                        Vector2 safePosition = hit.point + (hit.normal * (playerParameter.playerRadius + 0.01f));
                        rb.position = safePosition;

                        HitFeedbackManager.Instance.PlayHitFeedback(0, 0.75f, 0.1f);
                        if (playerAttack != null) playerAttack.SetAttackActive(false);

                        Vector2 reflectedVelocity = Vector2.Reflect(rb.linearVelocity, hit.normal);
                        rb.linearVelocity = reflectedVelocity * playerParameter.bounciness;

                        if (wallHitEffectPool != null)
                        {
                            float effectAngle = Mathf.Atan2(hit.normal.y, hit.normal.x) * Mathf.Rad2Deg;
                            Quaternion effectRotation = Quaternion.Euler(0f, 0f, effectAngle);
                            wallHitEffectPool.PlayEffect(hit.point, effectRotation);
                        }

                        if (reflectedVelocity.sqrMagnitude > 0.01f)
                        {
                            float reflectAngle = Mathf.Atan2(reflectedVelocity.y, reflectedVelocity.x) * Mathf.Rad2Deg;
                            transform.rotation = Quaternion.Euler(0f, 0f, reflectAngle);
                        }
                    }
                }

                yield return new WaitForFixedUpdate();
            }

            rb.linearDamping = playerParameter.linearDamping;
            isDashing = false;

            if (playerAttack != null) playerAttack.SetAttackActive(false);
        }

        private IEnumerator IssenScaleRoutine(float duration)
        {
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;
                float eval = scaleCurve.Evaluate(progress);

                visualTransform.localScale = Vector3.Lerp(originalScale, dashScale, eval);

                yield return null;
            }

            visualTransform.localScale = originalScale;
        }

        /// <summary>
        /// アクティブなデバイスに応じたダッシュ方向を取得する（エイムアシスト対応）
        /// </summary>
        public Vector2 GetDashDirection()
        {
            Vector2 rawDir = lastDashDirection;

            // ■ ゲームパッド操作時
            if (currentDevice == ControlDeviceType.Gamepad)
            {
                if (lookInput.sqrMagnitude > 0.1f)
                {
                    rawDir = lookInput.normalized;
                }
            }
            // ■ キーボード＆マウス操作時
            else if (mainCamera != null && Mouse.current != null)
            {
                Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
                Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);
                mouseWorldPos.z = 0f;

                Vector2 mouseDirection = (mouseWorldPos - transform.position);

                if (mouseDirection.sqrMagnitude > 0.01f)
                {
                    rawDir = mouseDirection.normalized;
                }
                else if (moveInput != Vector2.zero)
                {
                    rawDir = moveInput;
                }
            }
            else if (moveInput != Vector2.zero)
            {
                rawDir = moveInput;
            }

            // ■ エイムアシスト処理（入力方向の扇状エリア内の敵へ補正）を適用
            Vector2 finalDir = ApplyAimAssist(rawDir);
            lastDashDirection = finalDir;

            return lastDashDirection;
        }

        /// <summary>
        /// 入力方向の扇状（Cone）エリア内にいる敵へエイムアシストを適用する（指定時間だけ継続）
        /// </summary>
        private Vector2 ApplyAimAssist(Vector2 inputDirection)
        {
            if (!enableAimAssist || inputDirection.sqrMagnitude < 0.01f)
            {
                ResetAssist();
                return inputDirection;
            }

            // 扇形エリア内のベストな敵を検索
            Transform targetEnemy = GetBestEnemyInCone(inputDirection);

            if (targetEnemy != null)
            {
                // 新しいターゲットに切り替わったらタイマーをセット
                if (targetEnemy != currentAssistTarget)
                {
                    currentAssistTarget = targetEnemy;
                    assistTimer = assistHoldTime;
                }
            }
            else
            {
                // 範囲内に敵がいなくなったら即リセット
                ResetAssist();
                return inputDirection;
            }

            // タイマーが残っている時間だけ吸い付きを適用
            if (assistTimer > 0f)
            {
                assistTimer -= Time.deltaTime;

                // 敵への方向ベクトルを計算
                Vector2 dirToEnemy = ((Vector2)currentAssistTarget.position - (Vector2)transform.position).normalized;

                // assistStrength(0~1) に応じて補間
                Vector2 assistedDir = Vector2.Lerp(inputDirection.normalized, dirToEnemy, assistStrength);
                return assistedDir.normalized;
            }

            // タイマー切れ（0.25秒経過）後はプレイヤーの生の入力を返す
            return inputDirection;
        }

        /// <summary>
        /// アシストターゲットとタイマーのリセット
        /// </summary>
        private void ResetAssist()
        {
            currentAssistTarget = null;
            assistTimer = 0f;
        }

        /// <summary>
        /// 入力方向の扇状（Cone）エリア内にいる敵の中から、最も入力方向に近い（角度差が小さい）敵を取得する
        /// </summary>
        private Transform GetBestEnemyInCone(Vector2 inputDirection)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, assistRadius, enemyLayer);

            Transform bestTarget = null;
            float minAngle = float.MaxValue;

            Vector2 playerPos = transform.position;
            Vector2 normalizedInput = inputDirection.normalized;

            foreach (var col in hits)
            {
                if (col.TryGetComponent<IDamageable>(out _))
                {
                    Vector2 dirToEnemy = ((Vector2)col.transform.position - playerPos).normalized;

                    // 入力方向と敵方向の角度差（0～180度）を計算
                    float angle = Vector2.Angle(normalizedInput, dirToEnemy);

                    // 設定した扇状の範囲内（アシスト角度の半分以下）に収まっているかチェック
                    if (angle <= assistAngle * 0.5f)
                    {
                        // より入力の正面（角度差が最小）の敵を選択
                        if (angle < minAngle)
                        {
                            minAngle = angle;
                            bestTarget = col.transform;
                        }
                    }
                }
            }

            return bestTarget;
        }

        private void RecoverStamina()
        {
            if (currentStamina < playerParameter.maxStamina)
            {
                currentStamina += playerParameter.staminaRecoveryRate * Time.deltaTime;
                currentStamina = Mathf.Min(currentStamina, playerParameter.maxStamina);
            }
        }

        // シーンビューでアシスト範囲（円と扇状のライン）を表示
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, assistRadius);

            // 最後に保持したダッシュ方向に対して、アシスト有効角度（扇形）を描画
            Vector3 forward = lastDashDirection.normalized;
            if (forward.sqrMagnitude > 0.01f)
            {
                Vector3 leftDir = Quaternion.Euler(0, 0, assistAngle * 0.5f) * forward;
                Vector3 rightDir = Quaternion.Euler(0, 0, -assistAngle * 0.5f) * forward;

                Gizmos.color = Color.yellow;
                Gizmos.DrawRay(transform.position, leftDir * assistRadius);
                Gizmos.DrawRay(transform.position, rightDir * assistRadius);
            }
        }
        /// <summary>
        /// スタミナを回復する（回復アイテム等から呼び出す）
        /// </summary>
        public void RestoreStamina(float amount)
        {
            if (playerParameter == null) return;

            currentStamina += amount;
            currentStamina = Mathf.Min(currentStamina, playerParameter.maxStamina);
        }
    }
}