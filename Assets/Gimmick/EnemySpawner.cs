using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Honjo
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("スポーン設定")]
        [SerializeField] private List<EnemyBase> enemyPrefabs = new List<EnemyBase>(); // スポーンさせる敵プレハブ
        [SerializeField] private int maxTotalSpawns = 10; // ★ このスポナーから出現する合計の上限数
        [SerializeField] private float respawnDelay = 2.0f; // 倒されてから再スポーンするまでの時間（秒）

        private int currentSpawnCount = 0; // これまでに生成した敵の数

        private void Start()
        {
            // ゲーム開始時に1体目をスポーン
            SpawnEnemy();
        }

        /// <summary>
        /// 敵を1体生成し、死亡監視を開始する
        /// </summary>
        private void SpawnEnemy()
        {
            if (enemyPrefabs == null || enemyPrefabs.Count == 0)
            {
                Debug.LogWarning("EnemySpawner: 敵プレハブが設定されていません！");
                return;
            }

            // ランダムに敵プレハブを選択してスポナーの位置に生成
            EnemyBase selectedPrefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Count)];
            EnemyBase spawnedEnemy = Instantiate(selectedPrefab, transform.position, Quaternion.identity);

            // 生成カウントを増やす
            currentSpawnCount++;

            // 敵が倒されるのを監視
            StartCoroutine(MonitorAndRespawnRoutine(spawnedEnemy));
        }

        /// <summary>
        /// 敵が Destroy されるのを待ち、上限に達していなければ再スポーン、出し切っていたらスポナーを削除
        /// </summary>
        private IEnumerator MonitorAndRespawnRoutine(EnemyBase enemy)
        {
            // 敵が Destroy されて null になるまで待機
            while (enemy != null)
            {
                yield return null;
            }

            // ★ 出し切っているかチェック
            if (currentSpawnCount >= maxTotalSpawns)
            {
                // 指定数を出し切り、最後の1体も倒されたのでスポナー自身を破棄して終了
                Destroy(gameObject);
                yield break;
            }

            // 指定した秒数だけ待機
            yield return new WaitForSeconds(respawnDelay);

            // 次の敵を再スポーン
            SpawnEnemy();
        }

        // シーンビューでスポナーの位置を分かりやすく表示（赤丸）
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
        }
    }
}