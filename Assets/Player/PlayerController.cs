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

            // 3. ダッシュ方向の取得
            Vector2 dashDir = GetDashDirection();

            // 【修正ポイント】ダッシュ中でない時だけ、エイム入力に合わせて回転させる
            if (!isDashing && dashDir.sqrMagnitude > 0.01f)
            {
                // 入力ベクトルから角度（度数法）を計算
                float angle = Mathf.Atan2(dashDir.y, dashDir.x) * Mathf.Rad2Deg;

                // スプライトの標準向きに合わせて調整してください（例: 上向きスプライトなら angle - 90f）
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
                // マウスを動かした、または右クリック中の場合
                bool isMouseMoving = Mouse.current.delta.ReadValue().sqrMagnitude > 0.1f;
                bool isRightClicking = Mouse.current.rightButton.isPressed;

                if (isMouseMoving || isRightClicking)
                {
                    // 動いた瞬間にタイマーをリセット（満タンにする）
                    mouseAimTimer = mouseAimHoldTime;
                }
                else if (mouseAimTimer > 0f)
                {
                    // マウスを止めている間は時間を減らす
                    mouseAimTimer -= Time.deltaTime;
                }

                // タイマーが残っていれば「エイム継続中」とみなす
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
            // ボタンが「押し込まれた時」
            if (value.isPressed)
            {
                if (!isDashing && currentStamina >= playerParameter.dashStaminaCost)
                {
                    isButtonHolding = true;
                }
            }
            // ボタンが「離された時」（ダッシュ発動）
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

            //【ダッシュ開始】攻撃判定を有効化
            if (playerAttack != null) playerAttack.SetAttackActive(true);

            Vector2 dashDirection = GetDashDirection();

            // 瞬時に加速力を与える
            rb.AddForce(dashDirection * playerParameter.dashForce, ForceMode2D.Impulse);

            // 一閃演出（変形処理）の開始
            if (scaleCoroutine != null) StopCoroutine(scaleCoroutine);
            scaleCoroutine = StartCoroutine(IssenScaleRoutine(playerParameter.dashDuration));

            float timer = 0f;

            while (timer < playerParameter.dashDuration)
            {
                timer += Time.fixedDeltaTime;

                float moveDistance = rb.linearVelocity.magnitude * Time.fixedDeltaTime;

                if (moveDistance > 0.001f)
                {
                    // 進行方向に CircleCast を飛ばして壁を判定
                    RaycastHit2D hit = Physics2D.CircleCast(
                        rb.position,
                        playerParameter.playerRadius,
                        rb.linearVelocity.normalized,
                        moveDistance,
                        playerParameter.wallLayer
                    );

                    // 壁にヒットした場合
                    if (hit.collider != null)
                    {
                        // 1. めり込み防止の位置補正
                        Vector2 safePosition = hit.point + (hit.normal * (playerParameter.playerRadius + 0.01f));
                        rb.position = safePosition;

                        HitFeedbackManager.Instance.PlayHitFeedback(0,0.75f,0.1f);
                        if (playerAttack != null) playerAttack.SetAttackActive(false);

                        // 2. 進行方向の速度ベクトルを壁の法線に対して反射
                        Vector2 reflectedVelocity = Vector2.Reflect(rb.linearVelocity, hit.normal);
                        rb.linearVelocity = reflectedVelocity * playerParameter.bounciness;

                        // 【修正ポイント】2D用に Z 軸の回転角度を計算してエフェクトを再生
                        if (wallHitEffectPool != null)
                        {
                            // 壁の法線（hit.normal）が指す角度（度数法）を計算
                            float effectAngle = Mathf.Atan2(hit.normal.y, hit.normal.x) * Mathf.Rad2Deg;

                            // Z軸のみ回転させた Quaternion を作成
                            Quaternion effectRotation = Quaternion.Euler(0f, 0f, effectAngle);

                            // 壁の表面位置に、2D平面上の正しい向きで再生！
                            wallHitEffectPool.PlayEffect(hit.point, effectRotation);
                        }

                        // 3. プレイヤー本体の向きを跳ね返り方向に更新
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

            //【ダッシュ終了】攻撃判定を無効化
            if (playerAttack != null) playerAttack.SetAttackActive(false);
        }

        /// <summary>
        /// ダッシュ時に細長くなり、ダッシュ時間に同期して滑らかに元の形に戻る
        /// </summary>
        private IEnumerator IssenScaleRoutine(float duration)
        {
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;

                // アニメーションカーブ評価値（1.0 -> 0.0）
                float eval = scaleCurve.Evaluate(progress);

                // originalScale と dashScale の間を評価値で補間
                visualTransform.localScale = Vector3.Lerp(originalScale, dashScale, eval);

                yield return null;
            }

            visualTransform.localScale = originalScale;
        }

        /// <summary>
        /// アクティブなデバイスに応じたダッシュ方向を取得する
        /// </summary>
        public Vector2 GetDashDirection()
        {
            // ■ ゲームパッド操作時
            if (currentDevice == ControlDeviceType.Gamepad)
            {
                if (lookInput.sqrMagnitude > 0.1f)
                {
                    lastDashDirection = lookInput.normalized;
                }

                return lastDashDirection;
            }

            // ■ キーボード＆マウス操作時
            if (mainCamera != null && Mouse.current != null)
            {
                Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
                Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);
                mouseWorldPos.z = 0f;

                Vector2 mouseDirection = (mouseWorldPos - transform.position);

                if (mouseDirection.sqrMagnitude > 0.01f)
                {
                    lastDashDirection = mouseDirection.normalized;
                    return lastDashDirection;
                }
            }

            if (moveInput != Vector2.zero)
            {
                lastDashDirection = moveInput;
                return lastDashDirection;
            }

            return lastDashDirection;
        }

        private void RecoverStamina()
        {
            if (currentStamina < playerParameter.maxStamina)
            {
                currentStamina += playerParameter.staminaRecoveryRate * Time.deltaTime;
                currentStamina = Mathf.Min(currentStamina, playerParameter.maxStamina);
            }
        }
    }
}