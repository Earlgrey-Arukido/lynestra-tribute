#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// 雰囲気シーン生成ツール（エディタ専用）。
///
/// メニュー「Lynestra > 雰囲気シーンを生成」を押すと、
/// 暗い石の大聖堂風ホール＋松明＋窓からの青白い光＋刀＋的ダミーを
/// プリミティブ（箱・円柱・球）だけで自動生成する。外部アセット不要。
///
/// 配色は原作のキーアートから：黒 × 深紅 × 橙の火明かり。
/// </summary>
public static class AtmosphereSceneBuilder
{
    private const string RootName = "LynestraHall";
    private const string MaterialFolder = "Assets/Lynestra/Materials";

    /// <summary>使うマテリアル一式</summary>
    private class Mats
    {
        public Material Stone;      // 柱・壁の石
        public Material DarkStone;  // 暗い石（梁・祭壇など）
        public Material Floor;      // 床
        public Material Crimson;    // 深紅（絨毯・旗・的）
        public Material Wood;       // 木（的の支柱・台座）
        public Material Gold;       // 金の縁取り
        public Material Flame;      // 松明の炎（発光）
        public Material Window;     // 窓（青白く発光）
        public Material Blade;      // 刀身（金属）
        public Material Handle;     // 柄（深紅）
        public Material DarkMetal;  // 鍔・金具（黒い金属）
        public Material Straw;      // 的の藁
        public Material StrawDark;  // 的の頭
    }

    [MenuItem("Lynestra/雰囲気シーンを生成")]
    public static void BuildScene()
    {
        // すでに生成済みなら、作り直すか確認する
        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            bool replace = EditorUtility.DisplayDialog(
                "雰囲気シーンを生成",
                "すでに LynestraHall があります。削除して作り直しますか？",
                "作り直す", "キャンセル");
            if (!replace) return;
            Undo.DestroyObjectImmediate(existing);
        }

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "雰囲気シーンを生成");

        Mats mats = CreateMaterials();
        BuildHall(root.transform, mats);
        BuildTorches(root.transform, mats);
        BuildWindowLight(root.transform, mats);
        BuildBanners(root.transform, mats);
        Transform spawn = BuildSpawnAndPedestal(root.transform, mats);
        BuildKatana(root.transform, mats);
        BuildDummies(root.transform, mats);
        SetupAtmosphere();
        MoveXrOriginToSpawn(spawn);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[Lynestra] 雰囲気シーンを生成しました。" +
                  "XR Origin (VR) がシーンにあれば、Play ボタンでVRに入れます。");
    }

    // ------------------------------------------------------------------
    // マテリアル
    // ------------------------------------------------------------------

    private static Mats CreateMaterials()
    {
        EnsureFolder("Assets/Lynestra");
        EnsureFolder(MaterialFolder);

        return new Mats
        {
            Stone     = GetOrCreateMaterial("Stone",     new Color(0.20f, 0.20f, 0.23f), 0.0f, 0.25f),
            DarkStone = GetOrCreateMaterial("DarkStone", new Color(0.11f, 0.11f, 0.13f), 0.0f, 0.20f),
            Floor     = GetOrCreateMaterial("Floor",     new Color(0.15f, 0.15f, 0.17f), 0.0f, 0.35f),
            Crimson   = GetOrCreateMaterial("Crimson",   new Color(0.32f, 0.03f, 0.05f), 0.0f, 0.30f),
            Wood      = GetOrCreateMaterial("Wood",      new Color(0.24f, 0.15f, 0.08f), 0.0f, 0.20f),
            Gold      = GetOrCreateMaterial("Gold",      new Color(0.55f, 0.42f, 0.15f), 0.6f, 0.50f),
            Flame     = GetOrCreateMaterial("Flame",     new Color(1.00f, 0.45f, 0.10f), 0.0f, 0.00f,
                                            new Color(1.00f, 0.40f, 0.05f) * 2.5f),
            Window    = GetOrCreateMaterial("Window",    new Color(0.65f, 0.78f, 0.95f), 0.0f, 0.00f,
                                            new Color(0.55f, 0.70f, 0.95f) * 1.6f),
            Blade     = GetOrCreateMaterial("Blade",     new Color(0.80f, 0.83f, 0.88f), 0.9f, 0.85f),
            Handle    = GetOrCreateMaterial("Handle",    new Color(0.28f, 0.02f, 0.04f), 0.0f, 0.40f),
            DarkMetal = GetOrCreateMaterial("DarkMetal", new Color(0.08f, 0.08f, 0.09f), 0.8f, 0.50f),
            Straw     = GetOrCreateMaterial("Straw",     new Color(0.45f, 0.35f, 0.20f), 0.0f, 0.10f),
            StrawDark = GetOrCreateMaterial("StrawDark", new Color(0.32f, 0.24f, 0.14f), 0.0f, 0.10f),
        };
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        string folderName = path.Substring(slash + 1);
        AssetDatabase.CreateFolder(parent, folderName);
    }

    /// <summary>
    /// マテリアルをアセットとして作成（既にあれば再利用）。
    /// アセットにしておかないと、シーンを保存したときにマテリアルが消えてしまう。
    /// Built-in Render Pipeline の Standard シェーダー前提。
    /// </summary>
    private static Material GetOrCreateMaterial(
        string name, Color color, float metallic, float smoothness, Color? emission = null)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ------------------------------------------------------------------
    // プリミティブ生成ヘルパー
    // ------------------------------------------------------------------

    private static GameObject CreatePrimitive(
        Transform parent, PrimitiveType type, string name,
        Vector3 position, Vector3 scale, Material material, Vector3 eulerAngles = default)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        obj.transform.localRotation = Quaternion.Euler(eulerAngles);
        obj.GetComponent<Renderer>().sharedMaterial = material;
        return obj;
    }

    private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale,
        Material mat, Vector3 eulerAngles = default)
        => CreatePrimitive(parent, PrimitiveType.Cube, name, pos, scale, mat, eulerAngles);

    private static GameObject Cylinder(Transform parent, string name, Vector3 pos, Vector3 scale,
        Material mat, Vector3 eulerAngles = default)
        => CreatePrimitive(parent, PrimitiveType.Cylinder, name, pos, scale, mat, eulerAngles);

    private static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 scale,
        Material mat)
        => CreatePrimitive(parent, PrimitiveType.Sphere, name, pos, scale, mat);

    private static GameObject Group(Transform parent, string name, Vector3 position = default)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        return obj;
    }

    // ------------------------------------------------------------------
    // ホール本体（床・壁・柱・梁・祭壇）
    // ホールの内寸：幅 X ±8m、長さ Z ±22m、高さ 11m
    // ------------------------------------------------------------------

    private static void BuildHall(Transform root, Mats mats)
    {
        Transform hall = Group(root, "Hall").transform;

        // 床と天井
        Box(hall, "Floor",   new Vector3(0f, -0.25f, 0f), new Vector3(16.5f, 0.5f, 44.5f), mats.Floor);
        Box(hall, "Ceiling", new Vector3(0f, 11.25f, 0f), new Vector3(16.5f, 0.5f, 44.5f), mats.DarkStone);

        // 壁（左右・両端）
        Box(hall, "Wall_L", new Vector3(-8.25f, 5.5f, 0f), new Vector3(0.5f, 11f, 44.5f), mats.Stone);
        Box(hall, "Wall_R", new Vector3( 8.25f, 5.5f, 0f), new Vector3(0.5f, 11f, 44.5f), mats.Stone);
        Box(hall, "Wall_Back",  new Vector3(0f, 5.5f, -22.25f), new Vector3(16.5f, 11f, 0.5f), mats.Stone);
        Box(hall, "Wall_Front", new Vector3(0f, 5.5f,  22.25f), new Vector3(16.5f, 11f, 0.5f), mats.Stone);

        // 中央の深紅の絨毯（キーアートの赤を床にも）
        Box(hall, "Carpet", new Vector3(0f, 0.02f, 0f), new Vector3(2.4f, 0.04f, 38f), mats.Crimson);

        // 柱の列（左右 x=±5.5、z は 6m おきに7本）
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 7; i++)
            {
                float z = -18f + i * 6f;
                Transform pillar = Group(hall, $"Pillar_{(side < 0 ? "L" : "R")}{i}",
                    new Vector3(side * 5.5f, 0f, z)).transform;
                Box(pillar, "Base",    new Vector3(0f, 0.35f, 0f), new Vector3(1.5f, 0.7f, 1.5f), mats.DarkStone);
                Cylinder(pillar, "Shaft", new Vector3(0f, 4.85f, 0f), new Vector3(1.1f, 4.15f, 1.1f), mats.Stone);
                Box(pillar, "Capital", new Vector3(0f, 9.35f, 0f), new Vector3(1.5f, 0.7f, 1.5f), mats.DarkStone);
            }

            // 柱の列の上を走る縦の梁
            Box(hall, $"Lintel_{(side < 0 ? "L" : "R")}",
                new Vector3(side * 5.5f, 10f, 0f), new Vector3(1.3f, 0.7f, 38f), mats.DarkStone);
        }

        // 柱同士をつなぐ横の梁＋アーチ風の斜め梁
        for (int i = 0; i < 7; i++)
        {
            float z = -18f + i * 6f;
            Box(hall, $"Beam{i}", new Vector3(0f, 10f, z), new Vector3(12.3f, 0.7f, 0.9f), mats.DarkStone);
            Box(hall, $"ArchL{i}", new Vector3(-3.85f, 9.65f, z), new Vector3(3.6f, 0.45f, 0.7f),
                mats.Stone, new Vector3(0f, 0f, 21.5f));
            Box(hall, $"ArchR{i}", new Vector3(3.85f, 9.65f, z), new Vector3(3.6f, 0.45f, 0.7f),
                mats.Stone, new Vector3(0f, 0f, -21.5f));
        }

        // 奥の祭壇エリア（一段高い壇＋祭壇）
        Box(hall, "DaisStep", new Vector3(0f, 0.15f, 16f), new Vector3(10f, 0.3f, 1f), mats.DarkStone);
        Box(hall, "Dais",     new Vector3(0f, 0.30f, 19f), new Vector3(10f, 0.6f, 5f), mats.Stone);
        Box(hall, "Altar",    new Vector3(0f, 1.15f, 20f), new Vector3(2f, 1.1f, 1f), mats.DarkStone);
        Box(hall, "AltarCloth", new Vector3(0f, 1.72f, 20f), new Vector3(2.1f, 0.05f, 1.1f), mats.Crimson);
    }

    // ------------------------------------------------------------------
    // 松明（橙の火明かり）
    // ------------------------------------------------------------------

    private static void BuildTorches(Transform root, Mats mats)
    {
        Transform torches = Group(root, "Torches").transform;

        // 柱の内側に、1本おきに設置（左右3本ずつ）
        foreach (float z in new[] { -12f, 0f, 12f })
        {
            CreateTorch(torches, mats, new Vector3(-4.7f, 3.4f, z), standing: false);
            CreateTorch(torches, mats, new Vector3( 4.7f, 3.4f, z), standing: false);
        }

        // 祭壇の両脇に立つ松明（奥の目印になる）
        CreateTorch(torches, mats, new Vector3(-2.5f, 0.6f, 19.5f), standing: true);
        CreateTorch(torches, mats, new Vector3( 2.5f, 0.6f, 19.5f), standing: true);
    }

    private static void CreateTorch(Transform parent, Mats mats, Vector3 position, bool standing)
    {
        Transform torch = Group(parent, "Torch", position).transform;

        if (standing)
        {
            // 自立式：長い支柱の上に炎
            Cylinder(torch, "Pole", new Vector3(0f, 0.8f, 0f), new Vector3(0.09f, 0.8f, 0.09f), mats.DarkMetal);
            Cylinder(torch, "Bowl", new Vector3(0f, 1.62f, 0f), new Vector3(0.34f, 0.07f, 0.34f), mats.DarkMetal);
        }
        else
        {
            // 壁掛け式：斜めの受け金具
            Cylinder(torch, "Bracket", new Vector3(0f, -0.15f, 0f), new Vector3(0.07f, 0.3f, 0.07f),
                mats.DarkMetal, new Vector3(25f, 0f, 0f));
            Cylinder(torch, "Bowl", new Vector3(0f, 0.05f, 0f), new Vector3(0.30f, 0.06f, 0.30f), mats.DarkMetal);
        }

        float flameY = standing ? 1.85f : 0.28f;

        // 炎（発光する球）
        Sphere(torch, "Flame", new Vector3(0f, flameY, 0f), new Vector3(0.22f, 0.30f, 0.22f), mats.Flame);

        // 橙色の Point Light ＋ ゆらぎ
        GameObject lightObj = Group(torch, "TorchLight", new Vector3(0f, flameY + 0.1f, 0f));
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.55f, 0.20f);
        light.intensity = 1.4f;
        light.range = 10f;
        light.shadows = LightShadows.None; // 影は重いので窓光だけに任せる
        lightObj.AddComponent<TorchFlicker>();
    }

    // ------------------------------------------------------------------
    // 窓と青白い窓光
    // ------------------------------------------------------------------

    private static void BuildWindowLight(Transform root, Mats mats)
    {
        Transform windows = Group(root, "Windows").transform;

        // 右壁の高い位置に窓を3つ（青白く発光する板）
        foreach (float z in new[] { -12f, 0f, 12f })
        {
            Box(windows, "WindowFrame", new Vector3(7.97f, 7.8f, z), new Vector3(0.08f, 3.7f, 2.1f), mats.DarkStone);
            Box(windows, "WindowGlass", new Vector3(7.92f, 7.8f, z), new Vector3(0.06f, 3.4f, 1.8f), mats.Window);
            // 窓の十字桟（格子）
            Box(windows, "WindowBarV", new Vector3(7.90f, 7.8f, z), new Vector3(0.05f, 3.4f, 0.12f), mats.DarkStone);
            Box(windows, "WindowBarH", new Vector3(7.90f, 7.8f, z), new Vector3(0.05f, 0.12f, 1.8f), mats.DarkStone);
        }

        // 窓から差し込む青白い光（Spot Light 1灯、影あり）
        GameObject spotObj = Group(root, "WindowLight", new Vector3(7.2f, 9.2f, 0f));
        Light spot = spotObj.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(0.65f, 0.78f, 0.95f);
        spot.intensity = 2.2f;
        spot.range = 30f;
        spot.spotAngle = 55f;
        spot.shadows = LightShadows.Soft;
        spotObj.transform.LookAt(new Vector3(-3f, 0f, 0f));
    }

    // ------------------------------------------------------------------
    // 深紅の旗（梁から吊るす）
    // ------------------------------------------------------------------

    private static void BuildBanners(Transform root, Mats mats)
    {
        Transform banners = Group(root, "Banners").transform;

        foreach (float z in new[] { -12f, 0f, 12f })
        {
            foreach (float x in new[] { -3.2f, 3.2f })
            {
                Box(banners, "Banner", new Vector3(x, 7.95f, z),
                    new Vector3(1.3f, 3.4f, 0.06f), mats.Crimson);
                Box(banners, "BannerTrim", new Vector3(x, 6.32f, z),
                    new Vector3(1.3f, 0.18f, 0.07f), mats.Gold);
            }
        }
    }

    // ------------------------------------------------------------------
    // プレイヤーの開始位置と刀の台座
    // ------------------------------------------------------------------

    private static Transform BuildSpawnAndPedestal(Transform root, Mats mats)
    {
        // 開始位置（ホールの手前、祭壇を向く）
        Transform spawn = Group(root, "PlayerSpawn", new Vector3(0f, 0f, -16f)).transform;
        Cylinder(spawn, "SpawnMark", new Vector3(0f, 0.03f, 0f),
            new Vector3(1.2f, 0.03f, 1.2f), mats.Crimson);

        // 刀を置く台座（開始位置の目の前）
        Transform pedestal = Group(root, "Pedestal", new Vector3(0f, 0f, -14.3f)).transform;
        Box(pedestal, "Base",  new Vector3(0f, 0.08f, 0f), new Vector3(1.6f, 0.15f, 0.7f), mats.DarkStone);
        Box(pedestal, "Body",  new Vector3(0f, 0.58f, 0f), new Vector3(1.4f, 0.85f, 0.55f), mats.Stone);
        Box(pedestal, "Top",   new Vector3(0f, 1.05f, 0f), new Vector3(1.7f, 0.10f, 0.75f), mats.DarkStone);
        // 刀を支える2本の支柱
        Box(pedestal, "StandL", new Vector3(-0.02f, 1.20f, 0f), new Vector3(0.08f, 0.20f, 0.08f), mats.Wood);
        Box(pedestal, "StandR", new Vector3( 0.58f, 1.20f, 0f), new Vector3(0.08f, 0.20f, 0.08f), mats.Wood);

        return spawn;
    }

    // ------------------------------------------------------------------
    // 刀（柄の中心が原点、刃は +Z 方向へ伸びる）
    // ------------------------------------------------------------------

    private static void BuildKatana(Transform root, Mats mats)
    {
        GameObject katana = Group(root, "Katana", new Vector3(0f, 1.32f, -14.3f));
        // 台の上では横向きに置く（刃が +X 方向を向く）
        katana.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        Transform k = katana.transform;

        // 柄（深紅、長さ28cm）と縁金具
        Cylinder(k, "Handle", Vector3.zero, new Vector3(0.035f, 0.14f, 0.035f),
            mats.Handle, new Vector3(90f, 0f, 0f));
        Cylinder(k, "Pommel", new Vector3(0f, 0f, -0.15f), new Vector3(0.042f, 0.012f, 0.042f),
            mats.DarkMetal, new Vector3(90f, 0f, 0f));

        // 鍔（つば）
        Cylinder(k, "Tsuba", new Vector3(0f, 0f, 0.15f), new Vector3(0.11f, 0.008f, 0.11f),
            mats.DarkMetal, new Vector3(90f, 0f, 0f));

        // 刃（長さ84cmの薄い箱。刃幅は Y 方向）
        GameObject blade = Box(k, "Blade", new Vector3(0f, 0f, 0.58f),
            new Vector3(0.008f, 0.035f, 0.84f), mats.Blade);
        // 刃の当たり判定（トリガー。将来の用途向けに付けておく）
        BoxCollider bladeCollider = blade.GetComponent<BoxCollider>();
        bladeCollider.isTrigger = true;
        bladeCollider.size = new Vector3(4f, 2f, 1f); // ローカルスケール込みで少し大きめに

        // 刃先・刃の中ほどの目印（速度計算と当たり判定に使う）
        Transform bladeTip = Group(k, "BladeTip", new Vector3(0f, 0f, 1.0f)).transform;
        Transform bladeMiddle = Group(k, "BladeMiddle", new Vector3(0f, 0f, 0.58f)).transform;

        // 柄の当たり判定（掴む判定と、落としたときの物理用）
        CapsuleCollider handleCollider = katana.AddComponent<CapsuleCollider>();
        handleCollider.direction = 2; // Z軸方向
        handleCollider.radius = 0.03f;
        handleCollider.height = 0.34f;
        handleCollider.center = Vector3.zero;

        // 物理：最初は台の上で静止（掴んで離すと落下するようになる）
        Rigidbody rb = katana.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = true;

        // 掴むためのコンポーネント（両手持ち可、追従は KatanaController が行う）
        XRGrabInteractable grab = katana.AddComponent<XRGrabInteractable>();
        grab.selectMode = XRBaseInteractable.SelectMode.Multiple;
        grab.trackPosition = false;
        grab.trackRotation = false;

        // 刃の軌跡（速く振ったときだけ KatanaController が表示する）
        GameObject trailObj = Group(k, "BladeTrail", new Vector3(0f, 0f, 0.85f));
        TrailRenderer trail = trailObj.AddComponent<TrailRenderer>();
        trail.time = 0.14f;
        trail.startWidth = 0.06f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.015f;
        trail.emitting = false;
        trail.material = new Material(Shader.Find("Sprites/Default"));
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.8f, 0.1f, 0.15f), 0.5f),
            },
            new[]
            {
                new GradientAlphaKey(0.8f, 0f),
                new GradientAlphaKey(0f, 1f),
            });
        trail.colorGradient = gradient;

        // コントローラーを付けて、参照を Inspector に見える形で設定する
        KatanaController controller = katana.AddComponent<KatanaController>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("bladeTip").objectReferenceValue = bladeTip;
        so.FindProperty("bladeMiddle").objectReferenceValue = bladeMiddle;
        so.FindProperty("bladeTrail").objectReferenceValue = trail;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------
    // 的ダミー
    // ------------------------------------------------------------------

    private static void BuildDummies(Transform root, Mats mats)
    {
        Transform dummies = Group(root, "Dummies").transform;

        // 開始位置から歩いて届く範囲に5体（移動手段はまだ無いので近めに配置）
        Vector3[] positions =
        {
            new Vector3(-2.6f, 0f, -9f),
            new Vector3( 2.6f, 0f, -9f),
            new Vector3( 0f,   0f, -3.5f),
            new Vector3(-3.2f, 0f,  3f),
            new Vector3( 3.2f, 0f,  3f),
        };

        for (int i = 0; i < positions.Length; i++)
        {
            CreateDummy(dummies, mats, $"TargetDummy{i + 1}", positions[i]);
        }
    }

    private static void CreateDummy(Transform parent, Mats mats, string name, Vector3 position)
    {
        // ダミーは開始位置（-Z 側）を向く
        Transform dummy = Group(parent, name, position).transform;

        Box(dummy, "Base", new Vector3(0f, 0.06f, 0f), new Vector3(0.9f, 0.12f, 0.9f), mats.Wood);
        Cylinder(dummy, "Post", new Vector3(0f, 0.67f, 0f), new Vector3(0.12f, 0.55f, 0.12f), mats.Wood);
        Box(dummy, "Crossbar", new Vector3(0f, 1.58f, 0f), new Vector3(1.15f, 0.09f, 0.09f), mats.Wood);

        // 胴体（藁のカプセル）と頭
        CreatePrimitive(dummy, PrimitiveType.Capsule, "Body",
            new Vector3(0f, 1.32f, 0f), new Vector3(0.58f, 0.58f, 0.58f), mats.Straw);
        Sphere(dummy, "Head", new Vector3(0f, 2.02f, 0f), new Vector3(0.36f, 0.36f, 0.36f), mats.StrawDark);

        // 胸の的（深紅の円＋金の中心）
        Cylinder(dummy, "TargetRing", new Vector3(0f, 1.38f, -0.30f),
            new Vector3(0.34f, 0.025f, 0.34f), mats.Crimson, new Vector3(90f, 0f, 0f));
        Cylinder(dummy, "TargetCenter", new Vector3(0f, 1.38f, -0.31f),
            new Vector3(0.16f, 0.03f, 0.16f), mats.Gold, new Vector3(90f, 0f, 0f));

        // 刀の当たり判定を受けるコライダー（胴体と頭をまとめて覆う）
        CapsuleCollider collider = dummy.gameObject.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1.35f, 0f);
        collider.radius = 0.36f;
        collider.height = 1.8f;

        dummy.gameObject.AddComponent<TargetDummy>();
    }

    // ------------------------------------------------------------------
    // 空気感（霧・環境光）と仕上げ
    // ------------------------------------------------------------------

    private static void SetupAtmosphere()
    {
        // 暗い青灰色の指数フォグ：奥が闇に溶ける
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.028f;
        RenderSettings.fogColor = new Color(0.04f, 0.05f, 0.08f);

        // 環境光は暗い青（真っ黒にはしない。形が読める程度に）
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.10f, 0.12f, 0.18f);
        RenderSettings.skybox = null;

        // 松明が8灯あるので、ピクセルライトの上限を上げる（デフォルト4だと一部が粗くなる）
        if (QualitySettings.pixelLightCount < 8)
        {
            QualitySettings.pixelLightCount = 8;
            Debug.Log("[Lynestra] QualitySettings.pixelLightCount を 8 に上げました（松明の数に合わせるため）。");
        }

        // シーンに最初からある Directional Light は明るすぎるので、月明かり程度に落とす
        foreach (Light light in Object.FindObjectsOfType<Light>())
        {
            if (light.type == LightType.Directional && light.intensity > 0.1f)
            {
                light.intensity = 0.08f;
                light.color = new Color(0.65f, 0.78f, 0.95f);
                Debug.Log($"[Lynestra] 既存の Directional Light「{light.name}」を月明かり程度に落としました。");
            }
        }
    }

    /// <summary>
    /// シーンに XR Origin があれば開始位置へ移動する。
    /// （XR Origin 自体はメニュー GameObject &gt; XR &gt; XR Origin (VR) で追加する想定。
    ///   ここで名前検索するのは、追加のパッケージ参照を増やさないため）
    /// </summary>
    private static void MoveXrOriginToSpawn(Transform spawn)
    {
        foreach (Transform t in Object.FindObjectsOfType<Transform>())
        {
            if (t.name.Contains("XR Origin"))
            {
                Undo.RecordObject(t, "XR Origin を開始位置へ移動");
                t.position = spawn.position;
                t.rotation = Quaternion.identity; // 祭壇（+Z）を向く
                Debug.Log("[Lynestra] XR Origin を開始位置へ移動しました。");
                return;
            }
        }

        Debug.LogWarning("[Lynestra] XR Origin が見つかりません。" +
                         "メニュー GameObject > XR > XR Origin (VR) で追加してから、" +
                         "もう一度この生成メニューを実行するか、手動で PlayerSpawn の位置へ移動してください。");
    }
}
#endif
