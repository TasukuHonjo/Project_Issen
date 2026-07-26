using UnityEngine;
using UnityEngine.UI;

namespace Honjo
{
    [RequireComponent(typeof(CanvasGroup))]
    public class StaminaBarUI : MonoBehaviour
    {
        [Header("参照設定")]
        [SerializeField] private Transform playerTransform; // 追従対象のプレイヤー
        [SerializeField] private Slider staminaSlider;     // スタミナバーのSlider
        [SerializeField] private Image fillImage;          // ゲージの色が変わるバー部分(Image)
        [SerializeField] private Camera mainCamera;         // メインカメラ
        [SerializeField] private CanvasGroup canvasGroup;   // フェード制御用

        [Header("カラー設定")]
        [SerializeField] private Color normalColor = new Color(0.2f, 0.8f, 1f, 1f);  // 通常時（水色など）
        [SerializeField] private Color insufficientColor = new Color(1f, 0.3f, 0.3f, 1f); // スタミナ不足時（赤色など）
        [SerializeField] private float colorChangeSpeed = 10f; // 色切り替えの補間スピード

        [Header("パラメータ")]
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, -0.8f, 0f);
        [SerializeField] private float fadeInDuration = 0.15f;
        [SerializeField] private float fadeOutDuration = 0.4f;

        private RectTransform rectTransform;
        private float targetAlpha = 0f;
        private Color targetColor;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (staminaSlider == null) staminaSlider = GetComponent<Slider>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (mainCamera == null) mainCamera = Camera.main;

            // Fill Image が未割り当ての場合、Slider から自動取得を試みる
            if (fillImage == null && staminaSlider != null && staminaSlider.fillRect != null)
            {
                fillImage = staminaSlider.fillRect.GetComponent<Image>();
            }

            targetColor = normalColor;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
        }

        /// <summary>
        /// スタミナ値と「発動可能かどうか」を受け取って更新
        /// </summary>
        public void UpdateStamina(float currentStamina, float maxStamina, bool hasEnoughStamina)
        {
            if (staminaSlider != null)
            {
                staminaSlider.maxValue = maxStamina;
                staminaSlider.value = currentStamina;
            }

            // スタミナが足りているかで目標の色を切り替え
            targetColor = hasEnoughStamina ? normalColor : insufficientColor;
        }

        public void SetVisible(bool visible)
        {
            targetAlpha = visible ? 1f : 0f;
        }

        private void LateUpdate()
        {
            // 1. ゲージの色の補間処理
            if (fillImage != null)
            {
                fillImage.color = Color.Lerp(fillImage.color, targetColor, Time.deltaTime * colorChangeSpeed);
            }

            if (canvasGroup == null) return;

            // 2. アルファ値の補間処理（フェード）
            float fadeSpeed = (targetAlpha > canvasGroup.alpha)
                ? (1f / fadeInDuration)
                : (1f / fadeOutDuration);

            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * Time.deltaTime);

            if (canvasGroup.alpha <= 0.001f && targetAlpha == 0f)
            {
                return;
            }

            // 3. プレイヤー追従座標の更新
            if (playerTransform != null && mainCamera != null)
            {
                Vector3 targetWorldPos = playerTransform.position + worldOffset;
                Vector3 screenPos = mainCamera.WorldToScreenPoint(targetWorldPos);
                rectTransform.position = screenPos;
            }
        }
    }
}