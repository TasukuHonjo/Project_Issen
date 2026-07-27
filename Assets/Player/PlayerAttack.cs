using Honjo;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [SerializeField] PlayerController controller;
    private Collider2D attackCollider;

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
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // IDamageable を持っているコンポーネントなら何でもダメージを与える
        if (collision.TryGetComponent<IDamageable>(out var damageable))
        {
            damageable.TakeDamage(controller.PlayerParameter.attack);
        }
    }
}