using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Jackpot.Editor
{
    // Run once from the menu. This file stays out of the WebGL player.
    public static class JackpotReelSetup
    {
        private const string PrefabPath = "Assets/Prefabs/ReelRig.prefab";
        private static readonly Color32 Gold = new Color32(255, 193, 62, 255);

        [MenuItem("Tools/Jackpot/Add Reels and Spin")]
        public static void AddReels()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Stop Play Mode before adding reels.");
                return;
            }

            var machine = GameObject.Find("Canvas/SlotMachine")?.GetComponent<RectTransform>();
            if (machine == null || machine.GetComponentInParent<Canvas>() == null)
            {
                Debug.LogError("Open MainGame and check the hierarchy for Canvas > SlotMachine.");
                return;
            }
            if (machine.GetComponentInChildren<ReelSpinner>(true) != null)
            {
                Debug.Log("This machine already has reels.");
                return;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                if (File.Exists(PrefabPath)) { Debug.LogError("Check the existing " + PrefabPath); return; }
                prefab = BuildPrefab();
                if (prefab == null) return;
            }
            if (!prefab.TryGetComponent<ReelSpinner>(out _))
            {
                Debug.LogError("An unrelated prefab already exists at " + PrefabPath);
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, machine);
            var rect = (RectTransform)instance.transform;
            rect.localScale = Vector3.one;
            rect.anchoredPosition3D = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(instance, "Add Jackpot reels");
            EditorSceneManager.MarkSceneDirty(machine.gameObject.scene);
            Selection.activeGameObject = instance;
            Debug.Log("Reels ready. Save MainGame and press Play to try SPIN.");
        }

        private static GameObject BuildPrefab()
        {
            var symbols = new Sprite[4];
            for (int i = 0; i < symbols.Length; i++)
            {
                string path = $"Assets/Art/slot-symbol{i + 1}.png";
                symbols[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (symbols[i] != null) continue;
                Debug.LogError("Check that this image is a Single sprite: " + path);
                return null;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            RectTransform root = Node(null, "ReelRig", 0, 0, 816, 624);
            try
            {
                Sprite seven = symbols[0], cherry = symbols[1], bell = symbols[2], bar = symbols[3];
                var reels = new[]
                {
                    Reel(root, "LeftReel",   -125, 3, 1.40f, cherry, bell, bar, seven),
                    Reel(root, "MiddleReel",    5, 4, 1.80f, bell, bar, cherry, seven),
                    Reel(root, "RightReel",   135, 5, 2.20f, cherry, bar, seven, bell)
                };
                foreach (int x in new[] { -198, 208 })
                {
                    var mark = Node(root, "CenterMarker", x, -39, 13, 13);
                    mark.localRotation = Quaternion.Euler(0, 0, 45);
                    Paint(mark, Gold);
                }

                Button button = SpinButton(root, out Text label);
                var settings = new SerializedObject(root.gameObject.AddComponent<ReelSpinner>());
                SetArray(settings, "reels", reels);
                settings.FindProperty("spinButton").objectReferenceValue = button;
                settings.FindProperty("spinLabel").objectReferenceValue = label;
                settings.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
            }
        }

        private static SlotReel Reel(RectTransform parent, string name, int x,
            int turns, float duration, params Sprite[] strip)
        {
            var window = Node(parent, name, x, -39, 108, 210);
            window.gameObject.AddComponent<RectMask2D>();
            var cells = new Image[4];
            for (int i = 0; i < cells.Length; i++)
            {
                int row = i - 1;
                var cell = Node(window, "Cell" + i, 0, row * ReelMotion.CellHeight, 96, 96);
                cells[i] = Paint(cell, Color.white);
                cells[i].sprite = strip[ReelMotion.SymbolAt(0, 0, row, strip.Length)];
            }

            var reel = window.gameObject.AddComponent<SlotReel>();
            var settings = new SerializedObject(reel);
            SetArray(settings, "strip", strip);
            SetArray(settings, "cells", cells);
            settings.FindProperty("turns").intValue = turns;
            settings.FindProperty("duration").floatValue = duration;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return reel;
        }

        private static Button SpinButton(RectTransform root, out Text label)
        {
            var frame = Node(root, "SpinControl", 480, -39, 190, 78);
            Paint(frame, new Color32(117, 53, 31, 255));
            Paint(Node(frame, "Rim", 0, 5, 190, 74), new Color32(255, 238, 160, 255));
            var face = Node(frame, "SpinButton", 0, 5, 184, 68);
            var fill = Paint(face, Gold);
            fill.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            var colors = button.colors;
            colors.pressedColor = new Color(0.86f, 0.66f, 0.4f);
            colors.disabledColor = new Color(0.72f, 0.74f, 0.9f);
            button.colors = colors;

            label = Node(face, "Label", 0, 0, 180, 60).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontStyle = FontStyle.Bold;
            label.fontSize = 28;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color32(34, 19, 77, 255);
            label.raycastTarget = false;
            label.text = "SPIN";
            return button;
        }

        private static RectTransform Node(RectTransform parent, string name, int x, int y, int w, int h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private static Image Paint(RectTransform node, Color color)
        {
            var image = node.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void SetArray(SerializedObject target, string field, Object[] values)
        {
            var property = target.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
