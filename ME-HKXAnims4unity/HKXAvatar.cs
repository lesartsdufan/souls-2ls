using System;
using System.Collections.Generic;
using UnityEngine;

namespace ME.SoulsHKX
{
    [CreateAssetMenu(fileName = "HKXAvatar", menuName = "ME Souls HKX/HKX Avatar")]
    public sealed class HKXAvatar : ScriptableObject
    {
        [SerializeField]
        private string source;

        [SerializeField]
        private string reader;

        [SerializeField]
        private string variant;

        [SerializeField]
        private string coordinateSpace;

        [SerializeField]
        private string skeletonName;

        [SerializeField]
        private List<HKXAvatarBone> bones = new List<HKXAvatarBone>();

        [SerializeField]
        private List<float> referenceFloats = new List<float>();

        public string Source => source;

        public string Reader => reader;

        public string Variant => variant;

        public string CoordinateSpace => coordinateSpace;

        public string SkeletonName => skeletonName;

        public IReadOnlyList<HKXAvatarBone> Bones => bones;

        public IReadOnlyList<float> ReferenceFloats => referenceFloats;

        public bool ImportJson(TextAsset sourceData, out string error)
        {
            ClearParsedData();
            error = null;

            if (sourceData == null)
            {
                error = "Skeleton JSON is required.";
                return false;
            }

            try
            {
                SkeletonJsonData data = JsonUtility.FromJson<SkeletonJsonData>(sourceData.text);
                Validate(data);
                source = data.source;
                reader = data.reader;
                variant = data.variant;
                coordinateSpace = data.coordinateSpace;
                skeletonName = data.name;

                foreach (BoneJsonData bone in data.bones)
                {
                    bones.Add(new HKXAvatarBone(
                        bone.index,
                        bone.parentIndex,
                        bone.name,
                        ToVector3(bone.translation),
                        ToQuaternion(bone.rotation),
                        ToVector3(bone.scale)));
                }

                if (data.referenceFloats != null)
                {
                    referenceFloats.AddRange(data.referenceFloats);
                }

                return true;
            }
            catch (Exception exception)
            {
                ClearParsedData();
                error = exception.Message;
                return false;
            }
        }

        private void ClearParsedData()
        {
            source = string.Empty;
            reader = string.Empty;
            variant = string.Empty;
            coordinateSpace = string.Empty;
            skeletonName = string.Empty;
            bones.Clear();
            referenceFloats.Clear();
        }

        private static void Validate(SkeletonJsonData data)
        {
            if (data == null)
            {
                throw new InvalidOperationException("The skeleton JSON is empty or invalid.");
            }

            if (data.bones == null)
            {
                throw new InvalidOperationException("The skeleton JSON does not contain bones.");
            }

            if (data.boneCount != data.bones.Length)
            {
                throw new InvalidOperationException($"Bone count is {data.boneCount}, but {data.bones.Length} bones were found.");
            }

            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < data.bones.Length; index++)
            {
                BoneJsonData bone = data.bones[index];
                if (bone == null)
                {
                    throw new InvalidOperationException($"Bone {index} is null.");
                }

                if (bone.index != index)
                {
                    throw new InvalidOperationException($"Bone position {index} has index {bone.index}.");
                }

                if (bone.parentIndex < -1 || bone.parentIndex >= index)
                {
                    throw new InvalidOperationException($"Bone {index} has invalid parent index {bone.parentIndex}.");
                }

                if (string.IsNullOrWhiteSpace(bone.name))
                {
                    throw new InvalidOperationException($"Bone {index} has no name.");
                }

                if (!names.Add(bone.name))
                {
                    throw new InvalidOperationException($"Duplicate bone name: {bone.name}.");
                }
            }
        }

        private static Vector3 ToVector3(Vector3JsonData value)
        {
            return value == null ? Vector3.zero : new Vector3(value.x, value.y, value.z);
        }

        private static Quaternion ToQuaternion(QuaternionJsonData value)
        {
            return value == null ? Quaternion.identity : new Quaternion(value.x, value.y, value.z, value.w);
        }

        [Serializable]
        private sealed class SkeletonJsonData
        {
            public string source = string.Empty;
            public string reader = string.Empty;
            public string variant = string.Empty;
            public string coordinateSpace = string.Empty;
            public string name = string.Empty;
            public int boneCount = 0;
            public BoneJsonData[] bones = Array.Empty<BoneJsonData>();
            public float[] referenceFloats = Array.Empty<float>();
        }

        [Serializable]
        private sealed class BoneJsonData
        {
            public int index = 0;
            public int parentIndex = -1;
            public string name = string.Empty;
            public Vector3JsonData translation = new Vector3JsonData();
            public QuaternionJsonData rotation = new QuaternionJsonData();
            public Vector3JsonData scale = new Vector3JsonData();
        }

        [Serializable]
        private sealed class Vector3JsonData
        {
            public float x = 0;
            public float y = 0;
            public float z = 0;
        }

        [Serializable]
        private sealed class QuaternionJsonData
        {
            public float x = 0;
            public float y = 0;
            public float z = 0;
            public float w = 1;
        }
    }

    [Serializable]
    public sealed class HKXAvatarBone
    {
        [SerializeField]
        private int index;

        [SerializeField]
        private int parentIndex;

        [SerializeField]
        private string boneName;

        [SerializeField]
        private Vector3 translation;

        [SerializeField]
        private Quaternion rotation;

        [SerializeField]
        private Vector3 scale;

        public HKXAvatarBone(int index, int parentIndex, string boneName, Vector3 translation, Quaternion rotation, Vector3 scale)
        {
            this.index = index;
            this.parentIndex = parentIndex;
            this.boneName = boneName;
            this.translation = translation;
            this.rotation = rotation;
            this.scale = scale;
        }

        public int Index => index;

        public int ParentIndex => parentIndex;

        public string Name => boneName;

        public Vector3 Translation => translation;

        public Quaternion Rotation => rotation;

        public Vector3 Scale => scale;
    }
}
