using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ME.SoulsHKX.Editor
{
    [CustomEditor(typeof(HKXCharAnimationPack))]
    public sealed class HKXCharAnimationPackEditor : UnityEditor.Editor
    {
        private int selectedTab;
        private Vector2 avatarScrollPosition;
        private readonly List<TextAsset> pendingFiles = new List<TextAsset>();

        public override void OnInspectorGUI()
        {
            HKXCharAnimationPack pack = (HKXCharAnimationPack)target;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Import", EditorStyles.boldLabel);
            DrawDropArea(pack);
            DrawImportSettings(pack);
            EditorGUILayout.EndVertical();
            selectedTab = GUILayout.Toolbar(selectedTab, new[] { "Avatar", "Animations" });
            EditorGUILayout.Space();

            if (selectedTab == 0)
            {
                HKXAvatarEditor.DrawDetails(pack.Avatar, ref avatarScrollPosition);
            }
            else
            {
                DrawAnimations(pack);
            }
        }

        private void DrawImportSettings(HKXCharAnimationPack pack)
        {
            serializedObject.Update();
            SerializedProperty frameSkip = serializedObject.FindProperty("frameSkip");
            SerializedProperty animationsAsSubAssets = serializedObject.FindProperty("animationsAsSubAssets");
            frameSkip.intValue = Mathf.Max(0, EditorGUILayout.IntField("Frame Skip", frameSkip.intValue));
            EditorGUILayout.PropertyField(animationsAsSubAssets, new GUIContent("Animations As Sub-Assets"));
            serializedObject.ApplyModifiedProperties();

            string assetPath = AssetDatabase.GetAssetPath(pack);
            long bytes = File.Exists(assetPath) ? new FileInfo(assetPath).Length : 0;
            EditorGUILayout.LabelField("Pack Size", $"{bytes / (1024f * 1024f):F2} MB");
            EditorGUILayout.Space();
        }

        private void DrawDropArea(HKXCharAnimationPack pack)
        {
            Rect area = GUILayoutUtility.GetRect(0, 64, GUILayout.ExpandWidth(true));
            GUI.Box(area, "Drop skeleton or animation JSON files here", EditorStyles.helpBox);
            Event currentEvent = Event.current;
            if (!area.Contains(currentEvent.mousePosition))
            {
                return;
            }

            if (currentEvent.type == EventType.DragUpdated || currentEvent.type == EventType.DragPerform)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                if (currentEvent.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    pendingFiles.Clear();
                    foreach (Object item in DragAndDrop.objectReferences)
                    {
                        if (item is TextAsset textAsset)
                        {
                            pendingFiles.Add(textAsset);
                        }
                    }

                    if (pendingFiles.Count == 0)
                    {
                        Debug.LogError("HKX import requires JSON TextAsset files.", pack);
                    }
                    else
                    {
                        pack.ImportJsonFiles(pendingFiles);
                    }
                }

                currentEvent.Use();
            }
        }

        private void DrawAnimations(HKXCharAnimationPack pack)
        {
            SerializedProperty animations = serializedObject.FindProperty("animations");
            if (animations.arraySize == 0)
            {
                EditorGUILayout.HelpBox("No animations have been imported.", MessageType.Info);
                return;
            }

            serializedObject.Update();
            for (int index = 0; index < animations.arraySize; index++)
            {
                SerializedProperty entry = animations.GetArrayElementAtIndex(index);
                SerializedProperty clip = entry.FindPropertyRelative("clip");
                SerializedProperty speed = entry.FindPropertyRelative("speed");
                SerializedProperty loop = entry.FindPropertyRelative("loop");
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.ObjectField(clip, GUIContent.none);
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(speed);
                EditorGUILayout.PropertyField(loop);
                if (EditorGUI.EndChangeCheck())
                {
                    serializedObject.ApplyModifiedProperties();
                    pack.ApplyAnimationSettings(pack.Animations[index]);
                    serializedObject.Update();
                }

                if (GUILayout.Button("Remove"))
                {
                    pack.RemoveAnimation(pack.Animations[index]);
                    GUIUtility.ExitGUI();
                }

                EditorGUILayout.EndVertical();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
