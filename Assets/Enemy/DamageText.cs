using System.Collections;
using TMPro; // TextMeshPro を使用
using UnityEngine;

public class DamageText : MonoBehaviour
{
    [SerializeField] private TextMeshPro damageText;
    [SerializeField] private float moveSpeed = 1.0f; // 上昇スピード
    [SerializeField] private float fadeDuration = 0.8f; // 消えるまでの時間

    /// <summary>
    /// ダメージ数値をセットしてアニメーションを開始する
    /// </summary>
    public void Setup(int damageAmount)
    {
        if (damageText != null)
        {
            damageText.text = damageAmount.ToString();
        }

        StartCoroutine(FadeAndDestroyRoutine());
    }

    private IEnumerator FadeAndDestroyRoutine()
    {
        float timer = 0f;
        Color startColor = damageText.color;
        Vector3 startPosition = transform.position;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / fadeDuration;

            // 1. 上方向にゆっくり移動
            transform.position = startPosition + Vector3.up * (moveSpeed * progress);

            // 2. アルファ値を減らしてフェードアウト
            Color newColor = startColor;
            newColor.a = Mathf.Lerp(1f, 0f, progress);
            damageText.color = newColor;

            yield return null;
        }

        // 演出が終わったら削除（※オブジェクトプールを使う場合は非アクティブ化）
        Destroy(gameObject);
    }
}