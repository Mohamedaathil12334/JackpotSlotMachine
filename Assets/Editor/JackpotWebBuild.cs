using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Jackpot.Editor
{
    // This menu never opens, saves or edits scenes. It builds the saved asset on disk.
    public static class JackpotWebBuild
    {
        private const string MainScene = "Assets/Scenes/MainGame.unity";
        private const string Destination = "Build/WebGL";

        [MenuItem("Tools/Jackpot/Build WebGL and Run Locally")]
        public static void BuildAndRun()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            {
                Debug.LogError("Stop Play Mode and wait for other builds to finish.");
                return;
            }
            var active = SceneManager.GetActiveScene();
            if (active.path != MainScene || active.isDirty)
            {
                Debug.LogError("Open MainGame and save your changes first.");
                return;
            }
            var rig = GameObject.Find("Canvas/SlotMachine/ReelRig");
            if (!rig || rig.scene != active || !rig.GetComponent<ReelSpinner>() ||
                !rig.GetComponentInChildren<CoinPanel>() || rig.GetComponentsInChildren<SlotReel>().Length != 3)
            {
                Debug.LogError("Expected the saved ReelRig with three active reels and CoinPanel.");
                return;
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                Debug.LogError("Select Web in File > Build Profiles, switch platform, then rerun this command.");
                return;
            }
            Build(BuildOptions.AutoRunPlayer);
        }

        // A separate batch project can run this with -buildTarget WebGL.
        public static void BuildOnly() => Build(BuildOptions.None);

        private static void Build(BuildOptions options)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL ||
                !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new InvalidOperationException("Activate Web with WebGL Build Support installed.");

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) == null)
                throw new FileNotFoundException("Missing game scene", MainScene);

            JackpotPayoutChecks.Verify();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", Destination));
            if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
                throw new IOException("Build/WebGL already contains files. Move the previous build to a backup folder before rebuilding.");

            // The cabinet was laid out on a 1280 x 720 reference canvas. Keep the same aspect.
            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 540;
            // Plain files work with a simple static server without compression headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                target = BuildTarget.WebGL,
                locationPathName = output,
                options = options | BuildOptions.StrictMode
            });
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Web build did not succeed. Check the first build error in the Console.");
            VerifyFiles(output);
            Debug.Log("WebGL release verified at " + output + ". Test the game in the browser before committing.");
        }

        [MenuItem("Tools/Jackpot/Verify WebGL Files")]
        public static void CheckExistingBuild()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", Destination));
            VerifyFiles(output);
            Debug.Log("WebGL files verified at " + output);
        }

        public static void VerifyFiles(string output)
        {
            string html = File.ReadAllText(Path.Combine(output, "index.html"));
            string folder = Path.Combine(output, "Build");
            foreach (string suffix in new[] { ".loader.js", ".framework.js", ".data", ".wasm" })
            {
                string[] files = Directory.GetFiles(folder, "*" + suffix);
                if (files.Length != 1 || new FileInfo(files[0]).Length == 0)
                    throw new InvalidDataException("Expected one non-empty WebGL file ending in " + suffix);
                string file = files[0];
                if (!html.Contains(Path.GetFileName(file)))
                    throw new InvalidDataException("index.html does not reference " + Path.GetFileName(file));
                if (suffix == ".wasm")
                {
                    using (var input = new BinaryReader(File.OpenRead(file)))
                        if (input.ReadUInt32() != 0x6d736100 || input.ReadUInt32() != 1)
                            throw new InvalidDataException("Invalid WebAssembly header.");
                }
            }
        }
    }
}
