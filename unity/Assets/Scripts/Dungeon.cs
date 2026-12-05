using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Catacombs第一区画：砂岩回廊＋赤絨毯＋火鉢、Wretched Rogueが襲ってくる。
/// ロビーのDUNGEONS入口に入ると移動、奥のポータルでロビーへ戻る。
/// </summary>
public class Dungeon : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("Dungeon");
        go.AddComponent<Dungeon>();
    }

    private const float DungeonZ = 140f;
    private Transform root;
    private readonly List<Enemy> enemies = new List<Enemy>();
    private float teleportCooldown;

    private class Enemy
    {
        public Transform root;
        public Transform body;
        public float hp = 100f;
        public float attackCooldown;
        public float flashTimer;
        public Renderer[] renderers;
        public TextMesh hpText;
        public Vector3 home;
        public Transform armL;
        public Transform armR;
        public Transform legL;
        public Transform legR;
        public float walkPhase;
        public float attackAnim;
        public float deathTimer;
        public float windupTimer;
        public float stunTimer;
        public GameObject telegraph;
    }

    private void Start()
    {
        BuildDungeon();
    }

    private void BuildDungeon()
    {
        root = new GameObject("Catacombs").transform;
        root.position = new Vector3(0f, 0f, DungeonZ);

        Material sand = MakeMat(new Color(0.62f, 0.5f, 0.36f)); sand.name = "Stone";
        Material sandDark = MakeMat(new Color(0.45f, 0.36f, 0.26f)); sandDark.name = "DarkStone";
        Material crimson = MakeMat(new Color(0.55f, 0.07f, 0.12f)); crimson.name = "Crimson";
        Material wood = MakeMat(new Color(0.4f, 0.22f, 0.12f)); wood.name = "Wood";
        Material dark = MakeMat(new Color(0.1f, 0.1f, 0.13f));
        Material flame = MakeMat(new Color(1f, 0.65f, 0.25f));
        flame.EnableKeyword("_EMISSION");
        flame.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * 2f);
        Material portalGlow = MakeMat(new Color(0.6f, 0.85f, 1f));
        portalGlow.EnableKeyword("_EMISSION");
        portalGlow.SetColor("_EmissionColor", new Color(0.45f, 0.75f, 1f) * 1.8f);

        // ===== 大広間（幅30m × 奥行44m、高さ12m） =====
        Box(root, "Floor", new Vector3(0f, -0.05f, 22f), new Vector3(30f, 0.1f, 44f), sand);
        Box(root, "WallL", new Vector3(-15f, 6f, 22f), new Vector3(1.5f, 12f, 44f), sand);
        Box(root, "WallR", new Vector3(15f, 6f, 22f), new Vector3(1.5f, 12f, 44f), sand);
        Box(root, "WallBack", new Vector3(0f, 6f, -0.75f), new Vector3(31.5f, 12f, 1.5f), sand);
        Box(root, "WallEnd", new Vector3(0f, 6f, 44.75f), new Vector3(31.5f, 12f, 1.5f), sand);
        Box(root, "Ceiling", new Vector3(0f, 12.2f, 22f), new Vector3(31.5f, 0.6f, 46f), sandDark);

        // 入口アーチ（南）
        Box(root, "EntryDark", new Vector3(0f, 2.2f, 0.4f), new Vector3(4.4f, 4.4f, 0.4f), dark);
        Box(root, "EntryPortal", new Vector3(0f, 2f, 0.7f), new Vector3(3f, 4f, 0.15f), portalGlow);
        AddText(root, "Catacombs - Easy", new Vector3(0f, 5.2f, 1.2f), 0.05f, Color.white);
        // 赤絨毯ランナー（入口→中央）
        Box(root, "CarpetMain", new Vector3(0f, 0.02f, 8f), new Vector3(3.4f, 0.03f, 15f), crimson);

        // ===== 中央の窪み＋橋 =====
        // 窪みの縁（低い壁）と底
        Box(root, "PitFloor", new Vector3(0f, -1.6f, 22f), new Vector3(12f, 0.1f, 14f), sandDark);
        foreach (var edge in new[]
        {
            new Vector4(0f, 15.2f, 12.6f, 0.6f), new Vector4(0f, 28.8f, 12.6f, 0.6f),
        })
            Box(root, "PitEdge", new Vector3(edge.x, 0.35f, edge.y),
                new Vector3(edge.z, 0.7f, edge.w), sandDark);
        foreach (float x in new[] { -6.3f, 6.3f })
            Box(root, "PitEdgeSide", new Vector3(x, 0.35f, 22f),
                new Vector3(0.6f, 0.7f, 14.2f), sandDark);
        // 中央の円形台座
        var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestal.name = "CenterPedestal";
        pedestal.transform.SetParent(root, false);
        pedestal.transform.localPosition = new Vector3(0f, -0.9f, 22f);
        pedestal.transform.localScale = new Vector3(4.5f, 0.7f, 4.5f);
        pedestal.GetComponent<Renderer>().material = sandDark;
        // 橋（南北に架かる、手すり付き）
        Box(root, "Bridge", new Vector3(0f, 0.55f, 22f), new Vector3(3.6f, 0.35f, 14.5f), sand);
        Box(root, "BridgeCarpet", new Vector3(0f, 0.75f, 22f), new Vector3(2.6f, 0.03f, 14.5f), crimson);
        foreach (float x in new[] { -1.7f, 1.7f })
        {
            Box(root, "BridgeRail", new Vector3(x, 1.45f, 22f), new Vector3(0.14f, 0.14f, 14.5f), sandDark);
            for (int i = 0; i <= 10; i++)
                Box(root, "BridgeBaluster", new Vector3(x, 1.05f, 15.2f + i * 1.36f),
                    new Vector3(0.12f, 0.75f, 0.12f), sandDark);
        }
        // 橋の両端スロープ
        foreach (var ramp in new[] { new Vector3(0f, 0.28f, 14.2f), new Vector3(0f, 0.28f, 29.8f) })
        {
            var r = Box(root, "BridgeRamp", ramp, new Vector3(3.6f, 0.18f, 2.4f), sand);
            r.transform.localRotation = Quaternion.Euler(ramp.z < 22f ? -14f : 14f, 0f, 0f);
        }

        // ===== 中央大階段（北側、上層へ） =====
        for (int i = 0; i < 15; i++)
        {
            float y = 0.15f + i * 0.3f;
            float z = 30.6f + i * 0.58f;
            Box(root, "GrandStair", new Vector3(0f, y - 0.15f, z),
                new Vector3(7f, 0.3f + i * 0.3f, 0.62f), sand);
            Box(root, "GrandStairCarpet", new Vector3(0f, y + 0.02f, z),
                new Vector3(3.4f, 0.03f, 0.62f), crimson);
        }
        // 上層フロア（北側バルコニー）
        Box(root, "UpperFloor", new Vector3(0f, 4.25f, 41.5f), new Vector3(30f, 0.5f, 6.5f), sand);
        Box(root, "UpperCarpet", new Vector3(0f, 4.53f, 41.5f), new Vector3(3.4f, 0.03f, 6.5f), crimson);
        // 上層手すり
        Box(root, "UpperRail", new Vector3(0f, 5.35f, 38.4f), new Vector3(30f, 0.14f, 0.14f), sandDark);
        for (int i = 0; i <= 24; i++)
            Box(root, "UpperBaluster", new Vector3(-14.4f + i * 1.2f, 4.95f, 38.4f),
                new Vector3(0.12f, 0.8f, 0.12f), sandDark);
        // 上層奥の太柱＋柱頭火鉢
        foreach (float x in new[] { -11f, -5.5f, 5.5f, 11f })
        {
            Box(root, "Pillar", new Vector3(x, 6f, 42.5f), new Vector3(1.4f, 12f, 1.4f), sandDark);
            Brazier(root, new Vector3(x, 8.6f, 41.2f), dark, flame, 1.3f);
        }
        // 帰還ポータル（上層中央）
        Box(root, "ExitPortal", new Vector3(0f, 6.1f, 43.8f), new Vector3(2.6f, 3.4f, 0.15f), portalGlow);
        AddText(root, "EXIT", new Vector3(0f, 8.2f, 43.6f), 0.05f, new Color(0.7f, 0.9f, 1f));

        // ===== 左右の側階段＋側バルコニー =====
        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * 12.8f;
            for (int i = 0; i < 15; i++)
            {
                float y = 0.15f + i * 0.3f;
                float z = 23.4f + i * 0.58f;
                Box(root, "SideStair", new Vector3(x, y - 0.15f, z),
                    new Vector3(3f, 0.3f + i * 0.3f, 0.62f), sand);
            }
            Box(root, "SideBalcony", new Vector3(x, 4.25f, 36f), new Vector3(3.4f, 0.5f, 7f), sand);
            Box(root, "SideRail", new Vector3(x - side * 1.6f, 5.35f, 36f),
                new Vector3(0.14f, 0.14f, 7f), sandDark);
            for (int i = 0; i <= 6; i++)
                Box(root, "SideBaluster", new Vector3(x - side * 1.6f, 4.95f, 32.8f + i * 1.05f),
                    new Vector3(0.12f, 0.8f, 0.12f), sandDark);
        }

        // ===== 埋葬壁龕（左右壁） =====
        foreach (float side in new[] { -1f, 1f })
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 6; i++)
                {
                    float y = 1.2f + row * 1.5f;
                    float z = 5f + i * 5.5f;
                    Box(root, "BurialNiche", new Vector3(side * 14.15f, y, z),
                        new Vector3(0.25f, 1f, 3.4f), dark);
                    Box(root, "BurialNicheTrim", new Vector3(side * 14.1f, y + 0.6f, z),
                        new Vector3(0.3f, 0.18f, 3.6f), sandDark);
                }

        // ===== 火鉢と松明 =====
        foreach (var pos in new[]
        {
            new Vector3(-4.5f, 0f, 13f), new Vector3(4.5f, 0f, 13f),
            new Vector3(-4.5f, 0f, 31f), new Vector3(4.5f, 0f, 31f),
            new Vector3(-10f, 0f, 22f), new Vector3(10f, 0f, 22f),
        })
        {
            Box(root, "BrazierStand", pos + new Vector3(0f, 0.5f, 0f),
                new Vector3(0.7f, 1f, 0.7f), sandDark);
            Brazier(root, pos + new Vector3(0f, 1.15f, 0f), dark, flame, 1f);
        }
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 5; i++)
            {
                float z = 4f + i * 9f;
                Box(root, "WallTorch", new Vector3(side * 14.1f, 3.4f, z),
                    new Vector3(0.16f, 0.6f, 0.16f), wood);
                var fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fire.name = "TorchFire";
                Destroy(fire.GetComponent<Collider>());
                fire.transform.SetParent(root, false);
                fire.transform.localPosition = new Vector3(side * 13.9f, 3.85f, z);
                fire.transform.localScale = new Vector3(0.36f, 0.5f, 0.36f);
                fire.GetComponent<Renderer>().material = flame;
            }

        // ===== 側通路の小部屋 =====
        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * 11f;
            // 小部屋の仕切り壁とアーチ開口
            Box(root, "SideRoomWall", new Vector3(x, 2.5f, 5f),
                new Vector3(7f, 5f, 0.6f), sand);
            Box(root, "SideRoomArch", new Vector3(x - side * 1.5f, 1.8f, 5.35f),
                new Vector3(2.2f, 3.6f, 0.2f), dark);
            Box(root, "SideRoomCarpet", new Vector3(x, 0.02f, 2.6f),
                new Vector3(2.4f, 0.03f, 4.5f), crimson);
        }

        // ===== 宝箱 =====
        Chest(root, new Vector3(-12.5f, 0f, 8f), wood, dark);
        Chest(root, new Vector3(12.5f, 0f, 30f), wood, dark);
        Chest(root, new Vector3(-8f, 4.5f, 41.5f), wood, dark);


        // ===== 追加エリア：窪みへの階段と下層通路 =====
        foreach (float side in new[] { -1f, 1f })
        {
            // 窪みへ降りる階段（左右）
            for (int i = 0; i < 6; i++)
            {
                float y = -0.13f - i * 0.27f;
                float x = side * (7.6f - i * 0.55f);
                Box(root, "PitStair", new Vector3(x, y - 0.9f, 22f),
                    new Vector3(0.6f, 1.8f, 2.6f), sand);
            }
            // 下層の側通路（窪みの南北）
            Box(root, "LowerCarpet", new Vector3(side * 4f, -1.53f, 22f),
                new Vector3(4f, 0.03f, 2.4f), crimson);
        }
        // 窪み中央台座の宝箱
        Chest(root, new Vector3(0f, -0.2f, 22f), wood, dark);

        // ===== 追加エリア：上層の側回廊（左右壁沿い） =====
        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * 12.8f;
            Box(root, "UpperSideWalk", new Vector3(x, 4.25f, 22f),
                new Vector3(3.4f, 0.5f, 21f), sand);
            Box(root, "UpperSideRail", new Vector3(x - side * 1.6f, 5.35f, 22f),
                new Vector3(0.14f, 0.14f, 21f), sandDark);
            for (int i = 0; i <= 16; i++)
                Box(root, "UpperSideBaluster",
                    new Vector3(x - side * 1.6f, 4.95f, 12f + i * 1.25f),
                    new Vector3(0.12f, 0.8f, 0.12f), sandDark);
            // 上層側回廊への南端階段
            for (int i = 0; i < 15; i++)
            {
                float y = 0.15f + i * 0.3f;
                float z = 3.2f + i * 0.58f;
                Box(root, "SouthStair", new Vector3(x, y - 0.15f, z),
                    new Vector3(3f, 0.3f + i * 0.3f, 0.62f), sand);
            }
        }
        // 上層側回廊の宝箱と敵
        Chest(root, new Vector3(-12.8f, 4.5f, 14f), wood, dark);
        SpawnEnemy(new Vector3(12.8f, 4.5f, 18f), false);
        SpawnEnemy(new Vector3(-12.8f, 4.5f, 26f), false);
        SpawnEnemy(new Vector3(0f, -1.55f, 18f), false);

        // ===== 敵配置 =====
        SpawnEnemy(new Vector3(-3f, 0f, 10f), false);
        SpawnEnemy(new Vector3(3f, 0f, 10f), false);
        SpawnEnemy(new Vector3(-9f, 0f, 22f), false);
        SpawnEnemy(new Vector3(9f, 0f, 22f), false);
        SpawnEnemy(new Vector3(0f, 0f, 33f), true);
        SpawnEnemy(new Vector3(-6f, 4.5f, 41f), false);
        SpawnEnemy(new Vector3(6f, 4.5f, 41f), true);
    }

    private void Brazier(Transform parent, Vector3 pos, Material dark, Material flame, float scale)
    {
        var bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bowl.name = "BrazierBowl";
        bowl.transform.SetParent(parent, false);
        bowl.transform.localPosition = pos;
        bowl.transform.localScale = new Vector3(1.1f, 0.4f, 1.1f) * scale;
        bowl.GetComponent<Renderer>().material = dark;
        var fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fire.name = "BrazierFire";
        Destroy(fire.GetComponent<Collider>());
        fire.transform.SetParent(parent, false);
        fire.transform.localPosition = pos + new Vector3(0f, 0.4f * scale, 0f);
        fire.transform.localScale = new Vector3(0.8f, 0.65f, 0.8f) * scale;
        fire.GetComponent<Renderer>().material = flame;
        var lg = new GameObject("BrazierLight");
        lg.transform.SetParent(parent, false);
        lg.transform.localPosition = pos + new Vector3(0f, 0.8f, 0f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.62f, 0.3f);
        l.range = 13f;
        l.intensity = 1.6f;
    }

    private void Chest(Transform parent, Vector3 pos, Material wood, Material dark)
    {
        Box(parent, "Chest", pos + new Vector3(0f, 0.4f, 0f), new Vector3(1.3f, 0.8f, 0.9f), wood);
        var lid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lid.name = "ChestLid";
        lid.transform.SetParent(parent, false);
        lid.transform.localPosition = pos + new Vector3(0f, 0.85f, 0f);
        lid.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        lid.transform.localScale = new Vector3(0.55f, 0.66f, 0.9f);
        lid.GetComponent<Renderer>().material = wood;
        foreach (float x in new[] { -0.45f, 0.45f })
            Box(parent, "ChestBand", pos + new Vector3(x, 0.55f, 0f),
                new Vector3(0.14f, 1.15f, 0.96f), dark);
        Box(parent, "ChestLock", pos + new Vector3(0f, 0.7f, 0.48f),
            new Vector3(0.2f, 0.28f, 0.08f),
            MakeMat(new Color(0.8f, 0.62f, 0.28f)));
    }


    private void SpawnEnemy(Vector3 localPos, bool elite)
    {
        Material blackMetal = MakeMat(new Color(0.16f, 0.14f, 0.2f));
        blackMetal.SetFloat("_Metallic", 0.6f);
        Material crimson = MakeMat(new Color(0.55f, 0.07f, 0.12f));
        Material eyeMat = MakeMat(new Color(1f, 0.2f, 0.25f));
        eyeMat.EnableKeyword("_EMISSION");
        eyeMat.SetColor("_EmissionColor", new Color(1f, 0.15f, 0.2f) * 2f);

        var enemyRoot = new GameObject("WretchedRogue");
        enemyRoot.transform.SetParent(root, false);
        enemyRoot.transform.localPosition = localPos;
        var body = new GameObject("Body").transform;
        body.SetParent(enemyRoot.transform, false);

        Transform MakeLimb(string name, Vector3 pivot, Vector3 size, Material mat)
        {
            var limb = new GameObject(name).transform;
            limb.SetParent(body, false);
            limb.localPosition = pivot;
            Box(limb, name + "Mesh", new Vector3(0f, -size.y / 2f, 0f), size, mat);
            return limb;
        }
        var legL = MakeLimb("LegL", new Vector3(-0.13f, 0.86f, 0f),
            new Vector3(0.16f, 0.84f, 0.2f), blackMetal);
        var legR = MakeLimb("LegR", new Vector3(0.13f, 0.86f, 0f),
            new Vector3(0.16f, 0.84f, 0.2f), blackMetal);
        Box(legL, "BootL", new Vector3(0f, -0.8f, 0.05f), new Vector3(0.18f, 0.12f, 0.32f), blackMetal);
        Box(legR, "BootR", new Vector3(0f, -0.8f, 0.05f), new Vector3(0.18f, 0.12f, 0.32f), blackMetal);
        Box(body, "Torso", new Vector3(0f, 1.18f, 0f), new Vector3(0.52f, 0.68f, 0.32f), blackMetal);
        var cape = Box(body, "Cape", new Vector3(0f, 1.05f, -0.24f),
            new Vector3(0.56f, 1.25f, 0.05f), crimson);
        cape.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
        var armL = MakeLimb("ArmL", new Vector3(-0.36f, 1.42f, 0f),
            new Vector3(0.15f, 0.62f, 0.17f), blackMetal);
        var armR = MakeLimb("ArmR", new Vector3(0.36f, 1.42f, 0f),
            new Vector3(0.15f, 0.62f, 0.17f), blackMetal);
        // 肩当て
        foreach (float ax in new[] { -0.36f, 0.36f })
        {
            var pauldron = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pauldron.name = "Pauldron";
            Destroy(pauldron.GetComponent<Collider>());
            pauldron.transform.SetParent(body, false);
            pauldron.transform.localPosition = new Vector3(ax, 1.46f, 0f);
            pauldron.transform.localScale = new Vector3(0.3f, 0.24f, 0.3f);
            pauldron.GetComponent<Renderer>().material = blackMetal;
        }
        // 短剣は右手に
        Box(armR, "Dagger", new Vector3(0.06f, -0.78f, 0.1f), new Vector3(0.04f, 0.45f, 0.02f),
            MakeMat(new Color(0.85f, 0.88f, 0.93f)));
        Box(armR, "DaggerGuard", new Vector3(0.06f, -0.58f, 0.1f), new Vector3(0.16f, 0.04f, 0.05f),
            MakeMat(new Color(0.8f, 0.62f, 0.28f)));
        // ベルトと胸の紋章
        Box(body, "Belt", new Vector3(0f, 0.88f, 0f), new Vector3(0.54f, 0.1f, 0.34f), crimson);
        Box(body, "Emblem", new Vector3(0f, 1.3f, 0.17f), new Vector3(0.16f, 0.22f, 0.03f), crimson);
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(body, false);
        head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
        head.transform.localScale = Vector3.one * 0.34f;
        head.GetComponent<Renderer>().material = blackMetal;
        foreach (float ex in new[] { -0.07f, 0.07f })
            Box(body, "Eye", new Vector3(ex, 1.74f, 0.15f), new Vector3(0.045f, 0.045f, 0.02f), eyeMat);
        // フード
        var hood = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hood.name = "Hood";
        Destroy(hood.GetComponent<Collider>());
        hood.transform.SetParent(body, false);
        hood.transform.localPosition = new Vector3(0f, 1.82f, -0.05f);
        hood.transform.localScale = new Vector3(0.44f, 0.42f, 0.44f);
        hood.GetComponent<Renderer>().material = crimson;

        var nameObj = new GameObject("HpText");
        nameObj.transform.SetParent(enemyRoot.transform, false);
        nameObj.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        var tm = nameObj.AddComponent<TextMesh>();
        var serif = Resources.Load<Font>("GameFont");
        if (serif != null)
        {
            tm.font = serif;
            nameObj.GetComponent<Renderer>().material = serif.material;
        }
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 48;
        tm.characterSize = 0.032f;
        tm.color = Color.white;
        tm.text = (elite ? "Elite Wretched Rogue\n300" : "Wretched Rogue\n100");

        var telegraph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        telegraph.name = "Telegraph";
        Destroy(telegraph.GetComponent<Collider>());
        telegraph.transform.SetParent(enemyRoot.transform, false);
        telegraph.transform.localPosition = new Vector3(0f, 2.15f, 0f);
        telegraph.transform.localScale = Vector3.one * 0.18f;
        var teleMat = MakeMat(new Color(1f, 0.25f, 0.2f));
        teleMat.EnableKeyword("_EMISSION");
        teleMat.SetColor("_EmissionColor", new Color(1f, 0.2f, 0.15f) * 2.2f);
        telegraph.GetComponent<Renderer>().material = teleMat;
        telegraph.SetActive(false);

        if (elite) body.localScale = Vector3.one * 1.18f;
        enemies.Add(new Enemy
        {
            hp = elite ? 300f : 100f,
            telegraph = telegraph,
            root = enemyRoot.transform,
            body = body,
            hpText = tm,
            home = localPos,
            renderers = enemyRoot.GetComponentsInChildren<Renderer>(),
            armL = armL,
            armR = armR,
            legL = legL,
            legR = legR,
        });
    }

    private void Update()
    {
        teleportCooldown -= Time.deltaTime;
        var cam = Camera.main;
        var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
        if (cam == null || origin == null) return;
        Vector3 camPos = cam.transform.position;

        // ロビーのDUNGEONS入口（-11, 60+13.5）→ダンジョン
        Vector3 entrance = new Vector3(-11f, 1.5f, 60f + 13.2f);
        if (teleportCooldown <= 0f && Vector3.Distance(camPos, entrance) < 1.6f)
        {
            Teleport(origin, cam, new Vector3(0f, 0f, DungeonZ + 3f));
            return;
        }
        // ダンジョン奥のEXIT→ロビー
        Vector3 exit = new Vector3(0f, 6.1f, DungeonZ + 43.2f);
        if (teleportCooldown <= 0f && Vector3.Distance(camPos, exit) < 1.8f)
        {
            Teleport(origin, cam, new Vector3(-11f, 0f, 60f + 10.5f));
            return;
        }

        UpdateEnemies(camPos);
    }

    private void Teleport(Unity.XR.CoreUtils.XROrigin origin, Camera cam, Vector3 target)
    {
        Vector3 offset = target - cam.transform.position;
        offset.y = 0f;
        origin.transform.position += offset;
        teleportCooldown = 2f;
        AudioManager.PlayGrab();
    }

    private void UpdateEnemies(Vector3 camPos)
    {
        var katana = FindObjectOfType<KatanaController>();
        foreach (var enemy in enemies)
        {
            if (enemy.hp <= 0f) continue;
            Vector3 pos = enemy.root.position;
            Vector3 toPlayer = camPos - pos;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            // 名前表示をカメラへ
            if (enemy.hpText != null)
            {
                Vector3 look = camPos - enemy.hpText.transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                    enemy.hpText.transform.rotation = Quaternion.LookRotation(-look, Vector3.up);
            }

            // 刀の当たり判定（刃先が近い＋速い）
            if (katana != null && katana.IsHeld && katana.TipSpeed > 2.5f)
            {
                var tip = katana.transform.position + katana.transform.forward * 0.7f;
                if (Vector3.Distance(tip, pos + Vector3.up * 1.2f) < 0.85f
                    && enemy.flashTimer <= 0f)
                {
                    float damage = Mathf.Min(80f, katana.TipSpeed * 6f);
                    enemy.hp -= damage;
                    enemy.flashTimer = 0.25f;
                    if (enemy.hpText != null)
                        enemy.hpText.text = "Wretched Rogue\n" + Mathf.Max(0f, enemy.hp).ToString("0");
                    AudioManager.PlayHit();
                    if (enemy.hp <= 0f)
                    {
                        enemy.body.localRotation = Quaternion.Euler(-85f, 0f, 0f);
                        enemy.body.localPosition = new Vector3(0f, 0.25f, 0f);
                        if (enemy.hpText != null) enemy.hpText.text = "";
                        var gm = GameManager.Instance;
                        if (gm != null)
                        {
                            gm.AddExp(25);
                            gm.AddGold(40);
                        }
                        continue;
                    }
                }
            }
            enemy.flashTimer -= Time.deltaTime;

            // 追跡と攻撃
            enemy.attackAnim = Mathf.Max(0f, enemy.attackAnim - Time.deltaTime * 2.2f);
            if (dist < 9f && dist > 1.35f)
            {
                Vector3 dir = toPlayer.normalized;
                enemy.root.position = pos + dir * 1.5f * Time.deltaTime;
                enemy.root.rotation = Quaternion.Slerp(enemy.root.rotation,
                    Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * 5f);
                enemy.walkPhase += Time.deltaTime * 7f;
                float swing = Mathf.Sin(enemy.walkPhase) * 38f;
                enemy.legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
                enemy.legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                enemy.armL.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 6f);
                enemy.armR.localRotation = Quaternion.Euler(swing * 0.8f, 0f, -6f);
                enemy.body.localPosition = new Vector3(0f,
                    Mathf.Abs(Mathf.Sin(enemy.walkPhase)) * 0.045f, 0f);
                enemy.body.localRotation = Quaternion.Euler(6f, 0f, 0f);
            }
            else if (dist <= 1.35f)
            {
                if (enemy.stunTimer > 0f)
                {
                    enemy.stunTimer -= Time.deltaTime;
                    enemy.body.localRotation = Quaternion.Euler(-12f, 0f,
                        Mathf.Sin(Time.time * 18f) * 5f);
                    enemy.armR.localRotation = Quaternion.Euler(30f, 0f, -30f);
                    enemy.armL.localRotation = Quaternion.Euler(30f, 0f, 30f);
                    continue;
                }
                enemy.attackCooldown -= Time.deltaTime;
                // 予備動作：攻撃の0.6秒前に光って振りかぶる
                if (enemy.windupTimer > 0f)
                {
                    enemy.windupTimer -= Time.deltaTime;
                    if (enemy.telegraph != null)
                    {
                        enemy.telegraph.SetActive(true);
                        float pulse = 0.16f + Mathf.Sin(Time.time * 24f) * 0.05f;
                        enemy.telegraph.transform.localScale = Vector3.one * pulse;
                    }
                    enemy.armR.localRotation = Quaternion.Euler(-165f, 0f, -12f);
                    enemy.body.localRotation = Quaternion.Euler(-8f, 0f, 0f);
                    if (enemy.windupTimer <= 0f)
                    {
                        if (enemy.telegraph != null) enemy.telegraph.SetActive(false);
                        enemy.attackAnim = 1f;
                        enemy.attackCooldown = 1.6f;
                        var stats2 = PlayerStats.Instance;
                        if (stats2 != null && dist <= 1.7f)
                        {
                            bool parried = stats2.IsGuarding
                                && Time.time - stats2.GuardStartedAt < 0.35f;
                            if (parried)
                            {
                                enemy.hp -= 30f;
                                enemy.stunTimer = 0.8f;
                                enemy.root.position -= toPlayer.normalized * 0.7f;
                                if (enemy.hpText != null)
                                    enemy.hpText.text = "PARRIED!\n"
                                        + Mathf.Max(0f, enemy.hp).ToString("0");
                                AudioManager.PlayIaido();
                                SpawnParryEffect(pos + Vector3.up * 1.3f);
                                if (enemy.hp <= 0f)
                                {
                                    enemy.body.localRotation = Quaternion.Euler(-85f, 0f, 0f);
                                    enemy.body.localPosition = new Vector3(0f, 0.25f, 0f);
                                    if (enemy.hpText != null) enemy.hpText.text = "";
                                }
                            }
                            else
                            {
                                stats2.TakeDamage(12f);
                                AudioManager.PlayHit();
                            }
                        }
                    }
                    continue;
                }
                // 攻撃モーション：振りかぶって振り下ろす
                float a = enemy.attackAnim;
                float armPitch = a > 0.55f
                    ? Mathf.Lerp(-160f, -40f, (a - 0.55f) / 0.45f)
                    : Mathf.Lerp(35f, -160f, a / 0.55f);
                if (a <= 0f) armPitch = -25f + Mathf.Sin(Time.time * 3f) * 8f;
                enemy.armR.localRotation = Quaternion.Euler(armPitch, 0f, -10f);
                enemy.armL.localRotation = Quaternion.Euler(15f, 0f, 12f);
                enemy.legL.localRotation = Quaternion.Euler(14f, 0f, 0f);
                enemy.legR.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                enemy.body.localRotation = Quaternion.Euler(
                    a > 0f ? Mathf.Sin(a * Mathf.PI) * 16f : 4f, 0f, 0f);
                if (enemy.attackCooldown <= 0f)
                {
                    enemy.windupTimer = 0.6f;
                }
            }
        }
    }

    private void SpawnParryEffect(Vector3 pos)
    {
        var fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fx.name = "ParryEffect";
        Destroy(fx.GetComponent<Collider>());
        fx.transform.position = pos;
        fx.transform.localScale = Vector3.one * 0.3f;
        var mat = MakeMat(new Color(0.6f, 0.9f, 1f));
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(0.5f, 0.85f, 1f) * 2.5f);
        mat.SetFloat("_Mode", 3f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.renderQueue = 3000;
        var c = mat.color; c.a = 0.85f; mat.color = c;
        fx.GetComponent<Renderer>().material = mat;
        StartCoroutine(ParryFxRoutine(fx, mat));
        // 火花
        for (int i = 0; i < 10; i++)
        {
            var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "ParrySpark";
            Destroy(spark.GetComponent<Collider>());
            spark.transform.position = pos;
            spark.transform.localScale = Vector3.one * 0.05f;
            spark.GetComponent<Renderer>().material = mat;
            Vector3 vel = Random.onUnitSphere * Random.Range(1.5f, 3f);
            StartCoroutine(SparkRoutine(spark, vel));
        }
    }

    private System.Collections.IEnumerator ParryFxRoutine(GameObject fx, Material mat)
    {
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            float k = t / 0.35f;
            fx.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.6f, k);
            var c = mat.color; c.a = 0.85f * (1f - k); mat.color = c;
            yield return null;
        }
        Destroy(fx);
    }

    private System.Collections.IEnumerator SparkRoutine(GameObject spark, Vector3 vel)
    {
        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            vel += Vector3.down * 4f * Time.deltaTime;
            spark.transform.position += vel * Time.deltaTime;
            yield return null;
        }
        Destroy(spark);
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

    private static void AddText(Transform parent, string text, Vector3 pos, float size, Color color)
    {
        var go = new GameObject("Text_" + text);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var tm = go.AddComponent<TextMesh>();
        var serif = Resources.Load<Font>("GameFont");
        if (serif != null)
        {
            tm.font = serif;
            go.GetComponent<Renderer>().material = serif.material;
        }
        tm.text = text;
        tm.fontSize = 48;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
    }
}
