using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Honjo
{
    public class EffectPool : MonoBehaviour
    {
        [SerializeField] private GameObject effectPrefab;
        [SerializeField] private int poolSize = 10;

        private List<GameObject> pool = new List<GameObject>();

        private void Awake()
        {
            if (effectPrefab == null) return;

            // ゲーム開始時にあらかじめ裏で生成して隠しておく
            for (int i = 0; i < poolSize; i++)
            {
                GameObject obj = Instantiate(effectPrefab, transform);
                obj.SetActive(false);
                pool.Add(obj);
            }
        }

        /// <summary>
        /// プールから非アクティブなエフェクトを探して再生する
        /// </summary>
        public void PlayEffect(Vector3 position, Quaternion rotation)
        {
            GameObject effect = GetPooledObject();
            if (effect != null)
            {
                effect.transform.position = position;
                effect.transform.rotation = rotation;
                effect.SetActive(true); // OnEnable が発火して自動再生される
            }
        }

        private GameObject GetPooledObject()
        {
            // 現在使われていない（非表示の）ものを探して渡す
            foreach (var obj in pool)
            {
                if (!obj.activeInHierarchy)
                {
                    return obj;
                }
            }

            // 万が一全部使用中の場合は一番古いものを再利用
            if (pool.Count > 0)
            {
                return pool[0];
            }

            return null;
        }
    }
}