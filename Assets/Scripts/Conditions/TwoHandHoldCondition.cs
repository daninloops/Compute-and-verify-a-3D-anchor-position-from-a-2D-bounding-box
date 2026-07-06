using UnityEngine;

/// <summary>
/// Condition: "twohandhold"
/// Both hands must simultaneously:
/// 1. Be within grip radius of their respective anchors
///    (left hand near AnchorLeft, right hand near AnchorRight)
/// 2. Both grip buttons held at the same time
/// 3. Both grips maintained for holdDuration seconds
///
/// Takes two IInteractorInput references — same abstraction as every other condition.
/// On Quest 3: pass left/right XRInteractorAdapter instances.
/// In Editor: pass two EditorInteractorDriver instances (Left + Right hand side).
///
/// Editor controls:
///   Left hand:  WASD to move, Left Shift to grip
///   Right hand: Arrow keys to move, Right Shift to grip
/// </summary>
public class TwoHandHoldCondition : ICondition
{
    private readonly Transform      _anchorLeft;
    private readonly Transform      _anchorRight;
    private readonly IInteractorInput _leftHand;
    private readonly IInteractorInput _rightHand;
    private readonly float          _gripRadius;
    private readonly float          _holdDuration;

    private float _timer;
    private bool  _warnedLeft;
    private bool  _warnedRight;
    private bool  _warnedGrip;

    public float Progress => Mathf.Clamp01(_timer / _holdDuration);

    public event System.Action<string> OnWrongAction;
    public event System.Action         OnCorrectAction;

    public TwoHandHoldCondition(
        Transform       anchorLeft,
        Transform       anchorRight,
        IInteractorInput leftHand,
        IInteractorInput rightHand,
        float           gripRadius   = 0.5f,
        float           holdDuration = 1f)
    {
        _anchorLeft   = anchorLeft;
        _anchorRight  = anchorRight;
        _leftHand     = leftHand;
        _rightHand    = rightHand;
        _gripRadius   = gripRadius;
        _holdDuration = holdDuration;
    }

    public void OnStepBegin()
    {
        _timer      = 0f;
        _warnedLeft = _warnedRight = _warnedGrip = false;
    }

    public void OnStepEnd()
    {
        OnWrongAction  = null;
        OnCorrectAction = null;
    }

    public bool Check()
    {
        if (_anchorLeft == null || _anchorRight == null ||
            _leftHand   == null || _rightHand   == null) return false;
             // ADD THESE TEMPORARILY
    float dL = Vector3.Distance(_leftHand.InteractorPosition,  _anchorLeft.position);
    float dR = Vector3.Distance(_rightHand.InteractorPosition, _anchorRight.position);
    Debug.Log("Left dist: " + dL.ToString("F2") + "  Right dist: " + dR.ToString("F2") + 
              "  LGrip: " + _leftHand.GripPressed + "  RGrip: " + _rightHand.GripPressed);


        // ── Proximity: left hand near AnchorLeft ──────────────────────────
        float distLeft = Vector3.Distance(_leftHand.InteractorPosition, _anchorLeft.position);
        if (distLeft > _gripRadius)
        {
            _timer = 0f;
            if (!_warnedLeft)
            {
                _warnedLeft = true;
                OnWrongAction?.Invoke("Move LEFT hand to the left end  [WASD]");
            }
            return false;
        }
        else if (_warnedLeft) { _warnedLeft = false; OnCorrectAction?.Invoke(); }

        // ── Proximity: right hand near AnchorRight ────────────────────────
        float distRight = Vector3.Distance(_rightHand.InteractorPosition, _anchorRight.position);
        if (distRight > _gripRadius)
        {
            _timer = 0f;
            if (!_warnedRight)
            {
                _warnedRight = true;
                OnWrongAction?.Invoke("Move RIGHT hand to the right end  [Arrow keys]");
            }
            return false;
        }
        else if (_warnedRight) { _warnedRight = false; OnCorrectAction?.Invoke(); }
    
        // Temporary — remove after testing



        // ── Grip: both must be held simultaneously ────────────────────────
        bool leftGrip  = _leftHand.GripPressed;
        bool rightGrip = _rightHand.GripPressed;

        if (!leftGrip || !rightGrip)
        {
            _timer = 0f;
            if (!_warnedGrip)
            {
                _warnedGrip = true;
                if (!leftGrip && !rightGrip)
                    OnWrongAction?.Invoke("Hold BOTH grips  [Left Shift + Right Shift]");
                else if (!leftGrip)
                    OnWrongAction?.Invoke("Hold LEFT grip  [Left Shift]");
                else
                    OnWrongAction?.Invoke("Hold RIGHT grip  [Right Shift]");
            }
            return false;
        }
        else if (_warnedGrip) { _warnedGrip = false; OnCorrectAction?.Invoke(); }

        // ── Both in place and gripping — count hold time ──────────────────
        _timer += Time.deltaTime;
        return _timer >= _holdDuration;
    }
}