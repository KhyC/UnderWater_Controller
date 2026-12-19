using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SwimController : MonoBehaviour
{
    [Header("Propulsion")]
    [SerializeField, Min(0f)] private float waterDrag = 1.2f;
    [SerializeField, Min(0f)] private float mainThrust = 5f;
    [SerializeField, Min(0f)] private float reverseThrust = 2.5f;
    [SerializeField, Min(0.1f)] private float maxSpeed = 6f;
    [SerializeField, Min(0f)] private float brakeDeceleration = 8f;
    [SerializeField, Min(1f)] private float sprintMultiplier = 2f;

    [Header("Rotation")]
    [SerializeField, Min(1f)] private float pitchSpeed = 90f;
    [SerializeField, Min(1f)] private float yawSpeed = 90f;
    [SerializeField, Min(1f)] private float rollSpeed = 120f;
    [SerializeField, Min(0.1f)] private float rotationResponse = 8f;

    private Rigidbody body;
    private Vector3 angularVelocity;

    private float throttle;
    private float brake;
    private float rollInput;
    private bool sprintHeld;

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

        Vector2 steering = SwimInput.ReadSteering();
        throttle = SwimInput.ReadThrottle();
        brake = SwimInput.ReadBrake();
        rollInput = SwimInput.ReadRoll();
        sprintHeld = SwimInput.SprintHeld();

        float pitchRate = steering.y * pitchSpeed;
        float yawRate = steering.x * yawSpeed;
        float rollRate = rollInput * rollSpeed;

        Vector3 targetAngular = Vector3.ClampMagnitude(new Vector3(pitchRate, yawRate, rollRate), 720f);
        angularVelocity = Vector3.Lerp(angularVelocity, targetAngular, 1f - Mathf.Exp(-rotationResponse * dt));

        body.MoveRotation(body.rotation * Quaternion.Euler(angularVelocity * dt));
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float sprintFactor = sprintHeld ? sprintMultiplier : 1f;

        if (throttle > 0.01f)
            body.AddForce(body.transform.forward * throttle * mainThrust * sprintFactor, ForceMode.Acceleration);

        if (brake > 0.01f)
        {
            Vector3 velocity = body.linearVelocity;
            float speed = velocity.magnitude;

            if (speed > 0.05f)
            {
                float decel = Mathf.Min(brakeDeceleration * brake * dt, speed);
                body.linearVelocity = velocity - velocity / speed * decel;
            }
            else if (throttle < 0.01f)
            {
                body.AddForce(body.transform.forward * (-brake * reverseThrust), ForceMode.Acceleration);
            }
        }

        ClampSpeed(maxSpeed * sprintFactor);
    }

    private void ClampSpeed(float limit)
    {
        Vector3 velocity = body.linearVelocity;
        float speed = velocity.magnitude;
        if (speed > limit) body.linearVelocity = velocity / speed * limit;
    }
}
