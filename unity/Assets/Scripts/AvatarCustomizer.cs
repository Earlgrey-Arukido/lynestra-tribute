using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// ロビー奥の鏡＋ロッカー。ロッカーに触れるとカスタマイズパネルが開き、
/// 色テーマ（騎士／おるたなっち）・肌色・髪型・インナー色・顔を変更できる。
/// 鏡はアバターの分身が向かい合って同じ姿勢を取る疑似ミラー。
/// </summary>
public class AvatarCustomizer : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("AvatarCustomizer");
        go.AddComponent<AvatarCustomizer>();
    }

    private static readonly Color[] SkinTones =
    {
        new Color(1f, 0.87f, 0.75f), new Color(0.95f, 0.76f, 0.62f),
        new Color(0.8f, 0.58f, 0.42f), new Color(0.55f, 0.38f, 0.28f),
        new Color(0.95f, 0.97f, 1f),
    };
    private static readonly Color[] InnerColors =
    {
        new Color(0.16f, 0.16f, 0.2f), new Color(0.55f, 0.07f, 0.12f),
        new Color(0.25f, 0.55f, 1f), new Color(0.95f, 0.97f, 1f),
        new Color(0.2f, 0.5f, 0.3f), new Color(0.45f, 0.3f, 0.7f),
    };
    private static readonly string[] HairNames = { "None", "Short", "Long", "Twin", "Spiky" };
    private static readonly string[] FaceNames = { "Normal", "Smile", "Serious", "Sleepy" };

    private int skinIndex;
    private int innerIndex;
    private int hairIndex = 1;
    private int faceIndex;
    private bool alternaTheme;

    private Transform lobbyRoot;
    private Transform mirrorAvatar;
    private Camera mirrorCamera;
    private RenderTexture mirrorTexture;
    private Renderer mirrorGlassRenderer;
    private Transform mirrorHead;
    private GameObject panel;
    private TextMesh panelText;
    private float touchCooldown;
    private Transform[] buttons = new Transform[5];
    private static readonly string[] ButtonLabels =
        { "THEME", "SKIN", "HAIR", "INNER", "FACE" };

    private void Start()
    {
        BuildLockerAndMirror();
        ApplyCustomization();
        SetupRealMirror();
    }

    private void BuildLockerAndMirror()
    {
        lobbyRoot = new GameObject("LockerArea").transform;
        lobbyRoot.position = new Vector3(0f, 0f, 60f);

        Material darkMetal = MakeMat(new Color(0.2f, 0.22f, 0.28f));
        darkMetal.SetFloat("_Metallic", 0.7f);
        darkMetal.SetFloat("_Glossiness", 0.5f);
        Material gold = MakeMat(new Color(0.8f, 0.62f, 0.28f));
        Material mirrorMat = MakeMat(new Color(0.75f, 0.85f, 0.95f));
        mirrorMat.SetFloat("_Metallic", 1f);
        mirrorMat.SetFloat("_Glossiness", 0.95f);

        // 鏡（ロビー奥、-Z側）
        AddBox(lobbyRoot, "MirrorFrame", new Vector3(-3f, 1.5f, -12.8f),
            new Vector3(2.2f, 3f, 0.15f), gold);
        AddBox(lobbyRoot, "MirrorGlass", new Vector3(-3f, 1.5f, -12.7f),
            new Vector3(1.9f, 2.7f, 0.05f), mirrorMat);
        AddText(lobbyRoot, "MIRROR", new Vector3(-3f, 3.3f, -12.6f), 0.04f,
            new Color(0.8f, 0.9f, 1f));

        // 鏡の分身アバター
        mirrorAvatar = new GameObject("MirrorAvatar").transform;
        mirrorAvatar.SetParent(lobbyRoot, false);
        mirrorAvatar.localPosition = new Vector3(-3f, 0f, -12.2f);
        mirrorHead = AddSphere(mirrorAvatar, "MirrorHead", new Vector3(0f, 1.55f, 0f), 0.22f,
            MakeMat(SkinTones[0]));
        AddBox(mirrorAvatar, "MirrorTorso", new Vector3(0f, 1.05f, 0f),
            new Vector3(0.42f, 0.55f, 0.24f), MakeMat(InnerColors[0]));

        // ロッカー3台
        for (int i = 0; i < 3; i++)
        {
            float x = 1.5f + i * 1.1f;
            AddBox(lobbyRoot, "Locker" + i, new Vector3(x, 1.05f, -12.8f),
                new Vector3(0.95f, 2.1f, 0.5f), darkMetal);
            AddBox(lobbyRoot, "LockerDoor" + i, new Vector3(x, 1.05f, -12.53f),
                new Vector3(0.8f, 1.95f, 0.04f), MakeMat(new Color(0.3f, 0.34f, 0.42f)));
            AddBox(lobbyRoot, "LockerHandle" + i, new Vector3(x + 0.28f, 1.05f, -12.48f),
                new Vector3(0.05f, 0.3f, 0.05f), gold);
            for (int v = 0; v < 3; v++)
                AddBox(lobbyRoot, "LockerVent", new Vector3(x, 1.75f - v * 0.12f, -12.5f),
                    new Vector3(0.5f, 0.04f, 0.02f), darkMetal);
        }
        AddText(lobbyRoot, "LOCKER - touch to customize", new Vector3(2.6f, 2.45f, -12.5f),
            0.032f, new Color(1f, 0.85f, 0.5f));

        // カスタマイズパネル（最初は非表示）
        panel = new GameObject("CustomizePanel");
        panel.transform.SetParent(lobbyRoot, false);
        panel.transform.localPosition = new Vector3(0f, 1.6f, -11.2f);
        AddBox(panel.transform, "PanelBack", Vector3.zero, new Vector3(2.4f, 1.5f, 0.06f),
            MakeMat(new Color(0.08f, 0.09f, 0.14f)));
        var textObj = new GameObject("PanelText");
        textObj.transform.SetParent(panel.transform, false);
        textObj.transform.localPosition = new Vector3(0f, 0.45f, 0.06f);
        panelText = textObj.AddComponent<TextMesh>();
        panelText.anchor = TextAnchor.MiddleCenter;
        panelText.alignment = TextAlignment.Center;
        panelText.fontSize = 48;
        panelText.characterSize = 0.028f;
        panelText.color = Color.white;
        textObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var serif = Resources.Load<Font>("GameFont");
        if (serif != null)
        {
            panelText.font = serif;
            textObj.GetComponent<Renderer>().material = serif.material;
        }
        for (int i = 0; i < buttons.Length; i++)
        {
            float x = -0.96f + i * 0.48f;
            var btn = AddBox(panel.transform, "Button" + i, new Vector3(x, -0.35f, 0.08f),
                new Vector3(0.42f, 0.42f, 0.08f), MakeMat(new Color(0.25f, 0.3f, 0.45f)));
            buttons[i] = btn.transform;
            AddText(panel.transform, ButtonLabels[i], new Vector3(x, -0.68f, 0.08f), 0.026f,
                Color.white);
        }
        panel.SetActive(false);
    }


    private void SetupRealMirror()
    {
        var glass = lobbyRoot.Find("MirrorGlass");
        if (glass == null) return;
        // ガラスをクアッドに差し替え（UVが素直）
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "MirrorGlassQuad";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(lobbyRoot, false);
        quad.transform.localPosition = new Vector3(-3f, 1.5f, -12.68f);
        quad.transform.localScale = new Vector3(1.9f, 2.7f, 1f);
        glass.gameObject.SetActive(false);
        mirrorGlassRenderer = quad.GetComponent<Renderer>();

        mirrorTexture = new RenderTexture(1024, 1024, 16);
        var camObj = new GameObject("MirrorCamera");
        mirrorCamera = camObj.AddComponent<Camera>();
        mirrorCamera.targetTexture = mirrorTexture;
        mirrorCamera.nearClipPlane = 0.03f;
        mirrorCamera.farClipPlane = 80f;
        mirrorCamera.enabled = false;
        // 自分の頭・髪・顔（レイヤー30）も鏡には映す
        mirrorCamera.cullingMask = ~0;

        var mat = new Material(Shader.Find("Unlit/Texture"));
        mat.mainTexture = mirrorTexture;
        mirrorGlassRenderer.material = mat;
        if (mirrorAvatar != null) mirrorAvatar.gameObject.SetActive(false);
    }

    private void RenderMirror()
    {
        if (mirrorCamera == null || mirrorGlassRenderer == null) return;
        var cam = Camera.main;
        if (cam == null) return;

        // 鏡平面：中心と法線（プラザ側＝+Z向き）
        Vector3 planePos = mirrorGlassRenderer.transform.position;
        Vector3 planeNormal = lobbyRoot.forward;
        float side = Vector3.Dot(cam.transform.position - planePos, planeNormal);
        if (side < 0.05f || side > 8f) return;

        // カメラを鏡平面で反転
        Vector3 reflectedPos = cam.transform.position - planeNormal * 2f * side;
        Vector3 reflectedForward = Vector3.Reflect(cam.transform.forward, planeNormal);
        Vector3 reflectedUp = Vector3.Reflect(cam.transform.up, planeNormal);
        mirrorCamera.transform.position = reflectedPos;
        mirrorCamera.transform.rotation = Quaternion.LookRotation(reflectedForward, reflectedUp);
        mirrorCamera.fieldOfView = cam.fieldOfView;
        mirrorCamera.aspect = 1.9f / 2.7f;

        // 鏡より後ろを描かない斜めフラスタム
        Vector4 clipPlane = new Vector4(planeNormal.x, planeNormal.y, planeNormal.z,
            -Vector3.Dot(planeNormal, planePos));
        Matrix4x4 view = mirrorCamera.worldToCameraMatrix;
        Vector4 clipCam = Matrix4x4.Transpose(Matrix4x4.Inverse(view)) * clipPlane;
        mirrorCamera.projectionMatrix = cam.CalculateObliqueMatrix(clipCam);

        // 反射で裏返るポリゴンの向きを補正
        GL.invertCulling = true;
        mirrorCamera.Render();
        GL.invertCulling = false;
    }

    private void Update()
    {
        RenderMirror();
        touchCooldown -= Time.deltaTime;
        var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
        if (origin == null) return;

        // 鏡の分身：プレイヤーが鏡前に来たら向かい合う
        var cam = Camera.main;
        if (cam != null && mirrorAvatar != null)
        {
            Vector3 mirrorWorld = lobbyRoot.TransformPoint(new Vector3(-3f, 0f, -12.8f));
            float dist = Vector3.Distance(cam.transform.position, mirrorWorld);
            mirrorAvatar.gameObject.SetActive(dist < 4f);
            if (dist < 4f)
            {
                Vector3 local = lobbyRoot.InverseTransformPoint(cam.transform.position);
                mirrorAvatar.localPosition = new Vector3(-3f, 0f, -12.2f);
                mirrorHead.localPosition = new Vector3(
                    Mathf.Clamp(local.x + 3f, -0.5f, 0.5f) * 0.6f,
                    Mathf.Clamp(cam.transform.position.y, 1.1f, 1.9f), 0f);
            }
        }

        // ロッカーに手が触れたらパネル開閉
        foreach (XRNode node in new[] { XRNode.LeftHand, XRNode.RightHand })
        {
            if (!TryGetHand(origin, node, out Vector3 handPos)) continue;
            Vector3 lockerWorld = lobbyRoot.TransformPoint(new Vector3(2.6f, 1.2f, -12.5f));
            if (touchCooldown <= 0f && Vector3.Distance(handPos, lockerWorld) < 0.55f)
            {
                panel.SetActive(!panel.activeSelf);
                touchCooldown = 0.8f;
                RefreshPanelText();
            }
            if (panel.activeSelf && touchCooldown <= 0f)
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    if (Vector3.Distance(handPos, buttons[i].position) < 0.22f)
                    {
                        OnButton(i);
                        touchCooldown = 0.5f;
                        break;
                    }
                }
            }
        }
    }

    private void OnButton(int index)
    {
        switch (index)
        {
            case 0:
                alternaTheme = !alternaTheme;
                if (alternaTheme) { skinIndex = 4; innerIndex = 3; }
                else { skinIndex = 0; innerIndex = 0; }
                break;
            case 1: skinIndex = (skinIndex + 1) % SkinTones.Length; break;
            case 2: hairIndex = (hairIndex + 1) % HairNames.Length; break;
            case 3: innerIndex = (innerIndex + 1) % InnerColors.Length; break;
            case 4: faceIndex = (faceIndex + 1) % FaceNames.Length; break;
        }
        ApplyCustomization();
        RefreshPanelText();
    }

    private void RefreshPanelText()
    {
        if (panelText == null) return;
        panelText.text = "CUSTOMIZE\n"
            + "Theme: " + (alternaTheme ? "ALTERNA" : "Knight") + "  Skin: " + (skinIndex + 1)
            + "  Hair: " + HairNames[hairIndex] + "\n"
            + "Inner: " + (innerIndex + 1) + "  Face: " + FaceNames[faceIndex];
    }

    private void ApplyCustomization()
    {
        var avatar = FindObjectOfType<AvatarPlaceholder>();
        if (avatar == null) return;
        avatar.ApplyLook(SkinTones[skinIndex], InnerColors[innerIndex],
            hairIndex, faceIndex, alternaTheme);
        if (mirrorHead != null)
            mirrorHead.GetComponent<Renderer>().material.color = SkinTones[skinIndex];
        var torso = mirrorAvatar != null ? mirrorAvatar.Find("MirrorTorso") : null;
        if (torso != null)
            torso.GetComponent<Renderer>().material.color = InnerColors[innerIndex];
    }

    private bool TryGetHand(Unity.XR.CoreUtils.XROrigin origin, XRNode node, out Vector3 pos)
    {
        pos = Vector3.zero;
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return false;
        if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 local)) return false;
        pos = origin.transform.TransformPoint(local);
        return true;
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

    private static Transform AddSphere(Transform parent, string name, Vector3 pos, float size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * size;
        go.GetComponent<Renderer>().material = mat;
        return go.transform;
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
