using System.Collections;
using UnityEngine;

namespace Honjo
{
    [RequireComponent(typeof(Collider2D))]
    public class StaminaItem : MonoBehaviour
    {
        [Header("回復設定")]
        [SerializeField] private float recoveryAmount = 25f; // 回復するスタミナ量

        [Header("吸い寄せ設定")]
        [SerializeField] private float waitTime = 1.0f;       // 吸い寄せ開始までの待ち時間（秒）
        [SerializeField] private float moveSpeed = 15.0f;     // 吸い寄せ移動速度
        [SerializeField] private float accel = 20.0f;         // 吸い寄せの加速度

        private Transform playerTransform;
        private bool isTracking = false;
        private float currentSpeed;

        private Collider2D col;

        private void Awake()
        {
            col = GetComponent<Collider2D>();
            col.enabled = false;
        }

        private void Start()
        {
            // プレイヤーの検索（PlayerControllerが付いているオブジェクトを探す）
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                playerTransform = player.transform;
                StartCoroutine(StartTrackingRoutine());
            }
            else
            {
                // プレイヤーが見つからない場合は一定時間で破棄
                Destroy(gameObject, 5f);
            }
        }

        private IEnumerator StartTrackingRoutine()
        {
            // 指定時間（1秒）待機
            yield return new WaitForSeconds(waitTime);

            isTracking = true;
            col.enabled = true;
            currentSpeed = moveSpeed;
        }

        private void Update()
        {
            if (!isTracking || playerTransform == null) return;

            // プレイヤーに向かって加速度付きで移動
            currentSpeed += accel * Time.deltaTime;
            transform.position = Vector3.MoveTowards(
                transform.position,
                playerTransform.position,
                currentSpeed * Time.deltaTime
            );
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            // プレイヤーに触れたら回収処理
            if (collision.TryGetComponent<PlayerController>(out var player))
            {
                player.RestoreStamina(recoveryAmount);

                // TODO: ここで取得音（SE）やパーティクルエフェクトを再生するとさらに気持ちよくなります

                Destroy(gameObject);
            }
        }
    }
}