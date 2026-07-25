using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Honjo
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("プレイヤーのパラメータ")]
        [SerializeField] private PlayerParameter playerParameter;

        private Rigidbody2D rb;
        private Camera mainCamera;

        private Vector2 moveInput;
        private Vector2 lookInput; // マウス位置または右スティックの入力値

        // ダッシュ・スタミナ状態管理
        private float currentStamina;
        private bool isDashing = false;

        public float CurrentStamina => currentStamina;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            mainCamera = Camera.main; // カメラを取得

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

        private void Update()
        {
            RecoverStamina();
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

        /// <summary>
        /// PlayerInput (Look) から自動呼出（マウス座標 or 右スティック）
        /// </summary>
        private void OnLook(InputValue value)
        {
            lookInput = value.Get<Vector2>();
        }

        private void OnAttack(InputValue value)
        {
            if (value.isPressed && !isDashing && currentStamina >= playerParameter.dashStaminaCost)
            {
                StartCoroutine(DashRoutine());
            }
        }

        private IEnumerator DashRoutine()
        {
            isDashing = true;
            rb.linearDamping = playerParameter.dashLinearDamping;
            currentStamina -= playerParameter.dashStaminaCost;

            // ★ダッシュ方向の計算（Look入力判定）
            Vector2 dashDirection = GetDashDirection();

            rb.AddForce(dashDirection * playerParameter.dashForce, ForceMode2D.Impulse);

            yield return new WaitForSeconds(playerParameter.dashDuration);

            rb.linearDamping = playerParameter.linearDamping;
            isDashing = false;
        }

        /// <summary>
        /// マウスまたは右スティックからダッシュ方向を取得する
        /// </summary>
        private Vector2 GetDashDirection()
        {
            // 現在アクティブな入力デバイスを取得（Gamepad か Mouse/Keyboard か）
            if (Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame)
            {
                // 右スティック入力がある場合
                if (lookInput.sqrMagnitude > 0.1f)
                {
                    return lookInput.normalized;
                }
            }

            // マウス入力（スクリーン座標）からワールド座標上のプレイヤーからの方向を計算
            if (mainCamera != null)
            {
                Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(lookInput);
                Vector2 direction = (mouseWorldPos - transform.position);

                if (direction.sqrMagnitude > 0.01f)
                {
                    return direction.normalized;
                }
            }

            // マウス/右スティックの入力がない場合は、移動入力（WASD/左スティック）をフォールバックとして使用
            if (moveInput != Vector2.zero)
            {
                return moveInput;
            }

            // それでも入力がなければプレイヤーの上方向（2Dの前方）
            return transform.up;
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