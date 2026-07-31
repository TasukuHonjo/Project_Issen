using UnityEngine;

[CreateAssetMenu(fileName = "EnemyDataSO", menuName = "Scriptable Objects/EnemyDataSO")]
public class EnemyDataSO : ScriptableObject
{
    [Header("基本ステータス")]
    public string enemyName = "新エネミー";
    public int hp = 100;
    public int attack = 10;
    public int defense = 5;
    public float speed = 3.5f;
}
