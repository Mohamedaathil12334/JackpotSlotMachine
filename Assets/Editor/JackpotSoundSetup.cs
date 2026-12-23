using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Jackpot.Editor
{
    public static class JackpotSoundSetup
    {
        [MenuItem("Tools/Jackpot/Add Sound Effects")]
        public static void Install()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.name != "MainGame" ||
                PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogWarning("Open MainGame and stop Play Mode first.");
                return;
            }
            var root = GameObject.Find("Canvas/SlotMachine/ReelRig");
            if (root == null || root.scene != scene || !root.TryGetComponent<ReelSpinner>(out var spinner))
            {
                Debug.LogError("Expected the existing ReelRig under Canvas/SlotMachine.");
                return;
            }
            var source = new SerializedObject(spinner);
            var reels = source.FindProperty("reels");
            if (reels.arraySize != 3) { Debug.LogError("Expected three reels."); return; }
            float Duration(int index)
            {
                var reel = new SerializedObject(reels.GetArrayElementAtIndex(index).objectReferenceValue);
                return reel.FindProperty("duration").floatValue;
            }
            float first = Duration(0), second = Duration(1);
            var fx = root.GetComponentInChildren<SlotSoundEffects>(true);
            if (fx == null)
            {
                var child = new GameObject("SoundEffects");
                child.transform.SetParent(root.transform, false);
                var audio = child.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.loop = false;
                audio.spatialBlend = 0f;
                fx = child.AddComponent<SlotSoundEffects>();
                Undo.RegisterCreatedObjectUndo(child, "Add slot sound effects");
            }
            var settings = new SerializedObject(fx);
            settings.FindProperty("firstStop").floatValue = first;
            settings.FindProperty("secondStop").floatValue = second;
            int assigned = 0;
            foreach (var key in new[] { "Spin", "Stop", "Win" })
            {
                var field = settings.FindProperty(key.ToLowerInvariant());
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/" + key + ".wav");
                if (clip != null) field.objectReferenceValue = clip;
                if (field.objectReferenceValue != null) assigned++;
            }
            settings.ApplyModifiedProperties();
            Selection.activeGameObject = fx.gameObject;
            EditorSceneManager.MarkSceneDirty(scene);
            if (assigned == 3) Debug.Log("All three effects assigned. Save MainGame and test a spin.");
            else Debug.LogWarning($"Assigned {assigned}/3 sounds. Drag your AudioClips into Spin, Stop and Win, or add Spin.wav, Stop.wav and Win.wav to Assets/Sounds and run this command again.");
        }
    }
}
