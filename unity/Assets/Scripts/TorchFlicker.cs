using UnityEngine;

/// <summary>
/// 松明（たいまつ）の炎のゆらぎ。
/// Point Light の明るさと位置を Perlin ノイズで少しだけ揺らして、
/// 「火が生きている」感じを出す。松明のライトに付けるだけでOK。
/// </summary>
[RequireComponent(typeof(Light))]
public class TorchFlicker : MonoBehaviour
{
    [Header("ゆらぎの設定")]
    [Tooltip("明るさのゆらぎ幅（基準の明るさに対する割合。0.25 = ±25%）")]
    [SerializeField] private float intensityVariation = 0.25f;

    [Tooltip("ゆらぎの速さ（大きいほどパチパチする）")]
    [SerializeField] private float flickerSpeed = 8f;

    [Tooltip("光の位置のゆらぎ幅（メートル）")]
    [SerializeField] private float positionVariation = 0.02f;

    private Light torchLight;
    private float baseIntensity;      // 元の明るさ
    private Vector3 basePosition;     // 元の位置（ローカル座標）
    private float noiseSeed;          // 松明ごとにゆらぎをずらすための種

    private void Awake()
    {
        torchLight = GetComponent<Light>();
        baseIntensity = torchLight.intensity;
        basePosition = transform.localPosition;

        // 全ての松明が同じリズムで揺れると不自然なので、開始位置をランダムにずらす
        noiseSeed = Random.Range(0f, 100f);
    }

    private void Update()
    {
        float t = Time.time * flickerSpeed + noiseSeed;

        // Perlin ノイズは 0〜1 のなめらかなランダム。中心 0.5 を引いて -0.5〜0.5 にする
        float noise = Mathf.PerlinNoise(t, 0f) - 0.5f;
        torchLight.intensity = baseIntensity * (1f + noise * 2f * intensityVariation);

        // 光の位置もほんの少し揺らすと、壁への当たり方が生き生きする
        float nx = Mathf.PerlinNoise(t, 10f) - 0.5f;
        float ny = Mathf.PerlinNoise(t, 20f) - 0.5f;
        transform.localPosition = basePosition + new Vector3(nx, ny, 0f) * positionVariation;
    }
}
