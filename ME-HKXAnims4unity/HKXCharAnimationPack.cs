using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ME.SoulsHKX
{
    [CreateAssetMenu(fileName = "HKXCharAnimationPack", menuName = "ME Souls HKX/Character Animation Pack")]
    public sealed class HKXCharAnimationPack : ScriptableObject
    {
        [SerializeField]
        private HKXAvatar avatar;

        [SerializeField]
        private List<HKXCharAnimationEntry> animations = new List<HKXCharAnimationEntry>();

        [SerializeField]
        private int frameSkip = 2;

        [SerializeField]
        private bool animationsAsSubAssets = true;

        private int importIndex;
        private int importCount;

        public HKXAvatar Avatar => avatar;

        public IReadOnlyList<HKXCharAnimationEntry> Animations => animations;

        public int FrameSkip => frameSkip;

        public bool AnimationsAsSubAssets => animationsAsSubAssets;

#if UNITY_EDITOR
        public void ImportJsonFiles(IReadOnlyList<TextAsset> files)
        {
            List<TextAsset> skeletonFiles = new List<TextAsset>();
            List<TextAsset> animationFiles = new List<TextAsset>();
            foreach (TextAsset file in files)
            {
                if (file == null)
                {
                    continue;
                }

                try
                {
                    JsonKind kind = GetJsonKind(file);
                    if (kind == JsonKind.Skeleton)
                    {
                        skeletonFiles.Add(file);
                    }
                    else
                    {
                        animationFiles.Add(file);
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogError($"HKX import failed for '{file.name}': {exception.Message}", this);
                }
            }

            importIndex = 0;
            importCount = skeletonFiles.Count + animationFiles.Count;
            try
            {
                foreach (TextAsset file in skeletonFiles)
                {
                    TryImport(file, ImportSkeleton);
                }

                foreach (TextAsset file in animationFiles)
                {
                    TryImport(file, ImportAnimation);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        private void TryImport(TextAsset file, Action<TextAsset> import)
        {
            try
            {
                ShowProgress(file.name, 0f);
                import(file);
                ShowProgress(file.name, 1f);
            }
            catch (Exception exception)
            {
                Debug.LogError($"HKX import failed for '{file.name}': {exception.Message}", this);
            }
            finally
            {
                importIndex++;
            }
        }

        public void ApplyAnimationSettings(HKXCharAnimationEntry entry)
        {
            if (entry == null || entry.Clip == null)
            {
                return;
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(entry.Clip);
            settings.loopTime = entry.Loop;
            AnimationUtility.SetAnimationClipSettings(entry.Clip, settings);
            EditorUtility.SetDirty(entry.Clip);
            EditorUtility.SetDirty(this);
        }

        public void RemoveAnimation(HKXCharAnimationEntry entry)
        {
            if (entry == null || entry.Clip == null)
            {
                return;
            }

            animations.Remove(entry);
            string clipPath = AssetDatabase.GetAssetPath(entry.Clip);
            if (clipPath == AssetDatabase.GetAssetPath(this))
            {
                DestroyImmediate(entry.Clip, true);
            }
            else
            {
                AssetDatabase.DeleteAsset(clipPath);
            }
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        private JsonKind GetJsonKind(TextAsset file)
        {
            JsonProbeData probe = JsonUtility.FromJson<JsonProbeData>(file.text);
            if (probe == null)
            {
                throw new InvalidOperationException("JSON is invalid.");
            }

            if (probe.boneCount > 0 && probe.bones != null)
            {
                return JsonKind.Skeleton;
            }

            if (probe.transformTrackCount >= 0 && probe.tracks != null)
            {
                return JsonKind.Animation;
            }

            throw new InvalidOperationException("JSON is not a supported skeleton or animation export.");
        }

        private void ImportSkeleton(TextAsset file)
        {
            if (avatar == null)
            {
                avatar = CreateInstance<HKXAvatar>();
                avatar.name = "HKXAvatar";
                AssetDatabase.AddObjectToAsset(avatar, this);
            }

            if (!avatar.ImportJson(file, out string error))
            {
                throw new InvalidOperationException(error);
            }

            EditorUtility.SetDirty(avatar);
            Debug.Log($"HKX skeleton imported: {avatar.Bones.Count} bones.", this);
        }

        private void ImportAnimation(TextAsset file)
        {
            if (avatar == null || avatar.Bones.Count == 0)
            {
                throw new InvalidOperationException("Import a skeleton JSON before animation JSON files.");
            }

            AnimationJsonData data = JsonUtility.FromJson<AnimationJsonData>(file.text);
            ValidateAnimation(data);
            string clipName = Path.GetFileNameWithoutExtension(data.source);
            HKXCharAnimationEntry entry = animations.Find(item => item.Clip != null && item.Clip.name == clipName);
            AnimationClip clip;

            bool requiresSubAsset = animationsAsSubAssets;
            if (entry == null)
            {
                clip = CreateClip(clipName, requiresSubAsset);
                entry = new HKXCharAnimationEntry(clip);
                animations.Add(entry);
            }
            else
            {
                clip = entry.Clip;
                bool isSubAsset = AssetDatabase.GetAssetPath(clip) == AssetDatabase.GetAssetPath(this);
                if (isSubAsset != requiresSubAsset)
                {
                    RemoveClipAsset(clip, isSubAsset);
                    clip = CreateClip(clipName, requiresSubAsset);
                    entry.SetClip(clip);
                }

                clip.ClearCurves();
            }

            clip.frameRate = data.frameDuration > 0 ? 1f / data.frameDuration : 0;
            Dictionary<int, string> paths = BuildPaths();
            for (int index = 0; index < data.tracks.Length; index++)
            {
                TrackJsonData track = data.tracks[index];
                ShowProgress(file.name, (index + 1f) / data.tracks.Length);
                if (!paths.TryGetValue(track.boneIndex, out string path))
                {
                    throw new InvalidOperationException($"Track {track.index} references missing bone {track.boneIndex}.");
                }

                SetTrackCurves(clip, path, track.keyframes, avatar.Bones[track.boneIndex], frameSkip);
            }

            ApplyAnimationSettings(entry);
            EditorUtility.SetDirty(clip);
            Debug.Log($"HKX animation imported: {clip.name}.", this);
        }

        private AnimationClip CreateClip(string clipName, bool asSubAsset)
        {
            if (asSubAsset)
            {
                AnimationClip subAssetClip = new AnimationClip { name = clipName };
                AssetDatabase.AddObjectToAsset(subAssetClip, this);
                return subAssetClip;
            }

            string packDirectory = Path.GetDirectoryName(AssetDatabase.GetAssetPath(this));
            string clipPath = Path.Combine(packDirectory, clipName + ".anim").Replace("\\", "/");
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (existing != null)
            {
                return existing;
            }

            AnimationClip externalClip = new AnimationClip { name = clipName };
            AssetDatabase.CreateAsset(externalClip, clipPath);
            return externalClip;
        }

        private static void RemoveClipAsset(AnimationClip clip, bool isSubAsset)
        {
            if (isSubAsset)
            {
                DestroyImmediate(clip, true);
            }
            else
            {
                AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(clip));
            }
        }

        private void ShowProgress(string fileName, float fileProgress)
        {
            if (importCount == 0)
            {
                return;
            }

            float progress = (importIndex + Mathf.Clamp01(fileProgress)) / importCount;
            EditorUtility.DisplayProgressBar("HKX Import", $"{importIndex + 1}/{importCount}: {fileName}", progress);
        }

        private Dictionary<int, string> BuildPaths()
        {
            Dictionary<int, string> paths = new Dictionary<int, string>();
            foreach (HKXAvatarBone bone in avatar.Bones)
            {
                paths.Add(bone.Index, bone.ParentIndex < 0 ? bone.Name : $"{paths[bone.ParentIndex]}/{bone.Name}");
            }

            return paths;
        }

        private static void SetTrackCurves(AnimationClip clip, string path, KeyframeJsonData[] keyframes, HKXAvatarBone bone, int skip)
        {
            keyframes = SelectKeyframes(keyframes, skip);
            List<Vector3> positions = new List<Vector3>();
            List<Quaternion> rotations = new List<Quaternion>();
            List<Vector3> scales = new List<Vector3>();
            Quaternion? previousRotation = null;

            foreach (KeyframeJsonData keyframe in keyframes)
            {
                positions.Add(new Vector3(-keyframe.translation.x, keyframe.translation.y, -keyframe.translation.z));
                Quaternion rotation = new Quaternion(-keyframe.rotation.x, keyframe.rotation.y, -keyframe.rotation.z, keyframe.rotation.w);
                if (previousRotation.HasValue && Quaternion.Dot(previousRotation.Value, rotation) < 0)
                {
                    rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
                }

                previousRotation = rotation;
                rotations.Add(rotation);
                scales.Add(new Vector3(keyframe.scale.x, keyframe.scale.y, keyframe.scale.z));
            }

            Vector3 bindPosition = new Vector3(-bone.Translation.x, bone.Translation.y, -bone.Translation.z);
            Quaternion bindRotation = new Quaternion(-bone.Rotation.x, bone.Rotation.y, -bone.Rotation.z, bone.Rotation.w);
            if (!IsConstant(positions) || positions[0] != bindPosition)
            {
                SetVector3Curves(clip, path, "m_LocalPosition", keyframes, positions);
            }

            if (!IsConstant(rotations) || Quaternion.Dot(rotations[0], bindRotation) < 0.9999999f)
            {
                SetQuaternionCurves(clip, path, keyframes, rotations);
            }

            if (!IsConstant(scales) || scales[0] != bone.Scale)
            {
                SetVector3Curves(clip, path, "m_LocalScale", keyframes, scales);
            }
        }

        private static KeyframeJsonData[] SelectKeyframes(KeyframeJsonData[] keyframes, int skip)
        {
            int step = Mathf.Max(0, skip) + 1;
            List<KeyframeJsonData> result = new List<KeyframeJsonData>();
            for (int index = 0; index < keyframes.Length; index += step)
            {
                result.Add(keyframes[index]);
            }

            if (result.Count > 0 && result[result.Count - 1] != keyframes[keyframes.Length - 1])
            {
                result.Add(keyframes[keyframes.Length - 1]);
            }

            return result.ToArray();
        }

        private static bool IsConstant(List<Vector3> values)
        {
            for (int index = 1; index < values.Count; index++)
            {
                if (values[index] != values[0])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsConstant(List<Quaternion> values)
        {
            for (int index = 1; index < values.Count; index++)
            {
                if (Quaternion.Dot(values[index], values[0]) < 0.9999999f)
                {
                    return false;
                }
            }

            return true;
        }

        private static void SetVector3Curves(AnimationClip clip, string path, string property, KeyframeJsonData[] times, List<Vector3> values)
        {
            SetCurve(clip, path, property + ".x", times, values.Select(value => value.x).ToArray());
            SetCurve(clip, path, property + ".y", times, values.Select(value => value.y).ToArray());
            SetCurve(clip, path, property + ".z", times, values.Select(value => value.z).ToArray());
        }

        private static void SetQuaternionCurves(AnimationClip clip, string path, KeyframeJsonData[] times, List<Quaternion> values)
        {
            SetCurve(clip, path, "m_LocalRotation.x", times, values.Select(value => value.x).ToArray());
            SetCurve(clip, path, "m_LocalRotation.y", times, values.Select(value => value.y).ToArray());
            SetCurve(clip, path, "m_LocalRotation.z", times, values.Select(value => value.z).ToArray());
            SetCurve(clip, path, "m_LocalRotation.w", times, values.Select(value => value.w).ToArray());
        }

        private static void SetCurve(AnimationClip clip, string path, string property, KeyframeJsonData[] sourceKeys, float[] values)
        {
            Keyframe[] keys = new Keyframe[sourceKeys.Length];
            for (int index = 0; index < sourceKeys.Length; index++)
            {
                float inTangent = GetTangent(sourceKeys, values, index, false);
                float outTangent = GetTangent(sourceKeys, values, index, true);
                keys[index] = new Keyframe(sourceKeys[index].time, values[index], inTangent, outTangent);
            }

            EditorCurveBinding binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), property);
            AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(keys));
        }

        private static float GetTangent(KeyframeJsonData[] keys, float[] values, int index, bool outgoing)
        {
            if (keys.Length < 2)
            {
                return 0;
            }

            int firstIndex = outgoing ? index : index - 1;
            int secondIndex = outgoing ? index + 1 : index;
            if (firstIndex < 0)
            {
                firstIndex = 0;
                secondIndex = 1;
            }

            if (secondIndex >= keys.Length)
            {
                firstIndex = keys.Length - 2;
                secondIndex = keys.Length - 1;
            }

            float duration = keys[secondIndex].time - keys[firstIndex].time;
            return duration == 0 ? 0 : (values[secondIndex] - values[firstIndex]) / duration;
        }

        private static void ValidateAnimation(AnimationJsonData data)
        {
            if (data == null || data.tracks == null || string.IsNullOrWhiteSpace(data.source))
            {
                throw new InvalidOperationException("Animation JSON is invalid.");
            }

            foreach (TrackJsonData track in data.tracks)
            {
                if (track == null || track.keyframes == null || track.keyframeCount != track.keyframes.Length)
                {
                    throw new InvalidOperationException("Animation JSON contains an invalid track.");
                }
            }
        }

        private enum JsonKind
        {
            Skeleton,
            Animation
        }

        [Serializable]
        private sealed class JsonProbeData
        {
            public int boneCount;
            public BoneProbeData[] bones;
            public int transformTrackCount = -1;
            public TrackJsonData[] tracks;
        }

        [Serializable]
        private sealed class BoneProbeData
        {
            public int index;
        }

        [Serializable]
        private sealed class AnimationJsonData
        {
            public string source;
            public float frameDuration;
            public TrackJsonData[] tracks;
        }

        [Serializable]
        private sealed class TrackJsonData
        {
            public int index;
            public int boneIndex;
            public int keyframeCount;
            public KeyframeJsonData[] keyframes;
        }

        [Serializable]
        private sealed class KeyframeJsonData
        {
            public float time;
            public Vector3JsonData translation;
            public QuaternionJsonData rotation;
            public Vector3JsonData scale;
        }

        [Serializable]
        private sealed class Vector3JsonData
        {
            public float x;
            public float y;
            public float z;
        }

        [Serializable]
        private sealed class QuaternionJsonData
        {
            public float x;
            public float y;
            public float z;
            public float w;
        }
#endif
    }

    [Serializable]
    public sealed class HKXCharAnimationEntry
    {
        [SerializeField]
        private AnimationClip clip;

        [SerializeField]
        private float speed = 1f;

        [SerializeField]
        private bool loop;

        public HKXCharAnimationEntry(AnimationClip clip)
        {
            this.clip = clip;
        }

        public AnimationClip Clip => clip;

        public void SetClip(AnimationClip value)
        {
            clip = value;
        }

        public float Speed => speed;

        public bool Loop => loop;
    }
}
