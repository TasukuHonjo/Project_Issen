using UnityEngine;

[CreateAssetMenu(fileName = "PlayerParameter", menuName = "Scriptable Objects/PlayerParameter")]
public class PlayerParameter : ScriptableObject
{
    [Header("基本パラメータ")]
    public int hp = 100;
    public int attack = 10;
    public int defence = 5;
    public int speed = 3;

    [Header("Rigidbody2Dの数値")]
    public float mass = 10;
    public float linearDamping = 3;
    [Header("移動の数値")]
    public float moveForce = 500;
    public float maxSpeed = 12.5f;
    [Header("ダッシュ設定")]
    public float dashForce = 1000f;         // ダッシュ時の瞬間的な力の強さ
    public float dashDuration = 0.3f;       // 移動入力を受け付けない時間（秒）
    public float dashLinearDamping = 7.5f;    // ★ダッシュ中の空気抵抗（値を小さくすると遠くまで滑る）
    public float dashStaminaCost = 10f;    // ダッシュ1回あたりのスタミナ消費量

    [Header("スタミナ設定")]
    public float maxStamina = 100f;         // 最大スタミナ
    public float staminaRecoveryRate = 15f; // 1秒あたりのスタミナ回復量（じわじわ回復）

    [Header("壁跳ね返り設定")]
    public LayerMask wallLayer;      // 壁のレイヤー
    public float playerRadius = 0.5f; // プレイヤーの当たり判定の半径
    [Range(0f, 1f)] public float bounciness = 0.8f; // 反発係数 (1.0 = 減速なしで跳ね返る, 0.5 = 勢い半減)
}
