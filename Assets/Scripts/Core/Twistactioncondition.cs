using UnityEngine;

/// <summary>
/// Handles all twist-based grip actions: tighten, loosen, cap open, cap close.
///
/// DUAL VERIFICATION MODE (Quest 3):
/// Both hand rotation AND object rotation must agree before progress counts.
/// This catches slipping grips where the hand moves but the object doesn't follow.
///
/// SINGLE SIGNAL MODE (Editor):
/// Only the hand rotation is checked — the object visual is driven separately
/// by SequenceManager, so it always lags one frame and would cause constant
/// false "disagreement" warnings in the Editor.
///
/// Mode is controlled by the useDualVerification flag (false by default for Editor).
/// Set to true when deploying to Quest 3.
/// </summary>
public class TwistActionCondition : ICondition
{
    public enum TwistDirection { CW, CCW }

    private readonly Transform      _anchor;
    private readonly Transform      _hand;
    private readonly Transform      _object;
    private readonly TwistDirection _direction;
    private readonly float          _requiredDeg;
    private readonly float          _gripRadius;
    private readonly float          _gripHysteresis    = 0.05f;
    private readonly float          _jitter            = 0.1f;
    private readonly float          _agreementTolerance = 15f;
    private readonly bool           _useDualVerification;

    private Quaternion _lastHandRot;
    private Quaternion _lastObjectRot;
    private float      _accumulated;
    private bool       _gripLost;
    private bool       _wrongDirection;
    private bool       _disagreeing;

    public event System.Action<string> OnWrongAction;
    public event System.Action         OnGripReacquired;
    public event System.Action         OnDirectionCorrected;

    public float Progress           => Mathf.Clamp01(_accumulated / _requiredDeg);
    public float AccumulatedDegrees => _direction == TwistDirection.CW ? -_accumulated : _accumulated;

    /// <param name="useDualVerification">
    /// false (default) = Editor mode, hand signal only.
    /// true = Quest 3 mode, hand AND object must agree.
    /// </param>
    public TwistActionCondition(
        Transform      anchor,
        Transform      hand,
        Transform      objectTransform,
        TwistDirection direction,
        float          requiredDegrees      = 360f,
        float          gripRadius           = 0.3f,
        bool           useDualVerification  = false)
    {
        _anchor               = anchor;
        _hand                 = hand;
        _object               = objectTransform;
        _direction            = direction;
        _requiredDeg          = requiredDegrees;
        _gripRadius           = gripRadius;
        _useDualVerification  = useDualVerification;
    }

    public void OnStepBegin()
    {
        _lastHandRot    = _hand.rotation;
        _lastObjectRot  = _object != null ? _object.rotation : Quaternion.identity;
        _accumulated    = 0f;
        _gripLost       = false;
        _wrongDirection = false;
        _disagreeing    = false;
    }

    public void OnStepEnd()
    {
        OnWrongAction        = null;
        OnGripReacquired     = null;
        OnDirectionCorrected = null;
    }

    public bool Check()
    {
        if (_anchor == null || _hand == null) return false;

        // ── Grip check ────────────────────────────────────────────────────
        float dist       = Vector3.Distance(_hand.position, _anchor.position);
        float loseRadius = _gripRadius + _gripHysteresis;
        float gainRadius = _gripRadius;

        if (_gripLost)
        {
            if (dist > gainRadius)
            {
                _lastHandRot   = _hand.rotation;
                if (_object != null) _lastObjectRot = _object.rotation;
                return false;
            }
            _gripLost       = false;
            _wrongDirection = false;
            OnGripReacquired?.Invoke();
        }
        else
        {
            if (dist > loseRadius)
            {
                _gripLost       = true;
                _accumulated    = 0f;
                _wrongDirection = false;
                _disagreeing    = false;
                OnWrongAction?.Invoke("Move your hand closer to grip!");
                _lastHandRot   = _hand.rotation;
                if (_object != null) _lastObjectRot = _object.rotation;
                return false;
            }
        }

        Vector3 axis = _anchor.up;

        // ── Hand signal ───────────────────────────────────────────────────
        float handAngle = ExtractTwistAngle(_hand.rotation, _lastHandRot, axis, out bool handMoved);
        _lastHandRot = _hand.rotation;

        float signedAngle;

        if (_useDualVerification && _object != null)
        {
            // ── Quest 3: dual verification ────────────────────────────────
            float objectAngle = ExtractTwistAngle(_object.rotation, _lastObjectRot, axis, out bool objectMoved);
            _lastObjectRot = _object.rotation;

            if (!handMoved && !objectMoved) return false;

            if (handMoved && objectMoved)
            {
                bool  sameSign = Mathf.Sign(handAngle) == Mathf.Sign(objectAngle);
                float magDiff  = Mathf.Abs(Mathf.Abs(handAngle) - Mathf.Abs(objectAngle));
                bool  agree    = sameSign && magDiff <= _agreementTolerance;

                if (!agree)
                {
                    if (!_disagreeing)
                    {
                        _disagreeing = true;
                        OnWrongAction?.Invoke("Grip seems to be slipping — re-grip and try again!");
                    }
                    return false;
                }
                _disagreeing  = false;
                signedAngle   = Mathf.Abs(handAngle) < Mathf.Abs(objectAngle) ? handAngle : objectAngle;
            }
            else
            {
                signedAngle = handMoved ? handAngle : objectAngle;
            }
        }
        else
        {
            // ── Editor: hand signal only ──────────────────────────────────
            if (!handMoved) return false;
            signedAngle = handAngle;
        }

        if (Mathf.Abs(signedAngle) < _jitter) return false;

        bool isCorrect = _direction == TwistDirection.CW ? signedAngle < 0f : signedAngle > 0f;

        if (isCorrect)
        {
            _accumulated += Mathf.Abs(signedAngle);
            if (_wrongDirection)
            {
                _wrongDirection = false;
                OnDirectionCorrected?.Invoke();
            }
        }
        else
        {
            _accumulated = Mathf.Max(0f, _accumulated - Mathf.Abs(signedAngle));
            if (!_wrongDirection)
            {
                _wrongDirection = true;
                string label = _direction == TwistDirection.CW ? "CLOCKWISE" : "COUNTER-CLOCKWISE";
                OnWrongAction?.Invoke("Twist " + label + "!");
            }
        }

        return _accumulated >= _requiredDeg;
    }

    private float ExtractTwistAngle(
        Quaternion current, Quaternion last, Vector3 axis, out bool hasMeaningfulTwist)
    {
        hasMeaningfulTwist = false;
        Quaternion delta   = current * Quaternion.Inverse(last);

        Vector3 proj = Vector3.Project(
            new Vector3(delta.x, delta.y, delta.z), axis);

        Quaternion twist = new Quaternion(proj.x, proj.y, proj.z, delta.w);

        float mag = Mathf.Sqrt(
            twist.x * twist.x + twist.y * twist.y +
            twist.z * twist.z + twist.w * twist.w);

        if (mag < 0.0001f) return 0f;

        twist = new Quaternion(
            twist.x / mag, twist.y / mag,
            twist.z / mag, twist.w / mag);

        twist.ToAngleAxis(out float angleDeg, out Vector3 twistAxis);

        if (Mathf.Abs(angleDeg) < _jitter) return 0f;

        hasMeaningfulTwist = true;
        return angleDeg * Mathf.Sign(Vector3.Dot(twistAxis, axis));
    }
}