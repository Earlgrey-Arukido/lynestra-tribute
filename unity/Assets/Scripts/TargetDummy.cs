using System.Collections;
using UnityEngine;

/// <summary>
/// 稽古用の的（ダミー）。
/// 刀で斬られるとダメージを受けて白く光り、斬られた方向へぐらつく。
/// HP が 0 になると倒れて、しばらくすると復活する。
/// ダメージ量は Console（デバッグログ）に表示される。
/// </summary>
public class TargetDummy : MonoBehaviour
{
    [Header("体力")]
    [Tooltip("最大HP")]
    [SerializeField] private float maxHp = 100f;

    [Tooltip("倒れてから復活するまでの秒数")]
    [SerializeField] private float respawnDelay = 2.5f;

    [Tooltip("連続ヒット防止の無敵時間（秒）。1回の振りで何度も当たらないようにする")]
    [SerializeField] private float invulnerableTime = 0.12f;

    private float hp;
    private bool isDown;               // 倒れている最中か
    private float invulnerableUntil;   // この時刻まで無敵

    // ヒット時の白フラッシュ用
    private Renderer[] renderers;
    private Color[] originalColors;
    private Coroutine flashCoroutine;

    // ぐらつき（バネ運動）用
    private Quaternion baseRotation;
    private Vector3 wobbleAxis = Vector3.right;
    private float wobbleAmount;        // 現在の傾き（度）
    private float wobbleVelocity;      // 傾きの変化速度

    private Collider[] colliders;

    private void Awake()
    {
        hp = maxHp;
        baseRotation = transform.rotation;

        // マテリアルを複製する。これをしないと、1体が白く光ると
        // 同じマテリアルを使う全ダミーが一緒に光ってしまう
        renderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].material = new Material(renderers[i].sharedMaterial);
            originalColors[i] = renderers[i].material.color;
        }

        colliders = GetComponentsInChildren<Collider>();
    }

    /// <summary>
    /// 刀から呼ばれるダメージ処理。
    /// damage: ダメージ量 / hitPoint: 当たった位置 / hitDirection: 斬った方向
    /// </summary>
    public void TakeDamage(float damage, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (isDown) return;
        if (Time.time < invulnerableUntil) return;
        invulnerableUntil = Time.time + invulnerableTime;

        hp -= damage;
        Debug.Log($"[TargetDummy] {name} に {damage:F0} ダメージ（残りHP {Mathf.Max(hp, 0f):F0} / {maxHp:F0}）");

        // 斬られた方向へぐらつく（水平方向だけ使う）
        Vector3 flatDir = hitDirection;
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude > 0.001f)
        {
            // 「上方向 × 斬った方向」= 倒れる回転軸
            wobbleAxis = Vector3.Cross(Vector3.up, flatDir.normalized);
            wobbleVelocity += Mathf.Clamp(damage * 0.6f, 4f, 40f);
        }

        // 白く光らせる
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(Flash());

        if (hp <= 0f)
        {
            StartCoroutine(DieAndRespawn());
        }
    }

    private void Update()
    {
        // バネのように揺れて戻る簡易シミュレーション
        // spring: 元に戻ろうとする力 / damping: 揺れを止めようとする力
        float spring = -wobbleAmount * 60f;
        float damping = -wobbleVelocity * 4f;
        wobbleVelocity += (spring + damping) * Time.deltaTime;
        wobbleAmount += wobbleVelocity * Time.deltaTime;

        if (!isDown)
        {
            transform.rotation = Quaternion.AngleAxis(wobbleAmount, wobbleAxis) * baseRotation;
        }
    }

    /// <summary>一瞬だけ白く光らせる</summary>
    private IEnumerator Flash()
    {
        SetAllColors(Color.white);
        yield return new WaitForSeconds(0.07f);
        RestoreColors();
        flashCoroutine = null;
    }

    private void SetAllColors(Color color)
    {
        foreach (Renderer r in renderers)
        {
            r.material.color = color;
        }
    }

    private void RestoreColors()
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].material.color = originalColors[i];
        }
    }

    /// <summary>倒れて、しばらくしたら復活する</summary>
    private IEnumerator DieAndRespawn()
    {
        isDown = true;
        Debug.Log($"[TargetDummy] {name} を倒した！ {respawnDelay:F1} 秒後に復活します");

        // 当たり判定を消して、倒れている間は斬れないようにする
        foreach (Collider c in colliders) c.enabled = false;

        // 後ろへ倒れるアニメーション（0.4秒）
        Quaternion startRot = transform.rotation;
        Quaternion fallRot = Quaternion.AngleAxis(-80f, transform.right) * baseRotation;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.4f;
            transform.rotation = Quaternion.Slerp(startRot, fallRot, Mathf.Clamp01(t));
            yield return null;
        }

        yield return new WaitForSeconds(respawnDelay);

        // 復活：HP・姿勢・当たり判定を元に戻す
        hp = maxHp;
        wobbleAmount = 0f;
        wobbleVelocity = 0f;
        transform.rotation = baseRotation;
        RestoreColors();
        foreach (Collider c in colliders) c.enabled = true;
        isDown = false;
        Debug.Log($"[TargetDummy] {name} が復活しました");
    }
}
