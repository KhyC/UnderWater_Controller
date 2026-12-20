using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SwimController : MonoBehaviour
{
    [Header("Nage")]
    [SerializeField, Min(0.1f)] private float swimSpeed = 4f;
    [SerializeField, Min(0.1f)] private float reverseSpeed = 1.5f;
    [SerializeField, Min(1f)] private float sprintMultiplier = 2f;
    [SerializeField, Min(0.1f)] private float swimResponse = 4f;
    [SerializeField, Min(0.1f)] private float glideResponse = 0.8f;
    [SerializeField, Min(0.1f)] private float brakeResponse = 6f;

    [Header("Rotation")]
    [SerializeField, Min(1f)] private float pitchSpeed = 90f;
    [SerializeField, Min(1f)] private float rollSpeed = 120f;
    [SerializeField, Min(0.1f)] private float rotationResponse = 8f;

    [Header("Assistance caméra")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField, Range(0f, 1f)] private float cameraSteerStrength = 1f;
    [SerializeField, Min(1f)] private float cameraSteerSpeed = 120f;
    [SerializeField, Min(0.1f)] private float cameraSteerFullSpeed = 3f;

    [Header("Limites & figures")]
    [SerializeField, Min(0f)] private float maxRollAngle = 90f;
    [SerializeField, Min(0.05f)] private float flipGestureDelay = 0.25f;
    [SerializeField, Min(0.1f)] private float flipDuration = 0.6f;
    [SerializeField, Min(0f)] private float rollAutoLevelDelay = 1.5f;
    [SerializeField, Min(0f)] private float rollAutoLevelSpeed = 45f;

    private const float GestureThreshold = 0.7f;

    private Rigidbody body;
    private Vector3 angularVelocity;

    private float pitchInput;
    private float rollInput;
    private float throttle;
    private float brake;
    private bool sprintHeld;

    private int lastPitchDirection;
    private float lastPitchTime = -10f;
    private int lastRollDirection;
    private float lastRollTime = -10f;
    private float lastRollInputTime = -10f;

    private bool isFlipping;
    private float flipElapsed;
    private Quaternion flipStartRotation;
    private Vector3 flipLocalAxis;
    private float flipAngleSign = 1f;

    public float Speed => body != null ? body.linearVelocity.magnitude : 0f;
    public Vector3 Velocity => body != null ? body.linearVelocity : Vector3.zero;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.freezeRotation = true;
        body.linearDamping = 0f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        pitchInput = SwimInput.ReadPitch();
        rollInput = SwimInput.ReadRoll();
        if (Mathf.Abs(rollInput) > 0.1f) lastRollInputTime = Time.time;
        throttle = SwimInput.ReadThrottle();
        brake = SwimInput.ReadBrake();
        sprintHeld = SwimInput.SprintHeld();

        if (isFlipping)
        {
            UpdateFlip(dt);
            return;
        }

        DetectGestures();
        if (isFlipping)
        {
            UpdateFlip(dt);
            return;
        }

        Vector3 targetAngular = Vector3.ClampMagnitude(
            new Vector3(pitchInput * pitchSpeed, 0f, rollInput * rollSpeed), 720f);
        angularVelocity = Vector3.Lerp(angularVelocity, targetAngular, 1f - Mathf.Exp(-rotationResponse * dt));

        body.MoveRotation(body.rotation * Quaternion.Euler(angularVelocity * dt));

        ApplyCameraSteer(dt);
        ClampRoll();
        AutoLevelRoll(dt);
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float sprintFactor = sprintHeld ? sprintMultiplier : 1f;

        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;

        Vector3 targetVelocity = Vector3.zero;
        float response = glideResponse;

        if (throttle > 0.01f)
        {
            targetVelocity = body.transform.forward * (throttle * swimSpeed * sprintFactor);
            response = swimResponse;
        }
        else if (brake > 0.01f)
        {
            response = brakeResponse;
            if (speed > 0.05f) targetVelocity = Vector3.zero;
            else targetVelocity = -body.transform.forward * (brake * reverseSpeed);
        }

        float t = 1f - Mathf.Exp(-response * dt);
        body.linearVelocity = Vector3.Lerp(velocity, targetVelocity, t);
    }

    private void ApplyCameraSteer(float dt)
    {
        if (throttle < 0.01f || cameraSteerStrength <= 0f) return;

        Transform cam = cameraTransform;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return;

        float speedFactor = Mathf.Clamp01(Speed / cameraSteerFullSpeed);
        float influence = cameraSteerStrength * (1f - speedFactor);
        if (influence < 0.001f) return;

        Quaternion delta = Quaternion.FromToRotation(body.transform.forward, cam.forward);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle < 0.01f) return;

        float step = Mathf.Min(angle, cameraSteerSpeed * influence * dt);
        body.MoveRotation(Quaternion.AngleAxis(step, axis) * body.rotation);
    }

    private void DetectGestures()
    {
        int pitchDirection = DirectionFromInput(pitchInput);
        if (pitchDirection != 0 && pitchDirection != lastPitchDirection)
        {
            if (lastPitchDirection != 0 && Time.time - lastPitchTime <= flipGestureDelay)
                RequestFlip(Vector3.right, pitchDirection);
            lastPitchDirection = pitchDirection;
            lastPitchTime = Time.time;
        }

        int rollDirection = DirectionFromInput(rollInput);
        if (rollDirection != 0 && rollDirection != lastRollDirection)
        {
            if (lastRollDirection != 0 && Time.time - lastRollTime <= flipGestureDelay)
                RequestFlip(Vector3.forward, rollDirection);
            lastRollDirection = rollDirection;
            lastRollTime = Time.time;
        }
    }

    private static int DirectionFromInput(float input)
    {
        if (input > GestureThreshold) return 1;
        if (input < -GestureThreshold) return -1;
        return 0;
    }

    private void RequestFlip(Vector3 localAxis, int direction)
    {
        if (isFlipping) return;
        isFlipping = true;
        flipElapsed = 0f;
        flipStartRotation = body.rotation;
        flipLocalAxis = localAxis;
        flipAngleSign = direction;
        angularVelocity = Vector3.zero;
    }

    private void UpdateFlip(float dt)
    {
        flipElapsed += dt;
        float t = Mathf.Clamp01(flipElapsed / flipDuration);
        Quaternion offset = Quaternion.AngleAxis(360f * flipAngleSign * t, flipLocalAxis);
        body.MoveRotation(flipStartRotation * offset);

        if (t >= 1f) isFlipping = false;
    }

    private void ClampRoll()
    {
        if (maxRollAngle <= 0f) return;
        if (!TryGetRollAngle(out float rollAngle, out Vector3 forward)) return;

        float excess = Mathf.Abs(rollAngle) - maxRollAngle;
        if (excess <= 0f) return;

        float correction = -Mathf.Sign(rollAngle) * excess;
        body.MoveRotation(Quaternion.AngleAxis(correction, forward) * body.rotation);
    }

    private void AutoLevelRoll(float dt)
    {
        if (rollAutoLevelDelay <= 0f || rollAutoLevelSpeed <= 0f) return;
        if (Time.time - lastRollInputTime < rollAutoLevelDelay) return;
        if (!TryGetRollAngle(out float rollAngle, out Vector3 forward)) return;
        if (Mathf.Abs(rollAngle) < 0.5f) return;

        float step = Mathf.Min(Mathf.Abs(rollAngle), rollAutoLevelSpeed * dt);
        float correction = -Mathf.Sign(rollAngle) * step;
        body.MoveRotation(Quaternion.AngleAxis(correction, forward) * body.rotation);
    }

    private bool TryGetRollAngle(out float rollAngle, out Vector3 forward)
    {
        rollAngle = 0f;
        forward = body.transform.forward;
        if (Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.95f) return false;

        Vector3 referenceUp = Vector3.ProjectOnPlane(Vector3.up, forward).normalized;
        if (referenceUp.sqrMagnitude < 0.0001f) return false;

        Vector3 up = body.transform.up;
        rollAngle = Mathf.Atan2(
            Vector3.Dot(Vector3.Cross(referenceUp, up), forward),
            Vector3.Dot(referenceUp, up)) * Mathf.Rad2Deg;
        return true;
    }
}
