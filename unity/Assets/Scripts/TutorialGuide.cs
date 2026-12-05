using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

/// <summary>
/// チュートリアル案内役「オルタナ」。ゼルダのナビィみたいな光る妖精が
/// そばを飛びながら、操作を順番に教えてくれる。
/// 全部終わるとロビーへのポータルが開く。
/// </summary>
public class TutorialGuide : MonoBehaviour
{
    private KatanaController katana;
    private TargetDummy[] dummies;
    private Transform navi;
    private Text dialogueText;
    private Canvas dialogueCanvas;
    private float dialogueHideTimer;
    private int step;
    private Vector3 startPosition;
    private bool startRecorded;
    private GameObject portal;
    private bool inLobby;

    private bool english;
    private int selectPhase; // 0=言語選択 1=ターン選択 2=チュートリアル
    private bool leftGripWas;
    private bool rightGripWas;

    private static readonly string[] LinesEn =
    {
        "Hi! I'm ALTERNA, your guide in this world! First, walk around with the left pad",
        "Nice! The right pad turns you left and right. Next, grab the katana on the pedestal with the grip button near its handle",
        "Got it! Now slash a training dummy. Faster swings deal more damage",
        "Great! Next, bring the katana near the sheath on your left hip and release the grip to sheathe it",
        "Sheathed! Wait 3 seconds for the blue bar to fill. That's the iaido charge",
        "Charge complete! Draw the katana and hit a dummy within 3 seconds for an iaido slash!",
        "Perfect! Tutorial complete. Head through the portal to the lobby!",
    };

    private static readonly string[] Lines =
    {
        "やっほー！あたしはオルタナ、この世界の案内役だよ！まずは左手のパッドで歩いてみて",
        "いいね！右手のパッドの左右で向きも変えられるよ。次は台の上の刀を、柄の近くでグリップを握って掴んでみて",
        "持てたね！そのまま的を斬ってみて。速く振るほどダメージが上がるよ",
        "やるじゃん！次は刀を左腰の鞘の近くに持っていって、グリップを離して納刀してみて",
        "納刀できたね。青いバーが満タンになるまで3秒待ってみて、それが抜刀斬りのチャージだよ",
        "チャージ完了！刀を抜いて、3秒以内に的に当ててみて。抜刀斬りが決まるはず！",
        "完璧！チュートリアルはおしまい。奥に開いたポータルからロビーに行こう！",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("TutorialGuide");
        go.AddComponent<TutorialGuide>();
    }

    private void Start()
    {
        katana = FindObjectOfType<KatanaController>();
        dummies = FindObjectsOfType<TargetDummy>();
        CreateNavi();
        CreateDialogue();
        BuildLobby();
        ShowLanguageSelect();
    }

    private void CreateNavi()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "AlternaNavi";
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = Vector3.one * 0.09f;
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.75f, 0.9f, 1f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(0.5f, 0.75f, 1f) * 1.6f);
        go.GetComponent<Renderer>().material = mat;

        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.6f, 0.8f, 1f);
        light.range = 2.5f;
        light.intensity = 0.9f;

        // 羽（半透明の板2枚）
        for (int i = 0; i < 2; i++)
        {
            var wing = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wing.name = "Wing";
            Destroy(wing.GetComponent<Collider>());
            wing.transform.SetParent(go.transform, false);
            wing.transform.localPosition = new Vector3(i == 0 ? -0.9f : 0.9f, 0.25f, -0.2f);
            wing.transform.localScale = new Vector3(1.6f, 0.7f, 1f);
            wing.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 35f : -35f, i == 0 ? 25f : -25f);
            var wingMat = new Material(Shader.Find("Sprites/Default"));
            wingMat.color = new Color(0.8f, 0.92f, 1f, 0.45f);
            wing.GetComponent<Renderer>().material = wingMat;
        }
        navi = go.transform;
    }

    private void CreateDialogue()
    {
        var go = new GameObject("NaviDialogue");
        dialogueCanvas = go.AddComponent<Canvas>();
        dialogueCanvas.renderMode = RenderMode.WorldSpace;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 150f);
        go.transform.localScale = Vector3.one * 0.0016f;

        var bg = new GameObject("Bg");
        bg.transform.SetParent(go.transform, false);
        var bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0.02f, 0.04f, 0.1f, 0.72f);
        bg.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 150f);

        var textObj = new GameObject("Text");
        textObj.transform.SetParent(go.transform, false);
        dialogueText = textObj.AddComponent<Text>();
        dialogueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        dialogueText.fontSize = 27;
        dialogueText.alignment = TextAnchor.MiddleLeft;
        dialogueText.color = new Color(0.92f, 0.97f, 1f);
        var rect = textObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(680f, 134f);
        dialogueText.horizontalOverflow = HorizontalWrapMode.Wrap;
        dialogueText.verticalOverflow = VerticalWrapMode.Truncate;
        dialogueText.text = "";
    }

    private void SetLine(int index)
    {
        step = index;
        if (dialogueText != null && index < Lines.Length)
            dialogueText.text = english
                ? "ALTERNA: " + LinesEn[index]
                : "オルタナ「" + Lines[index] + "」";
        ShowDialogue();
        if (index == Lines.Length - 1) OpenPortal();
    }

    private void ShowDialogue()
    {
        if (dialogueCanvas != null) dialogueCanvas.enabled = true;
        dialogueHideTimer = 3f;
    }

    private void ShowLanguageSelect()
    {
        selectPhase = 0;
        if (dialogueText != null)
            dialogueText.text = "言語 / Language\n左グリップ：日本語　右グリップ：English";
        ShowDialogue();
        dialogueHideTimer = 999f;
    }

    private void ShowTurnSelect()
    {
        selectPhase = 1;
        ShowDialogue();
        if (dialogueText != null)
            dialogueText.text = english
                ? "Turn style\nLeft grip: Smooth turn　Right grip: Snap turn"
                : "ターンの種類\n左グリップ：スムースターン　右グリップ：スナップターン";
    }

    private static bool GripPressed(XRNode node)
    {
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        return device.isValid
            && device.TryGetFeatureValue(CommonUsages.gripButton, out bool g) && g;
    }

    private void UpdateSelection()
    {
        bool left = GripPressed(XRNode.LeftHand);
        bool right = GripPressed(XRNode.RightHand);
        bool leftDown = left && !leftGripWas;
        bool rightDown = right && !rightGripWas;
        leftGripWas = left;
        rightGripWas = right;

        if (selectPhase == 0)
        {
            if (leftDown) { english = false; ShowTurnSelect(); }
            else if (rightDown) { english = true; ShowTurnSelect(); }
        }
        else if (selectPhase == 1)
        {
            var loco = FindObjectOfType<Locomotion>();
            if (leftDown)
            {
                if (loco != null) loco.snapTurn = false;
                selectPhase = 2;
                SetLine(0);
            }
            else if (rightDown)
            {
                if (loco != null) loco.snapTurn = true;
                selectPhase = 2;
                SetLine(0);
            }
        }
    }

    private void Update()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Transform camT = cam.transform;

        // オルタナは視界の右前をふわふわ飛ぶ
        float bob = Mathf.Sin(Time.time * 2.2f) * 0.05f;
        Vector3 target = camT.position + camT.forward * 0.85f
            + camT.right * 0.42f + camT.up * (0.12f + bob);
        navi.position = Vector3.Lerp(navi.position, target, Time.deltaTime * 4f);

        // セリフは視界の下
        if (dialogueHideTimer > 0f)
        {
            dialogueHideTimer -= Time.deltaTime;
            if (dialogueHideTimer <= 0f && dialogueCanvas != null)
                dialogueCanvas.enabled = false;
        }
        dialogueCanvas.transform.position = camT.position + camT.forward * 1.15f + camT.up * -0.3f;
        dialogueCanvas.transform.rotation = camT.rotation;

        if (selectPhase < 2)
        {
            UpdateSelection();
            return;
        }
        if (inLobby) return;
        if (!startRecorded)
        {
            startPosition = camT.position;
            startRecorded = true;
        }

        switch (step)
        {
            case 0:
                Vector3 flat = camT.position - startPosition;
                flat.y = 0f;
                if (flat.magnitude > 1.5f) SetLine(1);
                break;
            case 1:
                if (katana != null && katana.IsHeld) SetLine(2);
                break;
            case 2:
                foreach (var d in dummies)
                    if (d != null && d.HpRatio < 1f) { SetLine(3); break; }
                break;
            case 3:
                if (katana != null && katana.IsSheathed) SetLine(4);
                break;
            case 4:
                if (katana != null && katana.SheathCharge >= 1f) SetLine(5);
                break;
            case 5:
                if (katana != null && katana.IaidoHitCount > 0) SetLine(6);
                break;
            case 6:
                if (portal != null
                    && Vector3.Distance(camT.position, portal.transform.position) < 1.4f)
                {
                    EnterLobby(camT);
                }
                break;
        }
    }

    private void OpenPortal()
    {
        portal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        portal.name = "LobbyPortal";
        Destroy(portal.GetComponent<Collider>());
        portal.transform.position = new Vector3(0f, 1.6f, 14f);
        portal.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        portal.transform.localScale = new Vector3(2.2f, 0.08f, 2.2f);
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = new Color(0.45f, 0.75f, 1f, 0.55f);
        portal.GetComponent<Renderer>().material = mat;
        var light = portal.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.5f, 0.75f, 1f);
        light.range = 6f;
        light.intensity = 1.2f;
    }

    private void EnterLobby(Transform camT)
    {
        inLobby = true;
        AudioManager.SetLobbyBgm(true);
        var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
        if (origin != null)
        {
            Vector3 offset = new Vector3(0f, 0f, 60f) - camT.position;
            offset.y = 0f;
            origin.transform.position += offset;
        }
        ShowDialogue();
        if (dialogueText != null)
            dialogueText.text = english
                ? "ALTERNA: This is the lobby! The dungeon is still in preparation, so take your time"
                : "オルタナ「ここがロビーだよ！ダンジョンはまだ準備中だけど、ゆっくりしていってね」";
    }

    /// <summary>ロビー＝本家準拠の中庭プラザ（z=60）</summary>
    private void BuildLobby()
    {
        var root = new GameObject("Lobby");
        root.transform.position = new Vector3(0f, 0f, 60f);
        Transform R = root.transform;

        Material sand = MakeMat(new Color(0.62f, 0.5f, 0.36f)); sand.name = "Stone";
        Material sandDark = MakeMat(new Color(0.45f, 0.36f, 0.26f)); sandDark.name = "DarkStone";
        Material crimson = MakeMat(new Color(0.5f, 0.06f, 0.1f)); crimson.name = "Crimson";
        Material gold = MakeMat(new Color(0.8f, 0.62f, 0.28f));
        Material wood = MakeMat(new Color(0.32f, 0.2f, 0.11f)); wood.name = "Wood";
        Material dark = MakeMat(new Color(0.1f, 0.1f, 0.13f));
        Material plaster = MakeMat(new Color(0.72f, 0.64f, 0.52f));
        Material windowGlow = MakeMat(new Color(1f, 0.75f, 0.4f));
        windowGlow.EnableKeyword("_EMISSION");
        windowGlow.SetColor("_EmissionColor", new Color(1f, 0.65f, 0.3f) * 1.6f);
        Material crystal = MakeMat(new Color(0.1f, 0.9f, 0.35f));
        crystal.EnableKeyword("_EMISSION");
        crystal.SetColor("_EmissionColor", new Color(0.05f, 0.8f, 0.3f) * 1.8f);
        Material portalGlow = MakeMat(new Color(0.6f, 0.85f, 1f));
        portalGlow.EnableKeyword("_EMISSION");
        portalGlow.SetColor("_EmissionColor", new Color(0.45f, 0.75f, 1f) * 1.8f);

        // 地面：中央は石板格子、周縁は乱形石畳（テクスチャで表現）
        Box(R, "PlazaEdge", new Vector3(0f, -0.09f, 0f), new Vector3(38f, 0.06f, 32f), sandDark);
        Box(R, "PlazaFloor", new Vector3(0f, -0.02f, 0f), new Vector3(36f, 0.1f, 30f), sand);

        // 周囲の高い石壁（2階建て相当）
        Box(R, "WallNorth", new Vector3(0f, 3.5f, 15f), new Vector3(38f, 7f, 1.5f), sand);
        Box(R, "WallSouth", new Vector3(0f, 3.5f, -15f), new Vector3(38f, 7f, 1.5f), sand);
        Box(R, "WallWest", new Vector3(-18f, 3.5f, 0f), new Vector3(1.5f, 7f, 31.5f), sand);
        Box(R, "WallEast", new Vector3(18f, 3.5f, 0f), new Vector3(1.5f, 7f, 31.5f), sand);
        // 壁の木梁トリム
        foreach (float z in new[] { 14.2f, -14.2f })
        {
            Box(R, "WallBeam", new Vector3(0f, 6.6f, z), new Vector3(38f, 0.35f, 0.3f), wood);
            Box(R, "WallBeamLow", new Vector3(0f, 3.4f, z), new Vector3(38f, 0.25f, 0.25f), wood);
        }

        // ===== 北壁：DUNGEONS入口ポーチ（左寄り） =====
        float dx = -11f;
        Box(R, "DungeonPorchL", new Vector3(dx - 1.6f, 1.6f, 13.4f), new Vector3(0.55f, 3.2f, 0.55f), plaster);
        Box(R, "DungeonPorchR", new Vector3(dx + 1.6f, 1.6f, 13.4f), new Vector3(0.55f, 3.2f, 0.55f), plaster);
        Box(R, "DungeonLintel", new Vector3(dx, 3.35f, 13.4f), new Vector3(4.2f, 0.5f, 0.8f), wood);
        var roofL = Box(R, "DungeonRoofL", new Vector3(dx - 1.05f, 4.05f, 13.4f),
            new Vector3(2.6f, 0.16f, 1.9f), dark);
        roofL.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
        var roofR = Box(R, "DungeonRoofR", new Vector3(dx + 1.05f, 4.05f, 13.4f),
            new Vector3(2.6f, 0.16f, 1.9f), dark);
        roofR.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        Box(R, "DungeonDark", new Vector3(dx, 1.6f, 14.3f), new Vector3(2.7f, 3.2f, 0.3f), dark);
        Box(R, "DungeonPortal", new Vector3(dx, 1.5f, 14.1f), new Vector3(1.7f, 2.7f, 0.1f), portalGlow);
        AddText(R, "DUNGEONS", new Vector3(dx, 3.35f, 12.95f), Quaternion.identity,
            56, 0.05f, new Color(1f, 0.5f, 0.18f));
        // 入口左右のランタン柱
        foreach (float lx in new[] { dx - 2.6f, dx + 2.6f })
            LanternPost(R, new Vector3(lx, 0f, 12.2f), dark, windowGlow);
        // 入口左の石階段
        for (int i = 0; i < 6; i++)
            Box(R, "StoneStair", new Vector3(dx - 4.2f - i * 0.55f, 0.25f + i * 0.42f, 13.8f),
                new Vector3(0.6f, 0.5f + i * 0.84f, 1.6f), sandDark);
        // 入口右の作業台
        Box(R, "Workbench", new Vector3(dx + 4.4f, 0.55f, 13.6f), new Vector3(2.2f, 1.1f, 1f), wood);
        Box(R, "WorkbenchPlank", new Vector3(dx + 4.4f, 1.25f, 13.6f), new Vector3(2.4f, 0.12f, 1.1f), wood);

        // ペナント垂れ幕（入口上・左右対称）
        Pennant(R, new Vector3(dx - 3.4f, 5.6f, 14.15f), crimson);
        Pennant(R, new Vector3(dx + 3.4f, 5.6f, 14.15f), crimson);
        // ニッチ石像（入口上方左右）
        NicheStatue(R, new Vector3(dx - 5.6f, 5.2f, 14.1f), sand, sandDark);
        NicheStatue(R, new Vector3(dx + 5.6f, 5.2f, 14.1f), sand, sandDark);

        // ===== 北壁：CRAFT STATION =====
        Stall(R, new Vector3(-4.5f, 0f, 13.2f), wood, crimson);
        AddText(R, "CRAFT STATION", new Vector3(-4.5f, 3.3f, 13.9f), Quaternion.identity,
            44, 0.038f, new Color(0.45f, 0.9f, 1f));

        // ===== 北壁：木骨造り2階建て（中央アーチ通路） =====
        float bx = 3.5f;
        Box(R, "TimberHouse", new Vector3(bx, 3.1f, 14.1f), new Vector3(9f, 6.2f, 1.6f), plaster);
        foreach (float beamX in new[] { -4.2f, -2.1f, 0f, 2.1f, 4.2f })
            Box(R, "TimberBeamV", new Vector3(bx + beamX, 3.1f, 13.25f),
                new Vector3(0.28f, 6.2f, 0.14f), wood);
        foreach (float beamY in new[] { 0.4f, 3.1f, 5.9f })
            Box(R, "TimberBeamH", new Vector3(bx, beamY, 13.25f),
                new Vector3(9f, 0.3f, 0.14f), wood);
        // アーチ通路（暗い開口＋奥の赤垂れ幕）
        Box(R, "ArchOpening", new Vector3(bx, 1.7f, 13.28f), new Vector3(2.6f, 3.4f, 0.2f), dark);
        Pennant(R, new Vector3(bx, 2.9f, 13.15f), crimson);
        Pennant(R, new Vector3(bx - 3.2f, 5.2f, 13.2f), crimson);
        Pennant(R, new Vector3(bx + 3.2f, 5.2f, 13.2f), crimson);
        // 格子窓
        foreach (float wx in new[] { -3.1f, 3.1f })
        {
            Box(R, "LatticeWindow", new Vector3(bx + wx, 4.6f, 13.28f),
                new Vector3(1.1f, 1.5f, 0.08f), windowGlow);
            Box(R, "LatticeBarV", new Vector3(bx + wx, 4.6f, 13.22f),
                new Vector3(0.08f, 1.5f, 0.05f), wood);
            Box(R, "LatticeBarH", new Vector3(bx + wx, 4.6f, 13.22f),
                new Vector3(1.1f, 0.08f, 0.05f), wood);
        }

        // ===== 北壁：TRADE CENTER =====
        Stall(R, new Vector3(12.5f, 0f, 13.2f), wood, crimson);
        AddText(R, "TRADE CENTER", new Vector3(12.5f, 3.3f, 13.9f), Quaternion.identity,
            44, 0.038f, new Color(0.45f, 0.9f, 1f));

        // ===== 南壁：SHOP / DAILY QUESTS / DAILY REWARDS =====
        Stall(R, new Vector3(-9f, 0f, -13.2f), wood, crimson);
        AddText(R, "SHOP", new Vector3(-9f, 3.3f, -13.9f), Quaternion.Euler(0f, 180f, 0f),
            52, 0.045f, new Color(0.45f, 0.9f, 1f));
        // クエスト掲示板
        Box(R, "QuestBoard", new Vector3(0f, 1.7f, -13.9f), new Vector3(4.2f, 2.4f, 0.18f), wood);
        for (int i = 0; i < 8; i++)
        {
            float x = -1.5f + (i % 4) * 1f;
            float y = 2.15f - (i / 4) * 0.9f;
            var paper = Box(R, "QuestPaper", new Vector3(x, y, -13.78f),
                new Vector3(0.75f, 0.6f, 0.02f), MakeMat(new Color(0.92f, 0.88f, 0.76f)));
            paper.transform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 4f : -5f));
        }
        AddText(R, "DAILY QUESTS", new Vector3(0f, 3.35f, -13.9f), Quaternion.Euler(0f, 180f, 0f),
            44, 0.04f, new Color(0.45f, 0.9f, 1f));
        Stall(R, new Vector3(9f, 0f, -13.2f), wood, gold);
        AddText(R, "DAILY REWARDS", new Vector3(9f, 3.3f, -13.9f), Quaternion.Euler(0f, 180f, 0f),
            44, 0.038f, new Color(0.45f, 0.9f, 1f));
        // 南壁バルコニー＋右端階段
        Box(R, "SouthBalcony", new Vector3(0f, 4.3f, -13.4f), new Vector3(30f, 0.25f, 1.7f), wood);
        Box(R, "SouthBalconyRail", new Vector3(0f, 5.05f, -12.65f), new Vector3(30f, 0.12f, 0.12f), wood);
        for (int i = 0; i <= 24; i++)
            Box(R, "Baluster", new Vector3(-14.4f + i * 1.2f, 4.7f, -12.65f),
                new Vector3(0.09f, 0.7f, 0.09f), wood);
        for (int i = 0; i < 9; i++)
            Box(R, "SouthStair", new Vector3(15.6f, 0.25f + i * 0.48f, -11.5f - i * 0.28f),
                new Vector3(1.6f, 0.5f, 0.55f), sandDark);

        // 壁付け松明（南北壁に等間隔）
        foreach (float z in new[] { 14.15f, -14.15f })
            for (int i = 0; i < 7; i++)
            {
                float x = -15f + i * 5f;
                Box(R, "WallTorch", new Vector3(x, 2.9f, z), new Vector3(0.14f, 0.5f, 0.14f), wood);
                var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flame.name = "TorchFlame";
                Destroy(flame.GetComponent<Collider>());
                flame.transform.SetParent(R, false);
                flame.transform.localPosition = new Vector3(x, 3.3f, z);
                flame.transform.localScale = new Vector3(0.3f, 0.42f, 0.3f);
                flame.GetComponent<Renderer>().material = windowGlow;
            }
        // プラザのランタン柱
        foreach (var pos in new[]
        {
            new Vector3(-6f, 0f, 6f), new Vector3(6f, 0f, 6f),
            new Vector3(-6f, 0f, -6f), new Vector3(6f, 0f, -6f),
        })
            LanternPost(R, pos, dark, windowGlow);

        // 角の木
        foreach (var pos in new[] { new Vector3(-16f, 0f, -12.5f), new Vector3(16f, 0f, 12.5f) })
        {
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "TreeTrunk";
            trunk.transform.SetParent(R, false);
            trunk.transform.localPosition = pos + new Vector3(0f, 1.2f, 0f);
            trunk.transform.localScale = new Vector3(0.4f, 1.2f, 0.4f);
            trunk.GetComponent<Renderer>().material = wood;
            var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leaves.name = "TreeLeaves";
            Destroy(leaves.GetComponent<Collider>());
            leaves.transform.SetParent(R, false);
            leaves.transform.localPosition = pos + new Vector3(0f, 3.4f, 0f);
            leaves.transform.localScale = new Vector3(2.6f, 2.2f, 2.6f);
            leaves.GetComponent<Renderer>().material = MakeMat(new Color(0.12f, 0.32f, 0.16f));
        }

        // 月と星
        var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        moon.name = "Moon";
        Destroy(moon.GetComponent<Collider>());
        moon.transform.SetParent(R, false);
        moon.transform.localPosition = new Vector3(-22f, 30f, 36f);
        moon.transform.localScale = Vector3.one * 4f;
        var moonMat = MakeMat(new Color(0.9f, 0.93f, 1f));
        moonMat.EnableKeyword("_EMISSION");
        moonMat.SetColor("_EmissionColor", new Color(0.75f, 0.82f, 1f) * 1.4f);
        moon.GetComponent<Renderer>().material = moonMat;
        var starRng = new System.Random(7);
        for (int i = 0; i < 90; i++)
        {
            float x = (float)(starRng.NextDouble() * 130f - 65f);
            float y = 26f + (float)(starRng.NextDouble() * 28f);
            float z = (float)(starRng.NextDouble() * 100f - 40f);
            var star = Box(R, "Star", new Vector3(x, y, z), Vector3.one * 0.16f, windowGlow);
            Destroy(star.GetComponent<Collider>());
        }

        // オルタナの止まり木
        Box(R, "PerchPole", new Vector3(2.5f, 0.9f, -5f), new Vector3(0.1f, 1.8f, 0.1f), wood);
        Box(R, "PerchBar", new Vector3(2.5f, 1.85f, -5f), new Vector3(0.9f, 0.08f, 0.08f), wood);
    }

    private void LanternPost(Transform R, Vector3 pos, Material dark, Material glow)
    {
        Box(R, "LanternPole", pos + new Vector3(0f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.16f), dark);
        Box(R, "LanternBox", pos + new Vector3(0f, 2.4f, 0f), new Vector3(0.42f, 0.5f, 0.42f), glow);
        var lg = new GameObject("LanternLight");
        lg.transform.SetParent(R, false);
        lg.transform.localPosition = pos + new Vector3(0f, 2.4f, 0f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.72f, 0.42f);
        l.range = 12f;
        l.intensity = 1.4f;
    }

    private void Stall(Transform R, Vector3 pos, Material wood, Material roofMat)
    {
        float dir = pos.z > 0f ? -1f : 1f;
        Box(R, "StallCounter", pos + new Vector3(0f, 0.6f, 0f), new Vector3(3.6f, 1.2f, 1.2f), wood);
        var roof = Box(R, "StallRoof", pos + new Vector3(0f, 2.85f, dir * 0.2f),
            new Vector3(4.2f, 0.14f, 2.2f), roofMat);
        roof.transform.localRotation = Quaternion.Euler(dir * 10f, 0f, 0f);
        foreach (float px in new[] { -1.9f, 1.9f })
            Box(R, "StallPole", pos + new Vector3(px, 1.45f, dir * 0.85f),
                new Vector3(0.12f, 2.9f, 0.12f), wood);
    }

    private void Pennant(Transform R, Vector3 pos, Material crimson)
    {
        Box(R, "Pennant", pos, new Vector3(0.85f, 2.4f, 0.06f), crimson);
        var tip = Box(R, "PennantTip", pos + new Vector3(0f, -1.45f, 0f),
            new Vector3(0.6f, 0.6f, 0.06f), crimson);
        tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    private void NicheStatue(Transform R, Vector3 pos, Material sand, Material sandDark)
    {
        Box(R, "Niche", pos, new Vector3(1.5f, 2.8f, 0.35f), sandDark);
        Box(R, "NicheStatueBody", pos + new Vector3(0f, -0.25f, -0.25f),
            new Vector3(0.7f, 1.9f, 0.45f), sand);
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "NicheStatueHead";
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(R, false);
        head.transform.localPosition = pos + new Vector3(0f, 0.95f, -0.25f);
        head.transform.localScale = Vector3.one * 0.42f;
        head.GetComponent<Renderer>().material = sand;
    }


    private static Material MakeMat(Color color)
    {
        var mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        return mat;
    }

    private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = mat;
        return go;
    }


    private static void AddText(Transform parent, string text, Vector3 pos,
        Quaternion rot, int fontSize, float charSize, Color color)
    {
        var go = new GameObject("Text_" + text);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        var tm = go.AddComponent<TextMesh>();
        var serif = Resources.Load<Font>("GameFont");
        if (serif != null)
        {
            tm.font = serif;
            go.GetComponent<Renderer>().material = serif.material;
        }
        tm.text = text;
        tm.fontSize = fontSize;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = color;
    }

    private static GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = mat;
        return go;
    }
}
