using System.Collections.Generic;
using UnityEngine;

/// <summary>ロビーのNPC騎士たち：鎧・兜・羽根飾り・マント・剣盾、待機モーションと巡回。</summary>
public class NpcKnights : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("NpcKnights");
        go.AddComponent<NpcKnights>();
    }

    private class Npc
    {
        public Transform root;
        public Transform body;
        public Vector3 home;
        public Vector3 patrolTarget;
        public bool patrol;
        public float phase;
        public float speed;
    }

    private readonly List<Npc> npcs = new List<Npc>();
    private Transform lobbyRoot;

    private void Start()
    {
        lobbyRoot = new GameObject("NpcArea").transform;
        lobbyRoot.position = new Vector3(0f, 0f, 60f);

        Spawn(new Vector3(-9f, 0f, 4.6f), 180f, "Shopkeeper", false,
            new Color(0.55f, 0.07f, 0.12f));
        Spawn(new Vector3(9f, 0f, 4.4f), 180f, "Quest Master", false,
            new Color(0.2f, 0.35f, 0.7f));
        Spawn(new Vector3(-3f, 0f, 10.5f), 180f, "Dungeon Guard", false,
            new Color(0.12f, 0.12f, 0.16f));
        Spawn(new Vector3(3.4f, 0f, 10.5f), 180f, "Dungeon Guard", false,
            new Color(0.12f, 0.12f, 0.16f));
        Spawn(new Vector3(-6f, 0f, -2f), 90f, "Knight", true,
            new Color(0.55f, 0.07f, 0.12f));
        Spawn(new Vector3(6f, 0f, 2f), -90f, "Knight", true,
            new Color(0.2f, 0.35f, 0.7f));
        Spawn(new Vector3(0f, 0f, -8f), 0f, "Wanderer", true,
            new Color(0.25f, 0.45f, 0.3f));
        Spawn(new Vector3(-11f, 0f, -6f), 45f, "Blacksmith", false,
            new Color(0.45f, 0.3f, 0.15f));
    }

    private void Spawn(Vector3 pos, float yaw, string name, bool patrol, Color accent)
    {
        Material blackMetal = MakeMat(new Color(0.14f, 0.14f, 0.18f));
        blackMetal.SetFloat("_Metallic", 0.75f);
        blackMetal.SetFloat("_Glossiness", 0.55f);
        Material accentMat = MakeMat(accent);
        Material gold = MakeMat(new Color(0.8f, 0.62f, 0.28f));
        gold.SetFloat("_Metallic", 0.9f);
        Material skin = MakeMat(new Color(0.95f, 0.8f, 0.68f));

        var root = new GameObject("NPC_" + name);
        root.transform.SetParent(lobbyRoot, false);
        root.transform.localPosition = pos;
        root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var body = new GameObject("Body").transform;
        body.SetParent(root.transform, false);

        // 脚
        foreach (float lx in new[] { -0.13f, 0.13f })
        {
            AddBox(body, "Leg", new Vector3(lx, 0.42f, 0f), new Vector3(0.16f, 0.84f, 0.2f), blackMetal);
            AddBox(body, "Boot", new Vector3(lx, 0.06f, 0.05f), new Vector3(0.18f, 0.12f, 0.32f), blackMetal);
        }
        // 胴鎧＋ベルト
        AddBox(body, "Torso", new Vector3(0f, 1.18f, 0f), new Vector3(0.52f, 0.68f, 0.32f), blackMetal);
        AddBox(body, "ChestTrim", new Vector3(0f, 1.32f, 0.17f), new Vector3(0.4f, 0.08f, 0.03f), gold);
        AddBox(body, "Belt", new Vector3(0f, 0.86f, 0f), new Vector3(0.54f, 0.1f, 0.34f), accentMat);
        // マント
        var cape = AddBox(body, "Cape", new Vector3(0f, 1.05f, -0.24f),
            new Vector3(0.56f, 1.25f, 0.05f), accentMat);
        cape.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
        // 肩当て＋腕
        foreach (float ax in new[] { -0.36f, 0.36f })
        {
            var pauldron = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pauldron.name = "Pauldron";
            Destroy(pauldron.GetComponent<Collider>());
            pauldron.transform.SetParent(body, false);
            pauldron.transform.localPosition = new Vector3(ax, 1.46f, 0f);
            pauldron.transform.localScale = new Vector3(0.3f, 0.24f, 0.3f);
            pauldron.GetComponent<Renderer>().material = blackMetal;
            AddBox(body, "Arm", new Vector3(ax, 1.08f, 0f), new Vector3(0.15f, 0.62f, 0.17f), blackMetal);
            AddBox(body, "Gauntlet", new Vector3(ax, 0.74f, 0f), new Vector3(0.16f, 0.14f, 0.18f), gold);
        }
        // 剣（右手）と盾（左腕）
        AddBox(body, "SwordBlade", new Vector3(0.42f, 0.35f, 0.06f),
            new Vector3(0.05f, 0.85f, 0.02f), MakeMat(new Color(0.85f, 0.88f, 0.93f)));
        AddBox(body, "SwordGuard", new Vector3(0.42f, 0.8f, 0.06f),
            new Vector3(0.2f, 0.04f, 0.05f), gold);
        AddBox(body, "Shield", new Vector3(-0.48f, 1.05f, 0.1f),
            new Vector3(0.08f, 0.72f, 0.52f), blackMetal);
        AddBox(body, "ShieldEmblem", new Vector3(-0.53f, 1.1f, 0.1f),
            new Vector3(0.03f, 0.3f, 0.3f), accentMat);
        // 頭＋兜＋羽根飾り
        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(body, false);
        head.transform.localPosition = new Vector3(0f, 1.72f, 0f);
        head.transform.localScale = Vector3.one * 0.34f;
        head.GetComponent<Renderer>().material = skin;
        var helm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        helm.name = "Helmet";
        Destroy(helm.GetComponent<Collider>());
        helm.transform.SetParent(body, false);
        helm.transform.localPosition = new Vector3(0f, 1.8f, -0.03f);
        helm.transform.localScale = new Vector3(0.4f, 0.36f, 0.4f);
        helm.GetComponent<Renderer>().material = blackMetal;
        AddBox(body, "Visor", new Vector3(0f, 1.7f, 0.16f), new Vector3(0.26f, 0.05f, 0.05f),
            MakeMat(new Color(0.05f, 0.05f, 0.07f)));
        var plume = AddBox(body, "Plume", new Vector3(0f, 2.02f, -0.08f),
            new Vector3(0.06f, 0.22f, 0.5f), accentMat);
        plume.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

        // 名前プレート
        var nameObj = new GameObject("NamePlate");
        nameObj.transform.SetParent(root.transform, false);
        nameObj.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        var tm = nameObj.AddComponent<TextMesh>();
        var serif = Resources.Load<Font>("GameFont");
        if (serif != null)
        {
            tm.font = serif;
            nameObj.GetComponent<Renderer>().material = serif.material;
        }
        tm.text = name;
        tm.fontSize = 48;
        tm.characterSize = 0.03f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(1f, 0.9f, 0.6f);

        npcs.Add(new Npc
        {
            root = root.transform,
            body = body,
            home = pos,
            patrolTarget = pos,
            patrol = patrol,
            phase = Random.Range(0f, 6.28f),
            speed = Random.Range(0.55f, 0.85f),
        });
    }

    private void Update()
    {
        var cam = Camera.main;
        foreach (var npc in npcs)
        {
            float t = Time.time + npc.phase;
            // 待機：呼吸と微妙な揺れ
            npc.body.localPosition = new Vector3(0f, Mathf.Sin(t * 1.6f) * 0.015f, 0f);
            npc.body.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.5f) * 4f, 0f);

            if (npc.patrol)
            {
                Vector3 pos = npc.root.localPosition;
                Vector3 to = npc.patrolTarget - pos;
                to.y = 0f;
                if (to.magnitude < 0.3f)
                {
                    npc.patrolTarget = npc.home + new Vector3(
                        Random.Range(-5f, 5f), 0f, Random.Range(-4f, 4f));
                }
                else
                {
                    Vector3 dir = to.normalized;
                    npc.root.localPosition = pos + dir * npc.speed * Time.deltaTime;
                    Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                    npc.root.localRotation = Quaternion.Slerp(
                        npc.root.localRotation, targetRot, Time.deltaTime * 3f);
                    // 歩行の上下動
                    npc.body.localPosition += new Vector3(0f,
                        Mathf.Abs(Mathf.Sin(Time.time * 7f + npc.phase)) * 0.04f, 0f);
                }
            }

            // 名前プレートをカメラへ向ける
            if (cam != null)
            {
                var plate = npc.root.Find("NamePlate");
                if (plate != null)
                {
                    Vector3 look = cam.transform.position - plate.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.01f)
                        plate.rotation = Quaternion.LookRotation(-look, Vector3.up);
                }
            }
        }
    }

    private static Material MakeMat(Color color)
    {
        var mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        return mat;
    }

    private static GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = mat;
        return go;
    }
}
