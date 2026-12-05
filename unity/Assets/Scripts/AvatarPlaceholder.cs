using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// 仮アバター：頭＋上半身＋黒い騎士の篭手（指が曲がる）。
/// グリップで中指〜小指、トリガーで人差し指、親指はグリップ連動。
/// </summary>
public class AvatarPlaceholder : MonoBehaviour
{
    private Transform cameraTransform;
    private Transform headObj;
    private Transform torsoObj;
    private GauntletHand leftGauntlet;
    private GauntletHand rightGauntlet;

    private class GauntletHand
    {
        public Transform root;
        public List<Transform> fingerBases = new List<Transform>();
        public List<Transform> fingerTips = new List<Transform>();
        public Transform thumbBase;
        public Transform thumbTip;
        public float curl;
        public float indexCurl;
    }

    private void Start()
    {
        Material white = MakeMaterial(new Color(0.95f, 0.97f, 1f));
        Material blue = MakeMaterial(new Color(0.25f, 0.55f, 1f));

        headObj = MakePrimitive(PrimitiveType.Sphere, "AvatarHead", white, 0.2f);
        torsoObj = MakePrimitive(PrimitiveType.Cylinder, "AvatarTorso", blue, 1f);
        torsoObj.localScale = new Vector3(0.3f, 0.2f, 0.19f);
        leftGauntlet = BuildGauntlet("GauntletL", true);
        rightGauntlet = BuildGauntlet("GauntletR", false);
    }

    private GauntletHand BuildGauntlet(string name, bool isLeft)
    {
        Material blackMetal = MakeMaterial(new Color(0.13f, 0.13f, 0.16f));
        blackMetal.SetFloat("_Metallic", 0.75f);
        blackMetal.SetFloat("_Glossiness", 0.55f);
        Material crimson = MakeMaterial(new Color(0.55f, 0.07f, 0.12f));
        Material gold = MakeMaterial(new Color(0.8f, 0.62f, 0.28f));
        gold.SetFloat("_Metallic", 0.9f);
        gold.SetFloat("_Glossiness", 0.7f);

        var hand = new GauntletHand();
        var root = new GameObject(name);
        hand.root = root.transform;
        float side = isLeft ? 1f : -1f;

        // 手のひら＋甲プレート＋カフ
        AddBox(hand.root, "Palm", Vector3.zero, new Vector3(0.085f, 0.035f, 0.1f), blackMetal);
        AddBox(hand.root, "KnucklePlate", new Vector3(0f, 0.022f, 0.03f),
            new Vector3(0.09f, 0.018f, 0.05f), blackMetal);
        AddBox(hand.root, "CrimsonTrim", new Vector3(0f, 0.032f, 0.03f),
            new Vector3(0.092f, 0.006f, 0.012f), crimson);
        var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuff.name = "Cuff";
        Destroy(cuff.GetComponent<Collider>());
        cuff.transform.SetParent(hand.root, false);
        cuff.transform.localPosition = new Vector3(0f, 0f, -0.085f);
        cuff.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cuff.transform.localScale = new Vector3(0.105f, 0.045f, 0.105f);
        cuff.GetComponent<Renderer>().material = blackMetal;
        var cuffTrim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuffTrim.name = "CuffTrim";
        Destroy(cuffTrim.GetComponent<Collider>());
        cuffTrim.transform.SetParent(hand.root, false);
        cuffTrim.transform.localPosition = new Vector3(0f, 0f, -0.115f);
        cuffTrim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        cuffTrim.transform.localScale = new Vector3(0.11f, 0.012f, 0.11f);
        cuffTrim.GetComponent<Renderer>().material = gold;

        // 指4本（2関節）
        float[] fingerX = { -0.033f, -0.011f, 0.011f, 0.033f };
        float[] fingerLen = { 0.042f, 0.048f, 0.045f, 0.036f };
        for (int i = 0; i < 4; i++)
        {
            var baseJoint = new GameObject("Finger" + i);
            baseJoint.transform.SetParent(hand.root, false);
            baseJoint.transform.localPosition = new Vector3(fingerX[i] * side, 0f, 0.05f);
            AddBox(baseJoint.transform, "Seg1", new Vector3(0f, 0f, fingerLen[i] / 2f),
                new Vector3(0.018f, 0.02f, fingerLen[i]), blackMetal);
            var tipJoint = new GameObject("FingerTip" + i);
            tipJoint.transform.SetParent(baseJoint.transform, false);
            tipJoint.transform.localPosition = new Vector3(0f, 0f, fingerLen[i]);
            AddBox(tipJoint.transform, "Seg2", new Vector3(0f, 0f, fingerLen[i] * 0.35f),
                new Vector3(0.016f, 0.018f, fingerLen[i] * 0.7f), blackMetal);
            // 爪（金）
            AddBox(tipJoint.transform, "Claw", new Vector3(0f, 0.004f, fingerLen[i] * 0.78f),
                new Vector3(0.014f, 0.008f, 0.018f), gold);
            hand.fingerBases.Add(baseJoint.transform);
            hand.fingerTips.Add(tipJoint.transform);
        }

        // 親指
        var thumb = new GameObject("Thumb");
        thumb.transform.SetParent(hand.root, false);
        thumb.transform.localPosition = new Vector3(0.045f * side, -0.005f, 0.015f);
        thumb.transform.localRotation = Quaternion.Euler(0f, 40f * side, 0f);
        AddBox(thumb.transform, "ThumbSeg1", new Vector3(0f, 0f, 0.02f),
            new Vector3(0.02f, 0.022f, 0.04f), blackMetal);
        var thumbTip = new GameObject("ThumbTip");
        thumbTip.transform.SetParent(thumb.transform, false);
        thumbTip.transform.localPosition = new Vector3(0f, 0f, 0.04f);
        AddBox(thumbTip.transform, "ThumbSeg2", new Vector3(0f, 0f, 0.014f),
            new Vector3(0.018f, 0.02f, 0.028f), blackMetal);
        hand.thumbBase = thumb.transform;
        hand.thumbTip = thumbTip.transform;

        return hand;
    }

    private void LateUpdate()
    {
        if (cameraTransform == null)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cameraTransform = cam.transform;
                cam.cullingMask &= ~(1 << 30);
            }
        }
        UpdateHand(leftGauntlet, XRNode.LeftHand);
        UpdateHand(rightGauntlet, XRNode.RightHand);

        if (cameraTransform == null) return;
        Vector3 headPos = cameraTransform.position;
        Quaternion headRot = cameraTransform.rotation;
        headObj.position = headPos + headRot * new Vector3(0f, -0.05f, -0.05f);
        headObj.rotation = headRot;

        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = transform.forward;
        forward.Normalize();
        torsoObj.position = new Vector3(headPos.x, headPos.y - 0.52f, headPos.z) - forward * 0.06f;
        torsoObj.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    private void UpdateHand(GauntletHand hand, XRNode node)
    {
        if (hand == null) return;
        if (!TryGetHandPose(node, out Vector3 pos, out Quaternion rot)) return;
        float roll = node == XRNode.LeftHand ? 90f : -90f;
        hand.root.rotation = rot * Quaternion.Euler(90f, 0f, roll);
        hand.root.position = pos - hand.root.forward * 0.07f;

        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        float grip = 0f, trigger = 0f;
        if (device.isValid)
        {
            device.TryGetFeatureValue(CommonUsages.grip, out grip);
            device.TryGetFeatureValue(CommonUsages.trigger, out trigger);
        }
        hand.curl = Mathf.Lerp(hand.curl, grip, Time.deltaTime * 18f);
        hand.indexCurl = Mathf.Lerp(hand.indexCurl, Mathf.Max(trigger, grip), Time.deltaTime * 18f);

        for (int i = 0; i < hand.fingerBases.Count; i++)
        {
            float c = i == 0 ? hand.indexCurl : hand.curl;
            hand.fingerBases[i].localRotation = Quaternion.Euler(c * 75f, 0f, 0f);
            hand.fingerTips[i].localRotation = Quaternion.Euler(c * 85f, 0f, 0f);
        }
        float side = node == XRNode.LeftHand ? 1f : -1f;
        hand.thumbBase.localRotation = Quaternion.Euler(hand.curl * 35f, 40f * side - hand.curl * 25f * side, 0f);
        hand.thumbTip.localRotation = Quaternion.Euler(hand.curl * 55f, 0f, 0f);
    }


    private Transform hairObj;
    private Transform faceObj;

    /// <summary>ロッカーのカスタマイズを反映する</summary>
    public void ApplyLook(Color skin, Color inner, int hairIndex, int faceIndex, bool alternaTheme)
    {
        if (headObj != null) headObj.GetComponent<Renderer>().material.color = skin;
        if (torsoObj != null) torsoObj.GetComponent<Renderer>().material.color = inner;

        if (hairObj != null) Destroy(hairObj.gameObject);
        if (faceObj != null) Destroy(faceObj.gameObject);
        if (headObj == null) return;

        Color hairColor = alternaTheme
            ? new Color(0.92f, 0.96f, 1f)
            : new Color(0.16f, 0.12f, 0.1f);
        Material hairMat = MakeMaterial(hairColor);

        hairObj = new GameObject("Hair").transform;
        hairObj.gameObject.layer = 30;
        hairObj.SetParent(headObj, false);
        switch (hairIndex)
        {
            case 1: // Short
                AddHairPart(hairObj, new Vector3(0f, 0.32f, -0.08f), new Vector3(1.05f, 0.65f, 1.05f), hairMat);
                break;
            case 2: // Long
                AddHairPart(hairObj, new Vector3(0f, 0.3f, -0.1f), new Vector3(1.08f, 0.7f, 1.08f), hairMat);
                AddHairPart(hairObj, new Vector3(0f, -0.55f, -0.42f), new Vector3(0.95f, 1.5f, 0.35f), hairMat);
                break;
            case 3: // Twin
                AddHairPart(hairObj, new Vector3(0f, 0.34f, -0.06f), new Vector3(1.05f, 0.6f, 1.05f), hairMat);
                AddHairPart(hairObj, new Vector3(-0.62f, -0.35f, -0.1f), new Vector3(0.32f, 1.25f, 0.32f), hairMat);
                AddHairPart(hairObj, new Vector3(0.62f, -0.35f, -0.1f), new Vector3(0.32f, 1.25f, 0.32f), hairMat);
                break;
            case 4: // Spiky
                for (int i = -2; i <= 2; i++)
                {
                    var spike = AddHairPart(hairObj, new Vector3(i * 0.28f, 0.55f, -0.05f),
                        new Vector3(0.24f, 0.75f, 0.24f), hairMat);
                    spike.localRotation = Quaternion.Euler(0f, 0f, -i * 18f);
                }
                break;
        }

        // 顔（目）
        faceObj = new GameObject("Face").transform;
        faceObj.gameObject.layer = 30;
        faceObj.SetParent(headObj, false);
        Material eyeMat = MakeMaterial(alternaTheme
            ? new Color(0.2f, 0.6f, 1f)
            : new Color(0.75f, 0.12f, 0.18f));
        eyeMat.EnableKeyword("_EMISSION");
        eyeMat.SetColor("_EmissionColor", eyeMat.color * 1.2f);
        float eyeH = faceIndex == 3 ? 0.03f : 0.09f;      // Sleepyは細い
        float eyeY = faceIndex == 2 ? -0.02f : 0.04f;     // Seriousは下がる
        foreach (float ex in new[] { -0.2f, 0.2f })
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eye.name = "Eye";
            Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(faceObj, false);
            eye.transform.localPosition = new Vector3(ex, eyeY, 0.46f);
            eye.transform.localScale = new Vector3(0.1f, eyeH, 0.03f);
            eye.layer = 30;
            eye.GetComponent<Renderer>().material = eyeMat;
        }
        if (faceIndex == 1) // Smile：口
        {
            var mouth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mouth.name = "Mouth";
            Destroy(mouth.GetComponent<Collider>());
            mouth.transform.SetParent(faceObj, false);
            mouth.transform.localPosition = new Vector3(0f, -0.22f, 0.46f);
            mouth.transform.localScale = new Vector3(0.16f, 0.035f, 0.03f);
            mouth.layer = 30;
            mouth.GetComponent<Renderer>().material = MakeMaterial(new Color(0.4f, 0.15f, 0.18f));
        }

        // 篭手のテーマ色
        RecolorGauntlet(leftGauntlet, alternaTheme);
        RecolorGauntlet(rightGauntlet, alternaTheme);
    }

    private static Transform AddHairPart(Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "HairPart";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.layer = 30;
        go.GetComponent<Renderer>().material = mat;
        return go.transform;
    }

    private static void RecolorGauntlet(GauntletHand hand, bool alternaTheme)
    {
        if (hand == null || hand.root == null) return;
        Color main = alternaTheme ? new Color(0.92f, 0.96f, 1f) : new Color(0.13f, 0.13f, 0.16f);
        Color accent = alternaTheme ? new Color(0.25f, 0.55f, 1f) : new Color(0.8f, 0.62f, 0.28f);
        foreach (var renderer in hand.root.GetComponentsInChildren<Renderer>())
        {
            string n = renderer.gameObject.name;
            if (n == "Claw" || n == "CuffTrim") renderer.material.color = accent;
            else if (n == "CrimsonTrim")
                renderer.material.color = alternaTheme ? accent : new Color(0.55f, 0.07f, 0.12f);
            else renderer.material.color = main;
        }
    }

    private bool TryGetHandPose(XRNode node, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return false;
        if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 localPos)) return false;
        device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion localRot);
        position = transform.TransformPoint(localPos);
        rotation = transform.rotation * localRot;
        return true;
    }

    private static void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = mat;
    }

    private Transform MakePrimitive(PrimitiveType type, string name, Material mat, float size)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().material = mat;
        go.transform.localScale = Vector3.one * size;
        return go.transform;
    }

    private static Material MakeMaterial(Color color)
    {
        var mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        return mat;
    }
}
