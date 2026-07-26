using UnityEngine;

namespace Honjo
{
    [RequireComponent(typeof(ParticleSystem))]
    public class AutoDisableParticle : MonoBehaviour
    {
        private ParticleSystem ps;

        private void Awake()
        {
            ps = GetComponent<ParticleSystem>();
        }

        private void OnEnable()
        {
            // SetActive(true) になった瞬間に確実に再生をリセット
            if (ps != null)
            {
                ps.Clear();
                ps.Play();
            }
        }

        private void Update()
        {
            // パーティクルが撒き終わり、画面から消え切ったら自動で非表示（プールに戻す）
            if (ps != null && !ps.IsAlive(true))
            {
                gameObject.SetActive(false);
            }
        }
    }
}