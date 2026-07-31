using System.Collections.Generic;
using Honjo;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [SerializeField] PlayerController controller;
    private Collider2D attackCollider;

    // ★ 1回の攻撃で既にダメージを与えた対象を記録するHashSet
    private HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

    private void Awake()
    {
        attackCollider = GetComponent<Collider2D>();
        // 初期状態（非ダッシュ時）は判定をOFFにしておく
        SetAttackActive(false);
    }

    /// <summary>
    /// 攻撃判定のオン/オフを切り替える
    /// </summary>
    public void SetAttackActive(bool active)
    {
        if (attackCollider != null)
        {
            attackCollider.enabled = active;

            // ★ 攻撃判定がONになった瞬間（ダッシュ攻撃開始時）にヒット履歴をクリア
            if (active)
            {
                hitTargets.Clear();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // IDamageable を持っているコンポーネントなら何でもダメージを与える
        if (collision.TryGetComponent<IDamageable>(out var damageable))
        {
            // ★ すでにこの攻撃でダメージを与え済みの対象ならスキップ
            if (hitTargets.Contains(damageable)) return;

            // 未ヒットならリストに記録してダメージを与える
            hitTargets.Add(damageable);
            damageable.TakeDamage(controller.PlayerParameter.attack);
        }
    }
}