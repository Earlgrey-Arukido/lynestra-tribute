using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// 左手で移動、右手の左右でスムースターン。CharacterController で壁・柱・段差に当たる。
/// XR Origin (XR Rig) に付ける。XR デバイスから直接入力を読む。
/// Vive コントローラーではトラックパッドの触れた位置が軸値になる。
/// </summary>
public class Locomotion : MonoBehaviour
{
    [Tooltip("移動速度（m/s）")]
    public float moveSpeed = 2.5f;

    [Tooltip("スムースターンの速度（度/秒、軸値1.0のとき）")]
    public float turnSpeed = 90f;

    [Tooltip("ターンの入力デッドゾーン")]
    public float turnDeadzone = 0.2f;

    [Tooltip("trueでスナップターン、falseでスムースターン")]
    public bool snapTurn;
    private bool snapArmed = true;

    private Transform cameraTransform;
    private CharacterController controller;
    private KatanaController katana;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (controller == null) controller = gameObject.AddComponent<CharacterController>();
        if (GetComponent<AvatarPlaceholder>() == null) gameObject.AddComponent<AvatarPlaceholder>();
        controller.radius = 0.3f;
        controller.height = 1.6f;
        controller.stepOffset = 0.35f;
        controller.slopeLimit = 50f;
        controller.center = new Vector3(0f, 0.8f, 0f);

        var cam = Camera.main;
        if (cam != null) cameraTransform = cam.transform;
    }

    private void Update()
    {
        if (cameraTransform == null)
        {
            var cam = Camera.main;
            if (cam == null) return;
            cameraTransform = cam.transform;
        }

        // カプセルを頭の真下に合わせる（部屋の中で歩いても体が付いてくる）
        Vector3 headLocal = transform.InverseTransformPoint(cameraTransform.position);
        controller.center = new Vector3(headLocal.x, 0.8f, headLocal.z);

        // 左手で移動（頭の向き基準、水平面のみ）
        Vector3 delta = Vector3.zero;
        if (TryGetStick(XRNode.LeftHand, out Vector2 move) && move.magnitude > 0.15f)
        {
            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = cameraTransform.right;
            right.y = 0f;
            right.Normalize();
            if (katana == null) katana = FindObjectOfType<KatanaController>();
            float speed = moveSpeed * (katana != null && katana.IsSheathed ? 1.2f : 1f);
            delta = (forward * move.y + right * move.x) * (speed * Time.deltaTime);
        }

        // 重力（地面に張り付く程度）
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        else verticalVelocity += Physics.gravity.y * Time.deltaTime;
        delta.y = verticalVelocity * Time.deltaTime;

        controller.Move(delta);

        // 右手の左右でターン（頭の位置を中心に回す）
        if (TryGetStick(XRNode.RightHand, out Vector2 turn))
        {
            if (snapTurn)
            {
                if (snapArmed && Mathf.Abs(turn.x) > 0.7f)
                {
                    transform.RotateAround(cameraTransform.position, Vector3.up,
                        30f * Mathf.Sign(turn.x));
                    snapArmed = false;
                }
                else if (Mathf.Abs(turn.x) < 0.3f)
                {
                    snapArmed = true;
                }
            }
            else if (Mathf.Abs(turn.x) > turnDeadzone)
            {
                float angle = turnSpeed * turn.x * Time.deltaTime;
                transform.RotateAround(cameraTransform.position, Vector3.up, angle);
            }
        }
    }

    private static bool TryGetStick(XRNode node, out Vector2 value)
    {
        value = Vector2.zero;
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return false;
        return device.TryGetFeatureValue(CommonUsages.primary2DAxis, out value);
    }
}
