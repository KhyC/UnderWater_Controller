using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SwimController))]
public class SwimSecondaryMotion : MonoBehaviour
{
    [Header("Détection des chaînes")]
    [SerializeField] private string[] boneNamePrefixes = { "Tentacle", "TinyWing", "LargeWing" };

    [Header("Suivi avec retard")]
    [SerializeField, Min(0.1f)] private float followSpeed = 3f;
    [SerializeField, Min(0f)] private float delayPerBone = 0.35f;
    [SerializeField, Min(0f)] private float maxAngle = 60f;
    [SerializeField, Min(0f)] private float speedThreshold = 0.2f;

    private class BoneState
    {
        public Transform bone;
        public Quaternion restLocalRotation;
        public float weight;
        public float followRate;
        public Quaternion deviation = Quaternion.identity;
    }

    private class ChainState
    {
        public Transform rootBone;
        public Vector3 restDirection;
        public readonly List<BoneState> bones = new List<BoneState>();
    }

    private class ChainBone
    {
        public int index;
        public Transform bone;
    }

    private readonly List<ChainState> chains = new List<ChainState>();
    private SwimController swimmer;

    private void Awake()
    {
        swimmer = GetComponent<SwimController>();
        BuildChains();

        if (chains.Count == 0)
            Debug.LogWarning("SwimSecondaryMotion : aucune chaîne de bones détectée sur " + name, this);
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

        foreach (KeyValuePair<string, List<ChainBone>> pair in groups)
        {
            pair.Value.Sort((a, b) => a.index.CompareTo(b.index));
            if (pair.Value.Count < 2) continue;

            ChainState chain = new ChainState
            {
                rootBone = pair.Value[0].bone,
                restDirection = pair.Value[1].bone.localPosition.normalized
            };

            int count = pair.Value.Count;
            float weightSum = count * (count + 1) / 2f;
            for (int i = 0; i < count; i++)
            {
                chain.bones.Add(new BoneState
                {
                    bone = pair.Value[i].bone,
                    restLocalRotation = pair.Value[i].bone.localRotation,
                    weight = (i + 1f) / weightSum,
                    followRate = followSpeed / (1f + delayPerBone * i)
                });
            }
            chains.Add(chain);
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
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        Vector3 velocity = swimmer.Velocity;
        bool moving = velocity.magnitude > speedThreshold;

        foreach (ChainState chain in chains)
        {
            Quaternion delta = Quaternion.identity;

            if (moving)
            {
                Vector3 trailWorld = -velocity.normalized;
                Vector3 trailLocal = Quaternion.Inverse(chain.rootBone.rotation) * trailWorld;
                delta = Quaternion.FromToRotation(chain.restDirection, trailLocal);

                delta.ToAngleAxis(out float angle, out Vector3 axis);
                if (angle > maxAngle) delta = Quaternion.AngleAxis(maxAngle, axis);
            }

            foreach (BoneState state in chain.bones)
            {
                Quaternion target = Quaternion.Slerp(Quaternion.identity, delta, state.weight);
                float t = 1f - Mathf.Exp(-state.followRate * dt);
                state.deviation = Quaternion.Slerp(state.deviation, target, t);
                state.bone.localRotation = state.restLocalRotation * state.deviation;
            }
        }
    }
}
