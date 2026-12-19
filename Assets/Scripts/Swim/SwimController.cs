using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SwimController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    [Header("Nage")]
    [SerializeField, Min(0f)] private float waterDrag = 1.2f;
    [SerializeField, Min(0f)] private float swimAcceleration = 4f;
    [SerializeField, Min(0f)] private float glideAcceleration = 0.8f;
    [SerializeField, Min(0f)] private float glideSpeed = 1f;
    [SerializeField, Min(0.1f)] private float maxSpeed = 6f;
    [SerializeField, Min(0f)] private float brakeDeceleration = 8f;

    [Header("Battement")]
    [SerializeField, Min(0f)] private float burstSpeed = 4f;
    [SerializeField, Min(0.05f)] private float burstCooldown = 0.8f;

    [Header("Orientation")]
    [SerializeField, Min(0.1f)] private float turnSpeed = 5f;
    [SerializeField, Min(0f)] private float orientationSpeedThreshold = 0.3f;

    [Header("Cabriole")]
    [SerializeField, Min(0.1f)] private float flipDuration = 0.7f;
    [SerializeField, Min(0f)] private float flipImpulse = 3f;
    [SerializeField, Min(0.05f)] private float doubleTapDelay = 0.3f;

    private Rigidbody body;
    private Vector2 moveInput;
    private bool burstRequested;
    private bool flipRequested;
    private int flipDirection;
    private bool brakeHeld;
    private float burstReadyAt;
    private int lastTappedDirection;
    private float lastTapTime = -10f;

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
        body.linearDamping = waterDrag;
    }

    private void OnValidate()
    {
        Rigidbody rigidbodyComponent = GetComponent<Rigidbody>();
        if (rigidbodyComponent != null) rigidbodyComponent.linearDamping = waterDrag;
    }

    private void Update()
    {
        moveInput = SwimInput.ReadMove();
        brakeHeld = SwimInput.BrakeHeld();

        if (SwimInput.BurstPressed()) burstRequested = true;

        if (SwimInput.FlipPressed())
        {
            flipRequested = true;
            flipDirection = 0;
        }

        int tapped = SwimInput.DoubleTappedDirection();
        if (tapped != 0)
        {
            if (tapped == lastTappedDirection && Time.time - lastTapTime <= doubleTapDelay)
            {
                flipRequested = true;
                flipDirection = tapped;
                lastTapTime = -10f;
            }
            else
            {
                lastTappedDirection = tapped;
                lastTapTime = Time.time;
            }
        }
    }

    private void FixedUpdate()
    {
        Vector3 intent = ComputeIntent();

        if (burstRequested)
        {
            burstRequested = false;
            TryBurst(intent);
        }

        if (flipRequested)
        {
            flipRequested = false;
            TryStartFlip(intent);
        }

        if (isFlipping) UpdateFlip();

        if (brakeHeld) ApplyBrake();
        else if (intent.sqrMagnitude > 0.0001f) body.AddForce(intent * swimAcceleration, ForceMode.Acceleration);
        else ApplyGlide();

        ClampSpeed();

        if (!isFlipping) UpdateOrientation(intent);
    }

    private Vector3 ComputeIntent()
    {
        if (moveInput.sqrMagnitude < 0.0001f) return Vector3.zero;

        Transform cam = cameraTransform;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return Vector3.zero;

        Vector3 direction = cam.forward * moveInput.y + cam.right * moveInput.x;
        return direction.sqrMagnitude > 1f ? direction.normalized : direction;
    }

    private void ApplyGlide()
    {
        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;
        if (speed >= glideSpeed) return;

        Vector3 direction = speed > orientationSpeedThreshold ? velocity.normalized : transform.forward;
        body.AddForce(direction * glideAcceleration, ForceMode.Acceleration);
    }

    private void ApplyBrake()
    {
        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;
        if (speed < 0.001f) return;

        float decel = Mathf.Min(brakeDeceleration * Time.fixedDeltaTime, speed);
        body.linearVelocity = velocity - velocity / speed * decel;
    }

    private void TryBurst(Vector3 intent)
    {
        if (Time.time < burstReadyAt) return;
        burstReadyAt = Time.time + burstCooldown;

        Vector3 direction = intent.sqrMagnitude > 0.0001f ? intent.normalized : transform.forward;
        body.AddForce(direction * burstSpeed, ForceMode.VelocityChange);
    }

    private void ClampSpeed()
    {
        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;
        if (speed > maxSpeed) body.linearVelocity = velocity / speed * maxSpeed;
    }

    private void UpdateOrientation(Vector3 intent)
    {
        Vector3 velocity = body.linearVelocity;
        Vector3 direction = Vector3.zero;

        if (velocity.magnitude > orientationSpeedThreshold) direction = velocity.normalized;
        else if (intent.sqrMagnitude > 0.0001f) direction = intent.normalized;

        if (direction == Vector3.zero) return;

        Vector3 up = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
        Quaternion target = Quaternion.LookRotation(direction, up);
        float t = 1f - Mathf.Exp(-turnSpeed * Time.fixedDeltaTime);
        body.MoveRotation(Quaternion.Slerp(body.rotation, target, t));
    }

    private void TryStartFlip(Vector3 intent)
    {
        if (isFlipping) return;

        int direction = flipDirection;
        if (direction == 0)
        {
            if (moveInput.sqrMagnitude > 0.0001f && Mathf.Abs(moveInput.x) > Mathf.Abs(moveInput.y))
                direction = moveInput.x > 0f ? 4 : 3;
            else if (moveInput.sqrMagnitude > 0.0001f)
                direction = moveInput.y > 0f ? 1 : 2;
            else
                direction = 1;
        }

        flipLocalAxis = direction >= 3 ? Vector3.forward : Vector3.right;
        flipAngleSign = direction == 2 || direction == 3 ? -1f : 1f;

        isFlipping = true;
        flipElapsed = 0f;
        flipStartRotation = body.rotation;

        Vector3 impulseDirection = intent.sqrMagnitude > 0.0001f ? intent.normalized : transform.forward;
        body.AddForce(impulseDirection * flipImpulse, ForceMode.VelocityChange);
    }

    private void UpdateFlip()
    {
        flipElapsed += Time.fixedDeltaTime;
        float t = Mathf.Clamp01(flipElapsed / flipDuration);
        Quaternion offset = Quaternion.AngleAxis(360f * flipAngleSign * t, flipLocalAxis);
        body.MoveRotation(flipStartRotation * offset);

        if (t >= 1f) isFlipping = false;
    }
}
