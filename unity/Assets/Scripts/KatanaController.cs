using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// VR 刀コントローラー。
/// 掴み判定と手の姿勢はコントローラーのデバイス入力を直接読む。
/// - 片手持ち：手の位置と向きに刀を合わせる
/// - 両手持ち：両手の位置関係から刃の向きを決める
/// - 刃先の速度を測り、速く振ったときだけ的にダメージを与える
/// 前提：柄の中心が原点、刃が +Z 方向に伸びる。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class KatanaController : MonoBehaviour
{
    [Header("参照（シーンビルダーが自動で設定する）")]
    [SerializeField] private Transform bladeTip;
    [SerializeField] private Transform bladeMiddle;
    [SerializeField] private TrailRenderer bladeTrail;

    [Header("持ち方の調整")]
    [SerializeField] private Vector3 gripRotationOffsetEuler = new Vector3(-90f, 0f, 0f);
    [Tooltip("この距離（m）以内でグリップ／トリガーを押すと掴める")]
    [SerializeField] private float grabDistance = 0.3f;

    [Header("攻撃クールタイム")]
    [Tooltip("当たってから次の攻撃が最大威力になるまでの秒数")]
    [SerializeField] private float attackCooldown = 0.6f;

    [Header("ダメージ")]
    [SerializeField] private float minSwingSpeed = 2.5f;
    [SerializeField] private float damagePerSpeed = 6f;
    [SerializeField] private float maxDamage = 80f;
    [SerializeField] private float trailSpeed = 3f;

    private Rigidbody rb;
    private Collider[] colliders;
    private Quaternion gripOffset;
    private bool hasBeenHeld;
    private Transform originTransform;
    private readonly List<XRNode> holdingHands = new List<XRNode>();
    // 掴んだ瞬間の「手に対する刀の位置・角度」。これで持ち角度が掴み方で決まる
    private Vector3 grabLocalPosition;
    private Quaternion grabLocalRotation;

    private float lastHitTime = -10f;

    // 鞘と抜刀斬り
    private Transform sheath;
    private Renderer bladeRenderer;
    private Transform sheathBand;
    private Vector3 sheathLocalPos = new Vector3(-0.30f, 0f, -0.24f); // 体基準（右,上,前）
    private Quaternion sheathLocalRot = Quaternion.identity;
    private XRNode? sheathGrabHand;
    private bool[] gripWas = new bool[2];
    private bool sheathSpawned;
    /// <summary>鞘口の位置（金色の帯ではなく口のほう）</summary>
    private Vector3 SheathMouth => sheath != null
        ? sheath.position + sheath.forward * 0.05f - sheath.up * 0.10f
        : transform.position;
    private Quaternion sheathGrabOffsetRot = Quaternion.identity;
    private Vector3 sheathGrabOffsetPos;
    private Renderer sheathRenderer;
    private bool isSheathed;
    private float sheathedAt;
    private bool chargeReady;
    private bool iaidoArmed;
    private float drawnAt;
    /// <summary>攻撃の溜まり具合（0〜1）。1で最大威力</summary>
    public float AttackCharge => Mathf.Clamp01((Time.time - lastHitTime) / attackCooldown);
    public bool IsSheathed => isSheathed;
    public int IaidoHitCount { get; private set; }
    /// <summary>納刀チャージの溜まり具合（0〜1）</summary>
    public float SheathCharge => isSheathed
        ? Mathf.Clamp01((Time.time - sheathedAt) / 3f)
        : 0f;
    private float prevSpeed;
    private float swingSoundCooldownUntil;
    private Vector3 prevTipPosition;
    private Vector3 prevMiddlePosition;
    private Vector3 tipVelocity;

    public bool IsHeld => holdingHands.Count > 0;
    public bool IsTwoHanded => holdingHands.Count >= 2;
    public float TipSpeed => tipVelocity.magnitude;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        gripOffset = Quaternion.Euler(gripRotationOffsetEuler);
        if (bladeTip == null) bladeTip = transform;
        if (bladeMiddle == null) bladeMiddle = bladeTip;
        if (bladeTrail != null) bladeTrail.emitting = false;
        var bladeObj = transform.Find("Blade");
        if (bladeObj != null) bladeRenderer = bladeObj.GetComponent<Renderer>();
        prevTipPosition = bladeTip.position;
        prevMiddlePosition = bladeMiddle.position;
    }

    private void Start()
    {
        var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
        if (origin != null) originTransform = origin.transform;
        CooldownBar.Attach(this);
    }

    private void FixedUpdate()
    {
        if (originTransform == null)
        {
            var origin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null) originTransform = origin.transform;
            else return;
        }
        UpdateSheath();
        UpdateGuard();
        UpdateGrabState();
        UpdateGripPose();
        UpdateSwingAndHits();
    }


    private GameObject guardArc;

    /// <summary>右手で刀を持ち、左手が刃に触れたらガード構え（スタミナ20%消費）</summary>
    private void UpdateGuard()
    {
        var stats = PlayerStats.Instance;
        if (stats == null) return;
        bool rightHolding = holdingHands.Contains(XRNode.RightHand)
            && !holdingHands.Contains(XRNode.LeftHand);
        bool leftTouchingBlade = false;
        if (rightHolding && TryGetHandPose(XRNode.LeftHand, out Vector3 leftPos, out _))
        {
            Vector3 a = bladeMiddle.position;
            Vector3 b = bladeTip.position;
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f
                ? Mathf.Clamp01(Vector3.Dot(leftPos - a, ab) / ab.sqrMagnitude)
                : 0f;
            Vector3 closest = a + ab * t;
            leftTouchingBlade = Vector3.Distance(leftPos, closest) < 0.14f;
        }

        if (leftTouchingBlade)
        {
            if (!stats.IsGuarding && stats.TryStartGuard())
                AudioManager.PlayGrab();
        }
        else if (stats.IsGuarding)
        {
            stats.EndGuard();
        }

        // ガード中は刃の前に青い弧を表示
        if (stats.IsGuarding)
        {
            if (guardArc == null)
            {
                guardArc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                guardArc.name = "GuardArc";
                Destroy(guardArc.GetComponent<Collider>());
                var mat = new Material(Shader.Find("Sprites/Default"));
                mat.color = new Color(0.4f, 0.7f, 1f, 0.35f);
                guardArc.GetComponent<Renderer>().material = mat;
            }
            guardArc.SetActive(true);
            Vector3 mid = (bladeMiddle.position + bladeTip.position) / 2f;
            guardArc.transform.position = mid + transform.forward * 0.08f;
            guardArc.transform.rotation = transform.rotation * Quaternion.Euler(90f, 0f, 0f);
            guardArc.transform.localScale = new Vector3(0.85f, 0.02f, 0.85f);
        }
        else if (guardArc != null)
        {
            guardArc.SetActive(false);
        }
    }

    private void UpdateGrabState()
    {
        foreach (XRNode node in new[] { XRNode.LeftHand, XRNode.RightHand })
        {
            bool pressed = IsGrabPressed(node);
            bool holding = holdingHands.Contains(node);

            bool nearBand = sheathBand != null
                && TryGetHandPose(node, out Vector3 bandCheckPos, out _)
                && Vector3.Distance(bandCheckPos, sheathBand.position) <= 0.28f;
            if (!holding && pressed && !nearBand
                && TryGetHandPose(node, out Vector3 handPos, out Quaternion handRot)
                && Vector3.Distance(handPos, isSheathed ? SheathMouth : transform.position) <= (isSheathed ? 0.28f : grabDistance))
            {
                if (holdingHands.Count == 0)
                {
                    // 刃の角度（上下の傾き）は掴み方で決まるが、極端な角度は制限する。
                    // 刃の面（刃が向く方向）は手の向きに合わせて真っ直ぐにする。
                    Vector3 handBladeDir = handRot * gripOffset * Vector3.forward;
                    Vector3 currentBladeDir = transform.rotation * Vector3.forward;
                    float angle = Vector3.Angle(handBladeDir, currentBladeDir);
                    Vector3 bladeDir = angle > 70f
                        ? Vector3.Slerp(handBladeDir, currentBladeDir, 70f / angle).normalized
                        : currentBladeDir;
                    Vector3 katanaUp = handRot * gripOffset * Vector3.up;
                    katanaUp -= bladeDir * Vector3.Dot(katanaUp, bladeDir);
                    if (katanaUp.sqrMagnitude < 0.001f)
                        katanaUp = handRot * Vector3.up;
                    katanaUp.Normalize();
                    Quaternion aligned = Quaternion.LookRotation(bladeDir, katanaUp);
                    // 手と柄の隙間を埋めるため、手の少し下に柄を合わせる
                    grabLocalPosition = new Vector3(0f, -0.035f, 0f);
                    grabLocalRotation = Quaternion.Inverse(handRot) * aligned;
                    AudioManager.PlayGrab();
                }
                if (isSheathed)
                {
                    // 鞘から抜いた
                    isSheathed = false;
            if (bladeRenderer != null) bladeRenderer.enabled = true;
                    iaidoArmed = chargeReady;
                    drawnAt = Time.time;
                    chargeReady = false;
                }
                holdingHands.Add(node);
                hasBeenHeld = true;
                rb.isKinematic = true;
                // 持っている間は当たり判定を切る（自分の体とぶつかって押し出されるのを防ぐ）
                SetCollidersEnabled(false);
            }
            else if (holding && !pressed)
            {
                holdingHands.Remove(node);
                if (holdingHands.Count == 0 && hasBeenHeld)
                {
                    if (sheath != null && Vector3.Distance(transform.position, SheathMouth) <= 0.6f)
                    {
                        // 鞘の近くで離したら納刀
                        isSheathed = true;
            if (bladeRenderer != null) bladeRenderer.enabled = false;
                        sheathedAt = Time.time;
                        chargeReady = false;
                        iaidoArmed = false;
                        rb.isKinematic = true;
                        SetCollidersEnabled(false);
                        AudioManager.PlayGrab();
                    }
                    else
                    {
                        rb.isKinematic = false;
                        SetCollidersEnabled(true);
                    }
                }
            }
        }
    }

    /// <summary>
    /// 鞘を体に追従させる。金色の帯（掴み部）をグリップで掴むと
    /// 好きな場所へ動かして固定できる。納刀中は刀を鞘に固定する。
    /// </summary>
    private void UpdateSheath()
    {
        if (!hasBeenHeld) return;
        if (sheath == null) CreateSheath();
        if (!sheathSpawned)
        {
            // 初期スポーンは刀を持ったときの左手の位置
            sheathSpawned = true;
            var cam0 = Camera.main;
            if (cam0 != null && TryGetHandPose(XRNode.LeftHand, out Vector3 leftPos, out _))
            {
                Vector3 f0 = cam0.transform.forward; f0.y = 0f; f0.Normalize();
                Vector3 r0 = Vector3.Cross(Vector3.up, f0).normalized;
                Vector3 waist0 = new Vector3(cam0.transform.position.x,
                    cam0.transform.position.y - 0.55f, cam0.transform.position.z);
                Vector3 rel0 = leftPos - waist0;
                sheathLocalPos = new Vector3(Vector3.Dot(rel0, r0), rel0.y, Vector3.Dot(rel0, f0));
            }
        }
        var cam = Camera.main;
        if (cam == null) return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = originTransform.forward;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 head = cam.transform.position;
        Vector3 waist = new Vector3(head.x, head.y - 0.55f, head.z);
        float camYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

        // 金色の帯を掴んで鞘を動かす
        var nodes = new[] { XRNode.LeftHand, XRNode.RightHand };
        for (int i = 0; i < 2; i++)
        {
            InputDevice device = InputDevices.GetDeviceAtXRNode(nodes[i]);
            bool grip = device.isValid
                && device.TryGetFeatureValue(CommonUsages.gripButton, out bool g) && g;
            bool gripDown = grip && !gripWas[i];
            gripWas[i] = grip;

            if (sheathGrabHand == null && gripDown && !holdingHands.Contains(nodes[i])
                && sheathBand != null
                && TryGetHandPose(nodes[i], out Vector3 handPos, out Quaternion handRot)
                && Vector3.Distance(handPos, sheathBand.position) <= 0.28f)
            {
                sheathGrabHand = nodes[i];
                // 掴んだ瞬間の相対角度・位置を保つ（決まった角度にリセットしない）
                sheathGrabOffsetRot = Quaternion.Inverse(handRot) * sheath.rotation;
                sheathGrabOffsetPos = Quaternion.Inverse(handRot) * (sheath.position - handPos);
                AudioManager.PlayGrab();
            }
            if (sheathGrabHand == nodes[i] && !grip)
            {
                // 離した場所を体基準で保存して固定
                Vector3 rel = sheath.position - waist;
                sheathLocalPos = new Vector3(
                    Vector3.Dot(rel, right), rel.y, Vector3.Dot(rel, forward));
                sheathLocalRot = Quaternion.Inverse(Quaternion.Euler(0f, camYaw, 0f)) * sheath.rotation;
                sheathGrabHand = null;
            }
        }

        if (sheathGrabHand != null
            && TryGetHandPose(sheathGrabHand.Value, out Vector3 grabPos, out Quaternion grabRot))
        {
            sheath.position = grabPos + grabRot * sheathGrabOffsetPos;
            sheath.rotation = grabRot * sheathGrabOffsetRot;
        }
        else
        {
            sheath.position = waist
                + right * sheathLocalPos.x
                + Vector3.up * sheathLocalPos.y
                + forward * sheathLocalPos.z;
            sheath.rotation = Quaternion.Euler(0f, camYaw, 0f) * sheathLocalRot;
        }

        if (isSheathed)
        {
            // 柄は鞘口のすぐ外、刃は鞘の中（非表示）
            Vector3 sheathForward = sheath.forward;
            Vector3 bladeDir = (-sheathForward + Vector3.down * 0.18f).normalized;
            transform.position = SheathMouth + sheathForward * 0.16f;
            transform.rotation = Quaternion.LookRotation(bladeDir, Vector3.up);

            if (!chargeReady && Time.time - sheathedAt >= 3f)
            {
                chargeReady = true;
                AudioManager.PlayCharge();
            }
        }

        if (sheathRenderer != null)
        {
            sheathRenderer.material.color = chargeReady
                ? new Color(0.95f, 0.9f, 0.75f)
                : new Color(0.12f, 0.1f, 0.14f);
        }
    }

    private void CreateSheath()
    {
        var root = new GameObject("Sheath");
        sheath = root.transform;

        // 鞘本体（口が +Z、後ろへ伸びる）
        var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "SheathBody";
        Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(sheath, false);
        body.transform.localPosition = new Vector3(0f, -0.06f, -0.34f);
        body.transform.localRotation = Quaternion.Euler(100f, 0f, 0f);
        body.transform.localScale = new Vector3(0.055f, 0.42f, 0.055f);
        sheathRenderer = body.GetComponent<Renderer>();
        var mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0.12f, 0.1f, 0.14f);
        sheathRenderer.material = mat;

        // 金色の帯＝掴み部（ここを掴むと鞘を動かせる）
        var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        band.name = "SheathBand";
        Destroy(band.GetComponent<Collider>());
        band.transform.SetParent(sheath, false);
        band.transform.localPosition = new Vector3(0f, -0.035f, -0.20f);
        band.transform.localRotation = Quaternion.Euler(100f, 0f, 0f);
        band.transform.localScale = new Vector3(0.06f, 0.05f, 0.06f);
        var bandMat = new Material(Shader.Find("Standard"));
        bandMat.color = new Color(0.85f, 0.65f, 0.2f);
        bandMat.EnableKeyword("_EMISSION");
        bandMat.SetColor("_EmissionColor", new Color(0.5f, 0.35f, 0.08f));
        band.GetComponent<Renderer>().material = bandMat;
        sheathBand = band.transform;
    }

    /// <summary>白い半円の斬撃エフェクトを出す</summary>
    private void SpawnSlashEffect(Vector3 position, Vector3 direction)
    {
        var go = new GameObject("SlashEffect");
        go.transform.position = position;
        Vector3 look = direction.sqrMagnitude > 0.001f ? direction : Vector3.forward;
        go.transform.rotation = Quaternion.LookRotation(look, Vector3.up)
            * Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f));

        var mesh = new Mesh();
        const int segments = 24;
        var vertices = new Vector3[segments + 2];
        var triangles = new int[segments * 3];
        vertices[0] = Vector3.zero;
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.PI * i / segments;
            vertices[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
        }
        for (int i = 0; i < segments; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        go.AddComponent<MeshFilter>().mesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = new Color(1f, 1f, 1f, 0.85f);
        renderer.material = mat;
        go.AddComponent<SlashEffectFade>();
    }

    private void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider col in colliders)
        {
            if (!col.isTrigger) col.enabled = enabled;
        }
    }

    private static bool IsGrabPressed(XRNode node)
    {
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return false;
        // 掴むのはグリップボタンだけ（トリガーは将来のアクション用に空けておく）
        return device.TryGetFeatureValue(CommonUsages.gripButton, out bool g) && g;
    }

    private bool TryGetHandPose(XRNode node, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return false;
        if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 localPos)) return false;
        device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion localRot);
        position = originTransform.TransformPoint(localPos);
        rotation = originTransform.rotation * localRot;
        return true;
    }

    private void UpdateGripPose()
    {
        if (holdingHands.Count == 0) return;
        if (!TryGetHandPose(holdingHands[0], out Vector3 primaryPos, out Quaternion primaryRot)) return;

        if (!rb.isKinematic)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (holdingHands.Count == 1
            || !TryGetHandPose(holdingHands[1], out Vector3 secondaryPos, out _))
        {
            // 掴んだときの角度のまま手に追従する
            transform.position = primaryPos + primaryRot * grabLocalPosition;
            transform.rotation = primaryRot * grabLocalRotation;
            return;
        }

        Vector3 bladeDirection = primaryPos - secondaryPos;
        if (bladeDirection.sqrMagnitude < 0.0009f)
        {
            transform.position = primaryPos + primaryRot * grabLocalPosition;
            transform.rotation = primaryRot * grabLocalRotation;
            return;
        }
        bladeDirection.Normalize();

        Vector3 primaryBladeDir = primaryRot * gripOffset * Vector3.forward;
        if (Vector3.Dot(bladeDirection, primaryBladeDir) < 0f)
        {
            bladeDirection = -bladeDirection;
        }

        Vector3 upHint = primaryRot * grabLocalRotation * Vector3.up;
        transform.position = primaryPos;
        transform.rotation = Quaternion.LookRotation(bladeDirection, upHint);
    }

    private void UpdateSwingAndHits()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 tipPos = bladeTip.position;
        Vector3 midPos = bladeMiddle.position;

        tipVelocity = (tipPos - prevTipPosition) / dt;
        float speed = tipVelocity.magnitude;

        if (bladeTrail != null)
        {
            bladeTrail.emitting = IsHeld && speed > trailSpeed;
        }

        if (IsHeld && prevSpeed <= trailSpeed && speed > trailSpeed
            && Time.time > swingSoundCooldownUntil)
        {
            if (iaidoArmed && Time.time - drawnAt <= 3f)
            {
                AudioManager.PlayIaido();
                SpawnSlashEffect(bladeMiddle.position, tipVelocity.normalized);
            }
            else
            {
                AudioManager.PlaySwing();
            }
            swingSoundCooldownUntil = Time.time + 0.35f;
        }
        prevSpeed = speed;

        if (IsHeld && speed >= minSwingSpeed)
        {
            CheckHit(prevTipPosition, tipPos, speed);
            CheckHit(prevMiddlePosition, midPos, speed);
        }

        prevTipPosition = tipPos;
        prevMiddlePosition = midPos;
    }

    private void CheckHit(Vector3 from, Vector3 to, float speed)
    {
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.001f) return;

        RaycastHit[] hits = Physics.SphereCastAll(from, 0.05f, delta.normalized, distance);
        foreach (RaycastHit hit in hits)
        {
            TargetDummy dummy = hit.collider.GetComponentInParent<TargetDummy>();
            if (dummy == null) continue;

            // クールタイム中は威力が下がり、最大でも15まで（マイクラJava式）
            float charge = AttackCharge;
            float damage = Mathf.Min(speed * damagePerSpeed, maxDamage) * (0.3f + 0.7f * charge);
            if (charge < 1f) damage = Mathf.Min(damage, 15f);
            if (iaidoArmed && Time.time - drawnAt <= 3f)
            {
                // 抜刀斬り：1.5倍ダメージ＋白い半円エフェクト
                damage *= 1.5f;
                SpawnSlashEffect(hit.point, tipVelocity.normalized);
                iaidoArmed = false;
                IaidoHitCount++;
            }
            dummy.TakeDamage(damage, hit.point, tipVelocity.normalized);
            lastHitTime = Time.time;
            break;
        }
    }
}

/// <summary>半円エフェクトを広げながら消す</summary>
public class SlashEffectFade : MonoBehaviour
{
    private float age;
    private Renderer rend;

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        transform.localScale = Vector3.one * 0.5f;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = age / 0.28f;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.7f, t);
        Color c = rend.material.color;
        c.a = 0.85f * (1f - t);
        rend.material.color = c;
    }
}
