using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SwimController : MonoBehaviour
{
    [Header("Propulsion")]
    [SerializeField, Min(0f)] private float waterDrag = 1.2f;
    [SerializeField, Min(0f)] private float mainThrust = 5f;
    [SerializeField, Min(0f)] private float reverseThrust = 2.5f;
    [SerializeField, Min(0f)] private float strafeThrust = 1.5f;
    [SerializeField, Min(0f)] private float verticalThrust = 1.5f;
    [SerializeField, Min(0.1f)] private float maxSpeed = 6f;
    [SerializeField, Min(0f)] private float brakeDeceleration = 8f;

    [Header("Rotation")]
    [SerializeField, Min(1f)] private float pitchSpeed = 90f;
    [SerializeField, Min(1f)] private float yawSpeed = 90f;
    [SerializeField, Min(1f)] private float rollSpeed = 120f;
    [SerializeField, Min(0.0001f)] private float mouseSensitivity = 0.15f;
    [SerializeField, Min(0.1f)] private float rotationResponse = 8f;

    private Rigidbody body;
    private Vector3 angularVelocity;
    private Vector2 mouseDelta;

    private float throttle;
    private float strafe;
    private float vertical;
    private float rollInput;
    private bool brakeHeld;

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
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector2 move = SwimInput.ReadMove();
        throttle = move.y;
        strafe = move.x;
        vertical = SwimInput.ReadVertical();
        rollInput = SwimInput.ReadRoll();
        brakeHeld = SwimInput.BrakeHeld();

        Vector2 stick = SwimInput.ReadRightStick();
        Vector2 mouse = SwimInput.ReadMouseDelta();

        float pitchRate = -stick.y * pitchSpeed - mouse.y * mouseSensitivity / dt;
        float yawRate = stick.x * yawSpeed + mouse.x * mouseSensitivity / dt;
        float rollRate = rollInput * rollSpeed;

        Vector3 targetAngular = Vector3.ClampMagnitude(new Vector3(pitchRate, yawRate, rollRate), 720f);
        angularVelocity = Vector3.Lerp(angularVelocity, targetAngular, 1f - Mathf.Exp(-rotationResponse * dt));

        body.MoveRotation(body.rotation * Quaternion.Euler(angularVelocity * dt));
    }

    private void FixedUpdate()
    {
        if (brakeHeld)
        {
            ApplyBrake();
        }
        else
        {
            float mainForce = throttle >= 0f ? throttle * mainThrust : throttle * reverseThrust;

            if (Mathf.Abs(mainForce) > 0.0001f)
                body.AddForce(body.transform.forward * mainForce, ForceMode.Acceleration);
            if (Mathf.Abs(strafe) > 0.0001f)
                body.AddForce(body.transform.right * strafe * strafeThrust, ForceMode.Acceleration);
            if (Mathf.Abs(vertical) > 0.0001f)
                body.AddForce(body.transform.up * vertical * verticalThrust, ForceMode.Acceleration);
        }

        ClampSpeed();
    }

    private void ApplyBrake()
    {
        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;
        if (speed < 0.001f) return;

        float decel = Mathf.Min(brakeDeceleration * Time.fixedDeltaTime, speed);
        body.linearVelocity = velocity - velocity / speed * decel;
    }

    private void ClampSpeed()
    {
        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;
        if (speed > maxSpeed) body.linearVelocity = velocity / speed * maxSpeed;
    }
}
