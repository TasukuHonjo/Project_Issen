using UnityEngine;
using UnityEngine.UI;

namespace Honjo
{
    [RequireComponent(typeof(CanvasGroup))] // 自動でCanvasGroupを追加
    public class DashIndicator : MonoBehaviour
    {
        [Header("参照設定")]
        [SerializeField] private Transform playerTransform; // 追従対象のプレイヤー
        [SerializeField] private Image indicatorImage;      // UI Image
        [SerializeField] private Camera mainCamera;         // メインカメラ
        [SerializeField] private CanvasGroup canvasGroup;    // フェード制御用

        [Header("パラメータ")]
        [SerializeField] private float distanceFromPlayer = 60f; // 画面上（ピクセル）でのプレイヤーからの距離
        [SerializeField] private float fadeSpeed = 15f;          // フェードイン/アウトの速さ

        private RectTransform rectTransform;
        private Vector2 currentDirection;
        private float targetAlpha = 0f; // 目標の透明度

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (indicatorImage == null) indicatorImage = GetComponent<Image>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (mainCamera == null) mainCamera = Camera.main;

            // 初期状態は完全に透明にしておく
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
        }

        /// <summary>
        /// PlayerControllerから呼び出し、方向情報を更新する
        /// </summary>
        public void UpdateIndicator(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.01f)
            {
                currentDirection = direction.normalized;
            }
        }

        /// <summary>
        /// フェードイン・フェードアウトの目標値を設定する
        /// </summary>
        public void SetVisible(bool visible)
        {
            targetAlpha = visible ? 1f : 0f;
        }

        /// <summary>
        /// 全ての物理演算・移動とカメラ追従が終わった後に位置と透明度を合わせる
        /// </summary>
        private void LateUpdate()
        {
            if (playerTransform == null || mainCamera == null || canvasGroup == null) return;

            // 1. アルファ値を滑らかに補間（フェードイン / フェードアウト）
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, Time.deltaTime * fadeSpeed);

            // 完全に透明で、かつ消える目標なら位置更新をスキップ（軽量化）
            if (canvasGroup.alpha <= 0.001f && targetAlpha == 0f)
            {
                return;
            }

            // 2. プレイヤーの現在の確定したワールド座標をスクリーン座標に変換
            Vector3 screenPos = mainCamera.WorldToScreenPoint(playerTransform.position);

            // 3. 位置の適用
            rectTransform.position = screenPos + (Vector3)(currentDirection * distanceFromPlayer);

            // 4. 回転の適用
            float angle = Mathf.Atan2(currentDirection.y, currentDirection.x) * Mathf.Rad2Deg;
            rectTransform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }
}