using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 本家準拠HUD：下部にスキルアイコン4つ＋ULTIMATE＋POTION、
/// HP（赤）／STA（緑）バー、レベル＋経験値バー。
/// 納刀チャージ＝ULTIMATEゲージ、攻撃クールタイム＝スキル1の暗転で表現。
/// </summary>
public class CooldownBar : MonoBehaviour
{
    private KatanaController katana;
    private Canvas canvas;
    private Image ultimateFill;
    private Image skillCooldownOverlay;
    private Image hpFill;
    private Image staFill;
    private Text levelText;
    private Image expFill;

    public static void Attach(KatanaController katana)
    {
        var go = new GameObject("CooldownBar");
        var bar = go.AddComponent<CooldownBar>();
        bar.katana = katana;
        bar.Build();
    }

    private Image MakeImage(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        var rect = img.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        return img;
    }

    private Text MakeText(Transform parent, string text, Vector2 pos, int fontSize, Color color)
    {
        var go = new GameObject("Text_" + text);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        var serif = Resources.Load<Font>("GameFont");
        t.font = serif != null ? serif : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text;
        t.fontSize = fontSize;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        var rect = t.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(160f, 30f);
        return t;
    }

    private void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rect = GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(560f, 150f);
        transform.localScale = Vector3.one * 0.0016f;

        // スキルアイコン4つ
        Color[] skillColors =
        {
            new Color(0.75f, 0.15f, 0.2f), new Color(0.2f, 0.45f, 0.9f),
            new Color(0.55f, 0.3f, 0.85f), new Color(0.9f, 0.6f, 0.2f),
        };
        string[] skillKeys = { "X", "Y", "B", "A" };
        for (int i = 0; i < 4; i++)
        {
            float x = -168f + i * 72f;
            MakeImage(transform, "SkillFrame" + i, new Vector2(x, 18f), new Vector2(64f, 64f),
                new Color(0.05f, 0.05f, 0.08f, 0.85f));
            MakeImage(transform, "SkillIcon" + i, new Vector2(x, 18f), new Vector2(56f, 56f),
                skillColors[i]);
            MakeText(transform, skillKeys[i], new Vector2(x, 58f), 22, Color.white);
            if (i == 0)
            {
                skillCooldownOverlay = MakeImage(transform, "SkillCooldown",
                    new Vector2(x, 18f), new Vector2(56f, 56f), new Color(0f, 0f, 0f, 0.65f));
            }
        }

        // ULTIMATE
        MakeImage(transform, "UltFrame", new Vector2(120f, 18f), new Vector2(64f, 64f),
            new Color(0.05f, 0.05f, 0.08f, 0.85f));
        MakeImage(transform, "UltBg", new Vector2(120f, 18f), new Vector2(56f, 56f),
            new Color(0.1f, 0.15f, 0.35f));
        ultimateFill = MakeImage(transform, "UltFill", new Vector2(-96f, -10f),
            new Vector2(56f, 0f), new Color(0.35f, 0.65f, 1f, 0.95f));
        var ultRect = ultimateFill.GetComponent<RectTransform>();
        ultRect.pivot = new Vector2(0.5f, 0f);
        MakeText(transform, "ULTIMATE", new Vector2(120f, 58f), 18, new Color(0.7f, 0.85f, 1f));

        // POTION
        MakeImage(transform, "PotionFrame", new Vector2(192f, 18f), new Vector2(64f, 64f),
            new Color(0.05f, 0.05f, 0.08f, 0.85f));
        MakeImage(transform, "PotionIcon", new Vector2(192f, 18f), new Vector2(56f, 56f),
            new Color(0.85f, 0.25f, 0.35f));
        MakeText(transform, "POTION", new Vector2(192f, 58f), 18, Color.white);

        // レベル＋経験値
        levelText = MakeText(transform, "Lv.1", new Vector2(-240f, -28f), 24, new Color(1f, 0.85f, 0.25f));
        MakeImage(transform, "ExpBg", new Vector2(0f, -28f), new Vector2(420f, 10f),
            new Color(0f, 0f, 0f, 0.6f));
        expFill = MakeImage(transform, "ExpFill", new Vector2(-80f, -28f), new Vector2(260f, 8f),
            new Color(1f, 0.85f, 0.25f));

        // HP / STA
        MakeImage(transform, "HpBg", new Vector2(0f, -48f), new Vector2(520f, 16f),
            new Color(0f, 0f, 0f, 0.65f));
        hpFill = MakeImage(transform, "HpFill", new Vector2(-130f, -48f), new Vector2(260f, 13f),
            new Color(0.25f, 0.8f, 0.35f));
        staFill = MakeImage(transform, "StaFill", new Vector2(130f, -48f), new Vector2(260f, 13f),
            new Color(0.85f, 0.15f, 0.2f));
        MakeText(transform, "HP", new Vector2(-130f, -48f), 18, Color.white);
        MakeText(transform, "STA 100", new Vector2(130f, -48f), 18, Color.white);
    }

    private void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null || katana == null) return;
        Transform camT = cam.transform;
        transform.position = camT.position + camT.forward * 0.95f + camT.up * -0.52f;
        transform.rotation = camT.rotation;
        canvas.enabled = true;

        // ULTIMATE＝納刀チャージ
        float ult = katana.IsSheathed ? katana.SheathCharge : 0f;
        if (ultimateFill != null)
            ultimateFill.rectTransform.sizeDelta = new Vector2(56f, 56f * ult);

        var stats = PlayerStats.Instance;
        if (stats != null)
        {
            if (hpFill != null)
                hpFill.rectTransform.sizeDelta = new Vector2(260f * stats.Hp / stats.MaxHp, 13f);
            if (staFill != null)
                staFill.rectTransform.sizeDelta = new Vector2(260f * stats.Stamina / stats.MaxStamina, 13f);
        }

        // スキル1クールタイム暗転
        if (skillCooldownOverlay != null)
        {
            float charge = katana.AttackCharge;
            float h = katana.IsHeld ? 56f * (1f - charge) : 0f;
            var r = skillCooldownOverlay.rectTransform;
            r.pivot = new Vector2(0.5f, 0f);
            r.anchoredPosition = new Vector2(-168f, -10f);
            r.sizeDelta = new Vector2(56f, h);
        }
    }
}
