using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// VR 刀コントローラー。
///
/// 仕組み：
/// - XR Interaction Toolkit の XRGrabInteractable は「掴んだ／離した」の判定だけに使い、
///   刀の位置・回転はこのスクリプトで決める
///   （trackPosition / trackRotation を切ることで、両手持ちの向きを自分で計算できる）
/// - 片手持ち：手の位置と向きに刀を合わせる
/// - 両手持ち：両手の位置関係から刃の向きを決める
///   （刀は両手剣の派生、という設計どおり両手で構えられる）
/// - 刃先の速度を測り、速く振ったときだけ的にダメージを与える
///   （ゆっくり触れただけでは斬れない＝振りの速さが威力になる）
///
/// 前提：刀モデルは「柄の中心が原点、刃が +Z 方向に伸びる」向きで作られている。
/// シーンビルダーがその向きで生成する。
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class KatanaController : MonoBehaviour
{
    [Header("参照（シーンビルダーが自動で設定する）")]
    [Tooltip("刃先の位置を示す空オブジェクト")]
    [SerializeField] private Transform bladeTip;

    [Tooltip("刃の中ほどの位置（当たり判定用）")]
    [SerializeField] private Transform bladeMiddle;

    [Tooltip("刃の軌跡エフェクト")]
    [SerializeField] private TrailRenderer bladeTrail;

    [Header("持ち方の調整")]
    [Tooltip("手の向きに対する刀の向きの補正（度）。コントローラーの機種で感触が違うので、実機で微調整する")]
    [SerializeField] private Vector3 gripRotationOffsetEuler = new Vector3(-90f, 0f, 0f);

    [Header("ダメージ")]
    [Tooltip("この速度（m/s）以上で振ったときだけ当たる")]
    [SerializeField] private float minSwingSpeed = 2.5f;

    [Tooltip("刃先速度 1m/s あたりのダメージ")]
    [SerializeField] private float damagePerSpeed = 6f;

    [Tooltip("ダメージの上限")]
    [SerializeField] private float maxDamage = 80f;

    [Tooltip("軌跡エフェクトを出す刃先速度（m/s）")]
    [SerializeField] private float trailSpeed = 3f;

    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;
    private Quaternion gripOffset;
    private bool hasBeenHeld; // 一度でも掴んだか（台の上では落下させないため）

    // 刃先速度の計算用（前フレームの位置）
    private Vector3 prevTipPosition;
    private Vector3 prevMiddlePosition;
    private Vector3 tipVelocity;

    /// <summary>今掴まれているか</summary>
    public bool IsHeld => grabInteractable != null && grabInteractable.isSelected;

    /// <summary>両手で掴まれているか</summary>
    public bool IsTwoHanded => grabInteractable != null && grabInteractable.interactorsSelecting.Count >= 2;

    /// <summary>刃先の速度（m/s）</summary>
    public float TipSpeed => tipVelocity.magnitude;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        gripOffset = Quaternion.Euler(gripRotationOffsetEuler);

        // 両手で同時に掴めるようにする（デフォルトは片手だけ）
        grabInteractable.selectMode = XRBaseInteractable.SelectMode.Multiple;

        // 位置・回転の追従は XRI に任せず、このスクリプトで制御する
        grabInteractable.trackPosition = false;
        grabInteractable.trackRotation = false;

        // 参照の設定漏れ対策
        if (bladeTip == null) bladeTip = transform;
        if (bladeMiddle == null) bladeMiddle = bladeTip;
        if (bladeTrail != null) bladeTrail.emitting = false;

        prevTipPosition = bladeTip.position;
        prevMiddlePosition = bladeMiddle.position;
    }

    private void FixedUpdate()
    {
        UpdateGripPose();
        UpdateSwingAndHits();
    }

    /// <summary>掴んでいる手に合わせて刀の位置・回転を決める</summary>
    private void UpdateGripPose()
    {
        List<IXRSelectInteractor> hands = grabInteractable.interactorsSelecting;

        if (hands.Count == 0)
        {
            // 離したら重力で落ちる（ただし一度も掴んでいない間は台の上に留まる）
            if (hasBeenHeld && rb.isKinematic)
            {
                rb.isKinematic = false;
            }
            return;
        }

        hasBeenHeld = true;

        // 掴んでいる間は物理演算に任せず、手に直接追従させる
        rb.isKinematic = true;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // 先に掴んだ手が「主手」
        Transform primaryHand = hands[0].GetAttachTransform(grabInteractable);

        if (hands.Count == 1)
        {
            // 片手持ち：手の位置・向きにそのまま合わせる
            transform.position = primaryHand.position;
            transform.rotation = primaryHand.rotation * gripOffset;
            return;
        }

        // 両手持ち：もう片方の手との位置関係から刃の向きを決める。
        // 柄を両手で握ると、刃は「下の手 → 上の手」の延長方向を向く、という考え方。
        Transform secondaryHand = hands[1].GetAttachTransform(grabInteractable);
        Vector3 bladeDirection = primaryHand.position - secondaryHand.position;

        if (bladeDirection.sqrMagnitude < 0.0009f)
        {
            // 両手が近すぎると向きが定まらないので、片手持ちの向きで代用する
            transform.position = primaryHand.position;
            transform.rotation = primaryHand.rotation * gripOffset;
            return;
        }
        bladeDirection.Normalize();

        // 掴む順番によっては刃が逆を向いてしまうので、
        // 主手が本来向いている刃の方向と符号を合わせる
        Vector3 primaryBladeDir = primaryHand.rotation * gripOffset * Vector3.forward;
        if (Vector3.Dot(bladeDirection, primaryBladeDir) < 0f)
        {
            bladeDirection = -bladeDirection;
        }

        // 刃の向き（+Z）を bladeDirection に合わせ、回転の「上」は主手の上方向を参考にする
        Vector3 upHint = primaryHand.rotation * Vector3.up;
        transform.position = primaryHand.position;
        transform.rotation = Quaternion.LookRotation(bladeDirection, upHint);
    }

    /// <summary>刃先の速度を測り、速い振りのときだけ当たり判定を行う</summary>
    private void UpdateSwingAndHits()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 tipPos = bladeTip.position;
        Vector3 midPos = bladeMiddle.position;

        // 速度 = 移動距離 ÷ 時間
        tipVelocity = (tipPos - prevTipPosition) / dt;
        float speed = tipVelocity.magnitude;

        // 速く振ったときだけ刃の軌跡を出す
        if (bladeTrail != null)
        {
            bladeTrail.emitting = IsHeld && speed > trailSpeed;
        }

        if (IsHeld && speed >= minSwingSpeed)
        {
            // 刃先と刃の中ほど、それぞれ「前の位置 → 今の位置」へ球を飛ばして当てる。
            // 点で判定すると速い振りで的をすり抜けるので、線分で判定するのがコツ。
            CheckHit(prevTipPosition, tipPos, speed);
            CheckHit(prevMiddlePosition, midPos, speed);
        }

        prevTipPosition = tipPos;
        prevMiddlePosition = midPos;
    }

    /// <summary>from から to へ球を飛ばし、的に当たったらダメージを与える</summary>
    private void CheckHit(Vector3 from, Vector3 to, float speed)
    {
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 0.001f) return;

        // SphereCastAll は当たったもの全てを返す（刀自身のコライダーも含むので、
        // TargetDummy が付いているものだけを探す）
        RaycastHit[] hits = Physics.SphereCastAll(from, 0.05f, delta.normalized, distance);
        foreach (RaycastHit hit in hits)
        {
            TargetDummy dummy = hit.collider.GetComponentInParent<TargetDummy>();
            if (dummy == null) continue;

            float damage = Mathf.Min(speed * damagePerSpeed, maxDamage);
            dummy.TakeDamage(damage, hit.point, tipVelocity.normalized);
            break; // 1回の判定で当てるのは1体まで（ダミー側にも無敵時間がある）
        }
    }
}
