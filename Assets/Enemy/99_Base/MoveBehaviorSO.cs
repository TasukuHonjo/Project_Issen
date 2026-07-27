using UnityEngine;

public abstract class MoveBehaviorSO : ScriptableObject
{
    // 初期化時に「その敵用のState」を作って返す
    public abstract EnemyMoveState Init(GameObject enemyObject);

    // 実行時はその State を受け取る
    public abstract void ExecuteMove(EnemyMoveState state, Transform target, float speed);
}