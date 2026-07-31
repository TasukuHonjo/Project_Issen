using System.Collections;
using Unity.Cinemachine; // Unity 6 (Cinemachine v3) の場合。旧バージョンの場合は using Cinemachine;
using UnityEngine;

namespace Honjo
{
    public class HitFeedbackManager : MonoBehaviour
    {
        public static HitFeedbackManager Instance { get; private set; }

        [Header("Cinemachine 設定")]
        [SerializeField] private CinemachineCamera virtualCamera; // Unity 6のCinemachineCamera（旧: CinemachineVirtualCamera）
        private CinemachineBasicMultiChannelPerlin impulseNoise;

        private bool isHitStopping = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            if (virtualCamera != null)
            {
                // ノイズコンポーネントの取得
                impulseNoise = virtualCamera.GetComponent<CinemachineBasicMultiChannelPerlin>();
            }

        }

        /// <summary>
        /// ヒット演出（ストップ＋カメラシェイク）を一括実行
        /// </summary>
        public void PlayHitFeedback(float stopDuration = 0, float shakeIntensity = 2.0f, float shakeDuration = 0.15f)
        {
            // ヒットストップの実行
            StartCoroutine(HitStopRoutine(stopDuration));

            // カメラシェイクの実行
            StartCoroutine(ShakeCameraRoutine(shakeIntensity, shakeDuration));
        }

        // --- ヒットストップ処理 ---
        private IEnumerator HitStopRoutine(float duration)
        {
            if (isHitStopping) yield break;
            isHitStopping = true;

            // 時間の流れをストップ（完全停止させるか、超スローにする）
            Time.timeScale = 0f;

            // Time.timeScale が 0 の間も時間を計測するため WaitForSecondsRealtime を使用
            yield return new WaitForSecondsRealtime(duration);

            Time.timeScale = 1.0f;
            isHitStopping = false;
        }

        // --- カメラシェイク処理 ---
        private IEnumerator ShakeCameraRoutine(float intensity, float duration)
        {
            if (impulseNoise == null) yield break;
            // 振幅（強さ）と周波数（速さ）を設定
            impulseNoise.AmplitudeGain = intensity;
            impulseNoise.FrequencyGain = 2.0f; // ★ここを設定しないと揺れません

            // HitStop 中もカウントが進むように Realtime を使用
            yield return new WaitForSecondsRealtime(duration);

            // 揺れをリセット
            impulseNoise.AmplitudeGain = 0f;
            impulseNoise.FrequencyGain = 0f;
        }
    }
}