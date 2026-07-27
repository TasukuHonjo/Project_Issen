using UnityEngine;

[CreateAssetMenu(fileName = "CircleMoveSO", menuName = "Enemy/Move Behaviors/Circle Move")]
public class CircleMoveSO : MoveBehaviorSO
{
    [Header("周回設定")]
    [Tooltip("ターゲットからの目標距離")]
    [SerializeField] private float radius = 3.0f;

    [Tooltip("時計回りにするかどうか")]
    [SerializeField] private bool clockwise = true;

    public override EnemyMoveState Init(GameObject enemyObject)
    {
        // 敵生成時に1回だけ GetComponent して State に詰めて返す
        return new EnemyMoveState
        {
            Rb = enemyObject.GetComponent<Rigidbody2D>()
        };
    }

    public override void ExecuteMove(EnemyMoveState state, Transform target, float speed)
    {
        if (target == null || state.Rb == null) return;

        // 1. ターゲットへのベクトルと現在の距離を計算
        Vector2 enemyPos = state.Rb.position;
        Vector2 targetPos = target.position;
        Vector2 toTarget = targetPos - enemyPos;
        float currentDistance = toTarget.magnitude;

        if (currentDistance <= 0.001f) return; // ゼロ除算防止

        // 2. 円周方向（接線方向）の単位ベクトルを計算
        // Vector2(x, y) の垂直ベクトルは (-y, x) または (y, -x)
        Vector2 tangent = clockwise
            ? new Vector2(toTarget.y, -toTarget.x).normalized
            : new Vector2(-toTarget.y, toTarget.x).normalized;

        // 3. 設定した半径（radius）に近づく/離れるための補正ベクトルを計算
        // 目標距離より遠ければ引き寄せ、近ければ離れる方向力を足す
        Vector2 radialDirection = (currentDistance - radius) * toTarget.normalized;

        // 4. 接線移動と距離補正を合成して最終的な移動方向を算出
        Vector2 moveDirection = (tangent + radialDirection * 0.5f).normalized;

        // 5. Rigidbody2D で速度を適用 (Unity 6 API)
        state.Rb.linearVelocity = moveDirection * speed;

        // 6. 2D向き変更（スプライトの左右反転）
        if (moveDirection.x != 0)
        {
            Vector3 scale = state.Rb.transform.localScale;
            scale.x = moveDirection.x > 0 ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
            state.Rb.transform.localScale = scale;
        }
    }
}