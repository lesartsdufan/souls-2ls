using System;
using System.Collections.Generic;
using UnityEngine;

namespace ME.SoulsHKX
{
    [ExecuteAlways]
    public sealed class HKXAvatarRig : MonoBehaviour
    {
        [SerializeField]
        private HKXAvatar avatar;

        [SerializeField]
        private string rootName = "HKX Avatar";

        [SerializeField]
        private Transform targetRoot;

        [SerializeField]
        private bool transferPose = true;

        [SerializeField]
        private bool drawGizmos = true;

        [SerializeField]
        private Color gizmoColor = new Color(0.15f, 0.85f, 1f, 0.85f);

        [SerializeField]
        private float gizmoSize = 0.01f;

        [SerializeField]
        private Transform virtualRoot;

        private readonly List<Transform> virtualBones = new List<Transform>();
        private readonly List<BoneMatch> matches = new List<BoneMatch>();
        private bool rebuildRequested;

        public HKXAvatar Avatar => avatar;

        public Transform VirtualRoot => virtualRoot;

        public Animator Animator => virtualRoot == null ? null : virtualRoot.GetComponent<Animator>();

        public IReadOnlyList<Transform> VirtualBones => virtualBones;

        private void Start()
        {
            drawGizmos = false;
        }

        private void OnEnable()
        {
            rebuildRequested = !InitializeExistingRig();
        }

        private void OnValidate()
        {
            rebuildRequested = true;
        }

        private void Update()
        {
            if (rebuildRequested)
            {
                RebuildRig();
            }

            if (!Application.IsPlaying(gameObject))
            {
                TransferPose(false);
            }
        }

        private void LateUpdate()
        {
            if (Application.IsPlaying(gameObject))
            {
                TransferPose(true);
            }
        }

        [ContextMenu("Rebuild Rig")]
        public void RebuildRig()
        {
            rebuildRequested = false;
            virtualBones.Clear();
            matches.Clear();

            if (avatar == null)
            {
                ClearVirtualBones();
                return;
            }

            EnsureVirtualRoot();
            ClearVirtualBones();
            BuildVirtualBones();
            BuildMatches();
            TransferPose(true);

            if (Application.IsPlaying(gameObject))
            {
                Animator animator = Animator;
                if (animator != null)
                {
                    animator.Rebind();
                    animator.Update(0);
                }
            }
        }

        private bool InitializeExistingRig()
        {
            virtualBones.Clear();
            matches.Clear();

            if (avatar == null || virtualRoot == null || virtualRoot.parent != transform)
            {
                return false;
            }

            foreach (HKXAvatarBone bone in avatar.Bones)
            {
                Transform expectedParent = bone.ParentIndex < 0 ? virtualRoot : virtualBones[bone.ParentIndex];
                Transform existingBone = FindDirectChild(expectedParent, bone.Name);
                if (existingBone == null)
                {
                    virtualBones.Clear();
                    return false;
                }

                virtualBones.Add(existingBone);
            }

            BuildMatches();
            return true;
        }

        private void EnsureVirtualRoot()
        {
            if (virtualRoot == null)
            {
                GameObject rootObject = new GameObject(GetRootName());
                virtualRoot = rootObject.transform;
                virtualRoot.SetParent(transform, false);
            }

            virtualRoot.name = GetRootName();
            virtualRoot.localPosition = Vector3.zero;
            virtualRoot.localRotation = Quaternion.identity;
            virtualRoot.localScale = Vector3.one;

            if (virtualRoot.GetComponent<Animator>() == null)
            {
                virtualRoot.gameObject.AddComponent<Animator>();
            }
        }

        private void ClearVirtualBones()
        {
            if (virtualRoot == null)
            {
                return;
            }

            for (int index = virtualRoot.childCount - 1; index >= 0; index--)
            {
                GameObject child = virtualRoot.GetChild(index).gameObject;
                if (Application.IsPlaying(gameObject))
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        private void BuildVirtualBones()
        {
            foreach (HKXAvatarBone bone in avatar.Bones)
            {
                GameObject boneObject = new GameObject(bone.Name);
                Transform boneTransform = boneObject.transform;
                Transform parent = bone.ParentIndex < 0 ? virtualRoot : virtualBones[bone.ParentIndex];
                boneTransform.SetParent(parent, false);
                boneTransform.localPosition = ConvertPosition(bone.Translation);
                boneTransform.localRotation = ConvertRotation(bone.Rotation);
                boneTransform.localScale = bone.Scale;
                virtualBones.Add(boneTransform);
            }
        }

        private void BuildMatches()
        {
            Transform searchRoot = targetRoot == null ? transform : targetRoot;
            Dictionary<string, List<Transform>> targetsByName = new Dictionary<string, List<Transform>>(StringComparer.Ordinal);

            foreach (Transform candidate in searchRoot.GetComponentsInChildren<Transform>(true))
            {
                if (virtualRoot != null && (candidate == virtualRoot || candidate.IsChildOf(virtualRoot)))
                {
                    continue;
                }

                if (!targetsByName.TryGetValue(candidate.name, out List<Transform> candidates))
                {
                    candidates = new List<Transform>();
                    targetsByName.Add(candidate.name, candidates);
                }

                candidates.Add(candidate);
            }

            for (int index = 0; index < avatar.Bones.Count; index++)
            {
                HKXAvatarBone bone = avatar.Bones[index];
                if (!targetsByName.TryGetValue(bone.Name, out List<Transform> candidates))
                {
                    continue;
                }

                if (candidates.Count != 1)
                {
                    Debug.LogWarning($"Bone '{bone.Name}' has {candidates.Count} target matches and will not be transferred.", this);
                    continue;
                }

                matches.Add(new BoneMatch(virtualBones[index], candidates[0]));
            }
        }

        private void TransferPose(bool force)
        {
            if (!transferPose)
            {
                return;
            }

            foreach (BoneMatch match in matches)
            {
                if (!force && !match.SourceChanged())
                {
                    continue;
                }

                match.ApplyToTarget();
                match.RememberSourcePose();
            }
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos || virtualBones.Count == 0)
            {
                return;
            }

            Gizmos.color = gizmoColor;
            foreach (Transform bone in virtualBones)
            {
                if (bone == null)
                {
                    continue;
                }

                Gizmos.DrawSphere(bone.position, gizmoSize);
                if (bone.parent != null && bone.parent != virtualRoot)
                {
                    Gizmos.DrawLine(bone.parent.position, bone.position);
                }
            }
        }

        private string GetRootName()
        {
            return string.IsNullOrWhiteSpace(rootName) ? "HKX Avatar" : rootName.Trim();
        }

        private static Transform FindDirectChild(Transform parent, string childName)
        {
            for (int index = 0; index < parent.childCount; index++)
            {
                Transform child = parent.GetChild(index);
                if (string.Equals(child.name, childName, StringComparison.Ordinal))
                {
                    return child;
                }
            }

            return null;
        }

        private static Vector3 ConvertPosition(Vector3 value)
        {
            return new Vector3(-value.x, value.y, -value.z);
        }

        private static Quaternion ConvertRotation(Quaternion value)
        {
            return new Quaternion(-value.x, value.y, -value.z, value.w);
        }

        private sealed class BoneMatch
        {
            private Vector3 lastSourcePosition;
            private Quaternion lastSourceRotation;
            private readonly Vector3 sourceBindPosition;
            private readonly Quaternion sourceBindRotation;
            private readonly Vector3 targetBindPosition;
            private readonly Quaternion targetBindRotation;
            private bool hasSourcePose;

            public BoneMatch(Transform source, Transform target)
            {
                Source = source;
                Target = target;
                sourceBindPosition = source.position;
                sourceBindRotation = source.rotation;
                targetBindPosition = target.position;
                targetBindRotation = target.rotation;
            }

            public Transform Source { get; }

            public Transform Target { get; }

            public bool SourceChanged()
            {
                return !hasSourcePose ||
                    Source.position != lastSourcePosition ||
                    Source.rotation != lastSourceRotation;
            }

            public void RememberSourcePose()
            {
                lastSourcePosition = Source.position;
                lastSourceRotation = Source.rotation;
                hasSourcePose = true;
            }

            public void ApplyToTarget()
            {
                Vector3 positionDelta = Source.position - sourceBindPosition;
                Quaternion rotationDelta = Source.rotation * Quaternion.Inverse(sourceBindRotation);
                Target.SetPositionAndRotation(
                    targetBindPosition + positionDelta,
                    rotationDelta * targetBindRotation);
            }
        }
    }
}
