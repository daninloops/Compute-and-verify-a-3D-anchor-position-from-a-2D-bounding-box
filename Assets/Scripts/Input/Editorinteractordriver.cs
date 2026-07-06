using UnityEngine;

/// <summary>
/// Moves the stand-in interactor with configurable keys.
/// Attach to BOTH InteractorLeft and InteractorRight GameObjects.
/// Set HandSide in the Inspector to Left or Right — keys change automatically.
///
/// LEFT HAND:
///   Move:  WASD + R/F (up/down)
///   Grip:  Left Shift
///
/// RIGHT HAND:
///   Move:  Arrow keys + Numpad+/- (up/down)
///   Grip:  Right Shift
///
/// Both implement IInteractorInput so TwoHandHoldCondition takes two
/// IInteractorInput references — no separate driver class needed.
/// On Quest 3: swap both with XRInteractorAdapter configured for left/right hand.
/// </summary>
public class EditorInteractorDriver : MonoBehaviour, IInteractorInput
{
    public enum HandSide { Left, Right }

    [Header("Hand Side")]
    public HandSide handSide = HandSide.Left;

    [Header("Speed")]
    public float moveSpeed     = 2f;
    public float verticalSpeed = 1f;

    // ── IInteractorInput ──────────────────────────────────────────────────
    public Vector3    InteractorPosition => transform.position;
    public Vector3    InteractorVelocity => _velocity;
    public bool       ConfirmPressed     => Input.GetKeyDown(KeyCode.Space);

    public bool GripPressed => handSide == HandSide.Left
        ? Input.GetKey(KeyCode.LeftShift)
        : Input.GetKey(KeyCode.RightShift);

    // ── Private state ─────────────────────────────────────────────────────
    private Vector3 _lastPosition;
    private Vector3 _velocity;

    // ─────────────────────────────────────────────────────────────────────
    void Update()
    {
         // ADD THIS TEMPORARILY
    if (Input.GetKey(KeyCode.LeftShift))
        Debug.Log("LEFT SHIFT DETECTED on " + gameObject.name);
    if (Input.GetKey(KeyCode.RightShift))
        Debug.Log("RIGHT SHIFT DETECTED on " + gameObject.name);
        // Velocity
        Vector3 currentPosition = transform.position;
        _velocity     = (currentPosition - _lastPosition) / Time.deltaTime;
        _lastPosition = currentPosition;

        float h = 0f, v = 0f, up = 0f;

        if (handSide == HandSide.Left)
        {
            // Left hand: WASD + R/F
            h  = Input.GetAxis("Horizontal");   // A/D
            v  = Input.GetAxis("Vertical");     // W/S
            up = Input.GetKey(KeyCode.R) ?  1f :
                 Input.GetKey(KeyCode.F) ? -1f : 0f;
        }
        else
        {
            // Right hand: Arrow keys + Numpad +/-
            h  = Input.GetKey(KeyCode.RightArrow) ?  1f :
                 Input.GetKey(KeyCode.LeftArrow)  ? -1f : 0f;
            v  = Input.GetKey(KeyCode.UpArrow)    ?  1f :
                 Input.GetKey(KeyCode.DownArrow)  ? -1f : 0f;
            up = Input.GetKey(KeyCode.KeypadPlus)  ?  1f :
                 Input.GetKey(KeyCode.KeypadMinus) ? -1f : 0f;
        }

        Vector3 move = new Vector3(h, up * verticalSpeed, v) * moveSpeed * Time.deltaTime;
        transform.Translate(move, Space.World);
    }
}