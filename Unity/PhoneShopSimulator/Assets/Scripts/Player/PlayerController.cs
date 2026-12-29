using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person player movement for Phase 2, using chase-camera (steer) controls.
/// Input: left virtual joystick (or WASD / arrow keys on keyboard).
///   Up / W  = walk forward along the character's facing
///   Down / S = step backwards (character keeps facing forward)
///   Left-Right / A-D = turn the character; the camera follows behind on every turn.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public Transform cameraTransform;
    public ThirdPersonCamera followCamera;
    public Animator animator;

    [Header("Movement")]
    public float walkSpeed = 3.4f;
    public float turnSpeed = 165f;            // degrees / second while Left / Right is held
    public float reverseSpeedFactor = 0.62f;  // walking backwards is slower than walking forward
    public float rotationSpeed = 12f;         // legacy value (turning now uses turnSpeed directly)
    public float gravity = -22f;
    public float stickGravity = -4f;
    public float respawnY = -4f;

    CharacterController cc;
    float verticalVel;
    float currentSpeed;
    Vector3 spawnPos;
    float spawnYaw;

    // test / cutscene override
    bool simActive;
    Vector2 simMove;

    public float CurrentSpeed { get { return currentSpeed; } }
    public bool IsGrounded { get { return cc != null && cc.isGrounded; } }
    public Vector3 Position { get { return transform.position; } }
    public Vector3 Velocity { get; private set; }
    /// <summary>True while walk / turn input is held (the chase camera follows behind the character whenever this is true).</summary>
    public bool HasControlInput { get; private set; }
    /// <summary>Current facing yaw in degrees (0 = +Z south, 180 = -Z north).</summary>
    public float Yaw { get { return transform.eulerAngles.y; } }

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        spawnPos = transform.position;
        spawnYaw = transform.eulerAngles.y;
    }

    public void SetSimulatedInput(Vector2 v)
    {
        simActive = true;
        simMove = Vector2.ClampMagnitude(v, 1f);
    }

    public void ClearSimulatedInput()
    {
        simActive = false;
        simMove = Vector2.zero;
    }

    void ReadLayoutInput(out Vector2 input)
    {
        input = Vector2.zero;
        if (TouchJoystick.Instance != null)
            input = TouchJoystick.Instance.Value;

        var kb = Keyboard.current;
        if (kb != null)
        {
            float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) -
                      (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) -
                      (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            if (Mathf.Abs(x) + Mathf.Abs(y) > 0.01f)
                input = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector2 input;
        if (ShopComputerUI.ModalOpen || BargainUI.ModalOpen || MapUI.ModalOpen) input = Vector2.zero;   // shop computer / bargaining / town map UI freezes walking
        else if (simActive) input = simMove;
        else ReadLayoutInput(out input);
        if (input.sqrMagnitude > 1f) input.Normalize();

        // Chase-camera controls: Up/Down walks along the character's own facing, Left/Right turns the character.
        float turn = Mathf.Abs(input.x) > 0.08f ? Mathf.Clamp(input.x, -1f, 1f) : 0f;
        float drive = Mathf.Abs(input.y) > 0.08f ? Mathf.Clamp(input.y, -1f, 1f) : 0f;
        HasControlInput = Mathf.Abs(turn) > 0.001f || Mathf.Abs(drive) > 0.001f;

        if (Mathf.Abs(turn) > 0.001f)
        {
            // +yaw turns left (counter-clockwise seen from above), so right stick / D decreases yaw
            transform.Rotate(0f, -turn * turnSpeed * dt, 0f, Space.World);
        }

        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
        fwd.Normalize();

        float moveSpeed = drive * walkSpeed * (drive < 0f ? reverseSpeedFactor : 1f);
        Vector3 moveDir = fwd * moveSpeed;

        if (cc.isGrounded && verticalVel < 0f) verticalVel = stickGravity;
        else verticalVel += gravity * dt;

        Vector3 before = transform.position;
        Vector3 motion = moveDir + Vector3.up * verticalVel;
        cc.Move(motion * dt);
        Vector3 delta = transform.position - before;
        delta.y = 0f;
        currentSpeed = delta.magnitude / dt;
        Velocity = delta / dt;

        if (transform.position.y < respawnY)
        {
            Teleport(spawnPos, spawnYaw);
            return;
        }

        if (animator != null)
            animator.SetFloat("Speed", currentSpeed, 0.08f, dt);
    }

    /// <summary>Teleport (used by enter/exit zones and tests). Yaw in degrees, 0 = +Z (south), 180 = -Z (north).</summary>
    public void Teleport(Vector3 pos, float yawDeg)
    {
        bool was = cc.enabled;
        cc.enabled = false;
        transform.position = pos;
        transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
        verticalVel = 0f;
        currentSpeed = 0f;
        cc.enabled = true;
        if (followCamera != null) followCamera.SnapToYaw(yawDeg);
        if (animator != null) animator.SetFloat("Speed", 0f);
        _ = was;
    }
}
