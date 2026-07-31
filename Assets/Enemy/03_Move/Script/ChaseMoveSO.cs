using UnityEngine;

[CreateAssetMenu(fileName = "ChaseMoveSO", menuName = "Enemy/Move Behaviors/Chase Move")]
public class ChaseMoveSO : MoveBehaviorSO
{
    public override EnemyMoveState Init(GameObject enemyObject)
    {
        // “G¶¬‚É1‰ñ‚¾‚¯ GetComponent ‚µ‚Ä State ‚É‹l‚ß‚Ä•Ô‚·
        return new EnemyMoveState
        {
            Rb = enemyObject.GetComponent<Rigidbody2D>()
        };
    }

    public override void ExecuteMove(EnemyMoveState state, Transform target, float speed)
    {
        if (target == null || state.Rb == null) return;

        Vector2 direction = ((Vector2)target.position - state.Rb.position).normalized;
        state.Rb.linearVelocity = direction * speed;

        if (direction.x != 0)
        {
            Vector3 scale = state.Rb.transform.localScale;
            scale.x = direction.x > 0 ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
            state.Rb.transform.localScale = scale;
        }
    }
}