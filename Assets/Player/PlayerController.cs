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

        [Header("外部参照")]
        [SerializeField] private DashIndicator dashIndicator;
        [SerializeField] private StaminaBarUI staminaBarUI;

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

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            playerInput = GetComponent<PlayerInput>();
            mainCamera = Camera.main;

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

            Vector2 dashDirection = GetDashDirection();

            // 瞬時に加速力を与える
            rb.AddForce(dashDirection * playerParameter.dashForce, ForceMode2D.Impulse);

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
                        // 1. めり込みを防止するため、壁の表面から半径分だけ浮かせた位置に補正
                        Vector2 safePosition = hit.point + (hit.normal * (playerParameter.playerRadius + 0.01f));
                        rb.position = safePosition;

                        // 2. 進行方向の速度ベクトルを壁の法線（hit.normal）に対して反射させる
                        Vector2 reflectedVelocity = Vector2.Reflect(rb.linearVelocity, hit.normal);

                        // 3. 反発力（bounciness）を掛けて速度を再設定
                        rb.linearVelocity = reflectedVelocity * playerParameter.bounciness;

                        // ※壁に当たったらそこでダッシュ状態を終了したい場合は下の break のコメントアウトを解除してください
                        // break; 
                    }
                }

                yield return new WaitForFixedUpdate();
            }

            rb.linearDamping = playerParameter.linearDamping;
            isDashing = false;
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