using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SwimController))]
public class SwimSecondaryMotion : MonoBehaviour
{
    [Header("Détection des chaînes")]
    [Tooltip("Préfixes des bones à animer (noms du type Préfixe_001).")]
    [SerializeField] private string[] boneNamePrefixes = { "Tentacle", "TinyWing", "LargeWing" };

    [Header("Suivi du mouvement")]
    [Tooltip("Réactivité globale du suivi (plus petit = plus de retard).")]
    [SerializeField, Min(0.1f)] private float followSpeed = 4f;
    [Tooltip("Retard additionnel par bone le long de la chaîne.")]
    [SerializeField, Min(0f)] private float delayPerBone = 0.25f;
    [Tooltip("Déviation monde maximale d'un bone.")]
    [SerializeField, Min(0f)] private float maxAngle = 45f;
    [Tooltip("Vitesse en dessous de laquelle les bones reviennent au repos.")]
    [SerializeField, Min(0f)] private float speedThreshold = 0.2f;
    [Tooltip("Force du suivi du mouvement de l'avatar (0 = désactivé).")]
    [SerializeField, Range(0f, 1f)] private float strength = 0.8f;

    private class ChainBone
    {
        public int index;
        public Transform bone;
    }

    private class BoneState
    {
        public Transform bone;
        public Quaternion restLocalRotation;
        public Vector3 restDirection;
        public float weight;
        public float followRate;
        public Quaternion deviation = Quaternion.identity;
        public Quaternion parentRotationSmooth = Quaternion.identity;
    }

    private class ChainState
    {
        public readonly List<BoneState> bones = new List<BoneState>();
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

            ChainState chain = new ChainState();
            int count = pair.Value.Count;

            for (int i = 0; i < count; i++)
            {
                Transform bone = pair.Value[i].bone;
                Vector3 restDirection;

                if (i + 1 < count && pair.Value[i + 1].bone.parent == bone)
                {
                    restDirection = pair.Value[i + 1].bone.localPosition.normalized;
                }
                else if (i > 0)
                {
                    restDirection = chain.bones[i - 1].restDirection;
                }
                else
                {
                    restDirection = Vector3.up;
                }

                chain.bones.Add(new BoneState
                {
                    bone = bone,
                    restLocalRotation = bone.localRotation,
                    restDirection = restDirection,
                    weight = (i + 1f) / count,
                    followRate = followSpeed / (1f + delayPerBone * i),
                    parentRotationSmooth = bone.parent != null ? bone.parent.rotation : Quaternion.identity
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
        Vector3 trailWorld = moving ? -velocity.normalized : Vector3.zero;

        foreach (ChainState chain in chains)
        {
            foreach (BoneState state in chain.bones)
            {
                Transform parent = state.bone.parent;
                Quaternion parentRotation = parent != null ? parent.rotation : Quaternion.identity;
                float t = 1f - Mathf.Exp(-state.followRate * dt);
                state.parentRotationSmooth = Quaternion.Slerp(state.parentRotationSmooth, parentRotation, t);

                Vector3 restWorldDirection = state.parentRotationSmooth * state.restDirection;
                Vector3 desiredWorldDirection = restWorldDirection;

                if (moving)
                {
                    Quaternion toTrail = Quaternion.FromToRotation(restWorldDirection, trailWorld);
                    toTrail.ToAngleAxis(out float angle, out Vector3 axis);
                    if (angle > maxAngle) toTrail = Quaternion.AngleAxis(maxAngle, axis);

                    float weight = strength * state.weight;
                    Quaternion deltaWorld = Quaternion.Slerp(Quaternion.identity, toTrail, weight);
                    desiredWorldDirection = deltaWorld * restWorldDirection;
                }

                Vector3 desiredLocalDirection = Quaternion.Inverse(parentRotation) * desiredWorldDirection;
                Quaternion delta = Quaternion.FromToRotation(state.restDirection, desiredLocalDirection);

                state.deviation = Quaternion.Slerp(state.deviation, delta, t);
                state.bone.localRotation = state.restLocalRotation * state.deviation;
            }
        }
    }
}
