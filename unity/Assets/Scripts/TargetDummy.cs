using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 稽古用の的（ダミー）。
/// 刀で斬られるとダメージを受けて白く光り、斬られた方向へぐらつく。
/// HP が 0 になると倒れて、しばらくすると復活する。
/// ダメージ量は Console（デバッグログ）に表示される。
/// </summary>
public class TargetDummy : MonoBehaviour
{
    public float HpRatio => Mathf.Clamp01(hp / maxHp);
    public bool IsDown => isDown;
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

    // HPバーとダメージ表示
    private Canvas hpCanvas;
    private Image hpFill;
    private Text damageText;
    private float damageTextUntil;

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
        BuildHpBar();
    }

    /// <summary>頭上にHPバーとダメージ数字のキャンバスを作る</summary>
    private void BuildHpBar()
    {
        var canvasObj = new GameObject("HpBar");
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 2.15f, 0f);
        hpCanvas = canvasObj.AddComponent<Canvas>();
        hpCanvas.renderMode = RenderMode.WorldSpace;
        hpCanvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1.2f, 0.45f);
        canvasObj.transform.localScale = Vector3.one * 0.01f;
        // サイズ調整：1.2m x 0.45m 相当になるよう RectTransform を大きく取る
        hpCanvas.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 45f);

        // 背景（黒）
        var bg = new GameObject("Bg");
        bg.transform.SetParent(canvasObj.transform, false);
        var bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0.65f);
        var bgRect = bg.GetComponent<RectTransform>();
        bgRect.sizeDelta = new Vector2(110f, 14f);
        bgRect.anchoredPosition = new Vector2(0f, -12f);

        // HPバー本体（深紅）
        var fill = new GameObject("Fill");
        fill.transform.SetParent(bg.transform, false);
        hpFill = fill.AddComponent<Image>();
        hpFill.color = new Color(0.85f, 0.12f, 0.2f, 0.95f);
        var fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0.5f);
        fillRect.anchorMax = new Vector2(0f, 0.5f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.sizeDelta = new Vector2(106f, 10f);
        fillRect.anchoredPosition = new Vector2(2f, 0f);

        // ダメージ数字
        var textObj = new GameObject("DamageText");
        textObj.transform.SetParent(canvasObj.transform, false);
        damageText = textObj.AddComponent<Text>();
        damageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        damageText.fontSize = 28;
        damageText.fontStyle = FontStyle.Bold;
        damageText.alignment = TextAnchor.MiddleCenter;
        damageText.color = new Color(1f, 0.85f, 0.3f);
        var textRect = textObj.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(120f, 34f);
        textRect.anchoredPosition = new Vector2(0f, 12f);
        damageText.text = "";
    }

    private void RefreshHpBar()
    {
        if (hpFill != null)
        {
            float ratio = Mathf.Clamp01(hp / maxHp);
            hpFill.rectTransform.sizeDelta = new Vector2(106f * ratio, 10f);
        }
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
        RefreshHpBar();
        AudioManager.PlayHit();
        if (damageText != null)
        {
            damageText.text = damage.ToString("F0");
            damageTextUntil = Time.time + 0.9f;
        }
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
        // HPバーを常にプレイヤーの方へ向ける
        if (hpCanvas != null && Camera.main != null)
        {
            Vector3 toCam = hpCanvas.transform.position - Camera.main.transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.001f)
                hpCanvas.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
        }
        if (damageText != null && damageText.text != "" && Time.time > damageTextUntil)
        {
            damageText.text = "";
        }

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
        RefreshHpBar();
        wobbleAmount = 0f;
        wobbleVelocity = 0f;
        transform.rotation = baseRotation;
        RestoreColors();
        foreach (Collider c in colliders) c.enabled = true;
        isDown = false;
        Debug.Log($"[TargetDummy] {name} が復活しました");
    }
}
