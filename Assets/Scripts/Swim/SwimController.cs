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

    private Rigidbody body;
    private Vector3 angularVelocity;

    private float pitchInput;
    private float rollInput;
    private float throttle;
    private float brake;
    private bool sprintHeld;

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
        throttle = SwimInput.ReadThrottle();
        brake = SwimInput.ReadBrake();
        sprintHeld = SwimInput.SprintHeld();

        Vector3 targetAngular = Vector3.ClampMagnitude(
            new Vector3(pitchInput * pitchSpeed, 0f, rollInput * rollSpeed), 720f);
        angularVelocity = Vector3.Lerp(angularVelocity, targetAngular, 1f - Mathf.Exp(-rotationResponse * dt));

        body.MoveRotation(body.rotation * Quaternion.Euler(angularVelocity * dt));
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
}
