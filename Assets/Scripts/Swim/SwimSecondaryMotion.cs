using System.Collections.Generic;
using UnityEngine;

public class SwimSecondaryMotion : MonoBehaviour
{
    [Header("Détection des chaînes")]
    [SerializeField] private string[] boneNamePrefixes = { "Tentacle", "TinyWing", "LargeWing" };

    [Header("Ressort")]
    [SerializeField, Min(0.1f)] private float stiffness = 60f;
    [SerializeField, Min(0.1f)] private float damping = 8f;
    [SerializeField, Min(0f)] private float maxLagAngle = 40f;

    [Header("Influence du mouvement")]
    [SerializeField, Min(0f)] private float accelerationInfluence = 2f;
    [SerializeField, Min(0f)] private float angularInfluence = 0.05f;

    [Header("Ondulation idle")]
    [SerializeField, Min(0f)] private float waveAmplitude = 4f;
    [SerializeField, Min(0f)] private float waveSpeed = 2f;
    [SerializeField, Range(0, 2)] private int waveAxis = 0;

    private class ChainBone
    {
        public int index;
        public Transform bone;
    }

    private class BoneState
    {
        public Transform bone;
        public Quaternion restLocalRotation;
        public float depthWeight;
        public float phase;
        public Vector3 lag;
        public Vector3 lagVelocity;
    }

    private readonly List<BoneState> states = new List<BoneState>();
    private Transform root;
    private Vector3 previousPosition;
    private Quaternion previousRotation = Quaternion.identity;
    private Vector3 previousVelocity;
    private bool initialized;

    private void Awake()
    {
        root = transform;
        BuildChains();
        previousPosition = root.position;
        previousRotation = root.rotation;
        initialized = states.Count > 0;
    }

    private void BuildChains()
    {
        SkinnedMeshRenderer skin = GetComponentInChildren<SkinnedMeshRenderer>();
        if (skin == null || skin.bones == null) return;

        Dictionary<string, List<ChainBone>> groups = new Dictionary<string, List<ChainBone>>();
        foreach (Transform bone in skin.bones)
        {
            if (bone == null) continue;

            string boneName = bone.name;
            int separator = boneName.LastIndexOf('_');
            if (separator <= 0) continue;
            if (!int.TryParse(boneName.Substring(separator + 1), out int index)) continue;

            string prefix = boneName.Substring(0, separator);
            if (!MatchesPrefix(prefix)) continue;

            if (!groups.TryGetValue(prefix, out List<ChainBone> group))
            {
                group = new List<ChainBone>();
                groups[prefix] = group;
            }
            group.Add(new ChainBone { index = index, bone = bone });
        }

        int chainIndex = 0;
        foreach (KeyValuePair<string, List<ChainBone>> pair in groups)
        {
            pair.Value.Sort((a, b) => a.index.CompareTo(b.index));
            int count = pair.Value.Count;

            for (int i = 0; i < count; i++)
            {
                states.Add(new BoneState
                {
                    bone = pair.Value[i].bone,
                    restLocalRotation = pair.Value[i].bone.localRotation,
                    depthWeight = count > 1 ? (i + 1f) / count : 1f,
                    phase = chainIndex * 1.7f + i * 0.6f
                });
            }
            chainIndex++;
        }
    }

    private bool MatchesPrefix(string prefix)
    {
        foreach (string allowed in boneNamePrefixes)
        {
            if (prefix.StartsWith(allowed)) return true;
        }
        return false;
    }

    private void Update()
    {
        if (!initialized) return;

        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        Vector3 position = root.position;
        Quaternion rotation = root.rotation;

        Vector3 velocity = (position - previousPosition) / dt;
        Vector3 acceleration = Vector3.ClampMagnitude((velocity - previousVelocity) / dt, 50f);

        Quaternion delta = rotation * Quaternion.Inverse(previousRotation);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f) angle -= 360f;
        Vector3 angularVelocity = Vector3.ClampMagnitude(axis * (angle / dt), 720f);

        Quaternion inverseRoot = Quaternion.Inverse(rotation);
        Vector3 localAcceleration = inverseRoot * acceleration;
        Vector3 localAngularVelocity = inverseRoot * angularVelocity;

        foreach (BoneState state in states)
        {
            Vector3 target = -localAcceleration * accelerationInfluence - localAngularVelocity * angularInfluence;
            target = Vector3.ClampMagnitude(target * state.depthWeight, maxLagAngle);

            state.lagVelocity += (target - state.lag) * stiffness * dt;
            state.lagVelocity -= state.lagVelocity * damping * dt;
            state.lag += state.lagVelocity * dt;

            float wave = Mathf.Sin(Time.time * waveSpeed + state.phase) * waveAmplitude * state.depthWeight;
            Vector3 euler = state.lag;
            euler[waveAxis] += wave;

            state.bone.localRotation = state.restLocalRotation * Quaternion.Euler(euler);
        }

        previousPosition = position;
        previousRotation = rotation;
        previousVelocity = velocity;
    }
}
