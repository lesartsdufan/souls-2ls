using UnityEditor;
using UnityEngine;

namespace ME.SoulsHKX.Editor
{
    [CustomEditor(typeof(HKXAvatar))]
    public sealed class HKXAvatarEditor : UnityEditor.Editor
    {
        private Vector2 scrollPosition;

        public override void OnInspectorGUI()
        {
            DrawDetails((HKXAvatar)target, ref scrollPosition);
        }

        public static void DrawDetails(HKXAvatar avatar, ref Vector2 scrollPosition)
        {
            if (avatar == null)
            {
                EditorGUILayout.HelpBox("No HKX avatar has been imported.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Skeleton", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Name", avatar.SkeletonName);
            EditorGUILayout.LabelField("Bones", avatar.Bones.Count.ToString());
            EditorGUILayout.LabelField("Reader", avatar.Reader);
            EditorGUILayout.LabelField("Variant", avatar.Variant);
            EditorGUILayout.LabelField("Coordinate Space", avatar.CoordinateSpace);
            EditorGUILayout.LabelField("Reference Floats", avatar.ReferenceFloats.Count.ToString());
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Bones", EditorStyles.boldLabel);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.MaxHeight(260));
            foreach (HKXAvatarBone bone in avatar.Bones)
            {
                EditorGUILayout.LabelField($"{bone.Index}: {bone.Name}", $"Parent: {bone.ParentIndex}");
            }

            EditorGUILayout.EndScrollView();
        }
    }
}
