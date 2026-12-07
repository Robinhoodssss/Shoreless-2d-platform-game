// BuildFullscreenExe.cs
//
// One-click Windows standalone build for capturing gameplay footage.
//
// Why this script exists rather than just pressing File > Build Settings:
//   1. GraphicsSettings had no Scriptable Render Pipeline assigned, so a stock
//      build would fall back to the built-in pipeline and every URP 2D shader
//      would render magenta. We assign it here and fail loudly if it is missing.
//   2. Recording needs a deterministic frame: fixed 1920x1080, 16:9, no window
//      border, no resolution dialog, no "press Esc to quit" surprises.
//   3. FullScreenWindow is used instead of ExclusiveFullScreen because capture
//      tools (OBS game capture, Windows Game Bar, capture cards) frequently get
//      a black frame from exclusive fullscreen. Visually it is still fullscreen.
//
// Batch usage:
//   Unity.exe -batchmode -quit -projectPath <proj> \
//     -executeMethod Shoreless.EditorTools.BuildFullscreenExe.BuildFromBatch \
//     -logFile <log>

using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shoreless.EditorTools
{
    public static class BuildFullscreenExe
    {
        const string UrpAssetPath = "Assets/Shoreless/Rendering/SHORELESS_URP_2D.asset";
        const string OutputDir    = "Builds/Shoreless_Windows";
        const string ExeName      = "Shoreless.exe";

        // Footage target. 1920x1080 @ 16:9 keeps the capture pipeline simple and
        // matches what most editors expect for a gameplay reel.
        const int TargetWidth  = 1920;
        const int TargetHeight = 1080;

        [MenuItem("Shoreless/Build Fullscreen EXE")]
        public static void BuildMenu()
        {
            Build();
        }

        // Batch entry point: must be public static void with no arguments.
        public static void BuildFromBatch()
        {
            Build();
        }

        static void Build()
        {
            var log = new StringBuilder();
            void Note(string s)
            {
                log.AppendLine(s);
                Debug.Log("[SHORELESS-BUILD] " + s);
            }

            Note("=== BUILD START ===");
            Note("unity=" + Application.unityVersion);
            Note("pipeline.before=" + DescribePipeline());

            // ---- 1. render pipeline ------------------------------------------
            // A URP project with no assigned pipeline asset builds into a magenta
            // screen. Fix it, and abort rather than ship a broken exe.
            if (GraphicsSettings.currentRenderPipeline == null)
            {
                var urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpAssetPath);
                if (urp == null)
                {
                    Note("FATAL: pipeline is null and " + UrpAssetPath + " is missing.");
                    Finish(log, false);
                    return;
                }

                GraphicsSettings.defaultRenderPipeline = urp;

                // Per-quality-level overrides win over the default. This project has
                // none (every entry is fileID 0), so the default is enough; clearing
                // them defensively via ProjectSettings' serialised singleton rather
                // than guessing at the asset path.
                ClearPerQualityPipelines();

                AssetDatabase.SaveAssets();
                Note("pipeline.assigned=" + UrpAssetPath);
            }

            Note("pipeline.after=" + DescribePipeline());
            if (GraphicsSettings.currentRenderPipeline == null)
            {
                Note("FATAL: pipeline still null after assignment. Aborting.");
                Finish(log, false);
                return;
            }

            // ---- 2. player identity -----------------------------------------
            PlayerSettings.companyName = "Shoreless Team";
            PlayerSettings.productName = "Shoreless";
            PlayerSettings.bundleVersion = "1.0.0";
            // Saves land in %USERPROFILE%\AppData\LocalLow\Shoreless Team\Shoreless

            // ---- 3. footage-friendly window ----------------------------------
#if UNITY_2022_2_OR_NEWER
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
#else
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
#endif
            PlayerSettings.defaultScreenWidth  = TargetWidth;
            PlayerSettings.defaultScreenHeight = TargetHeight;
            PlayerSettings.resizableWindow     = false;
            PlayerSettings.allowFullscreenSwitch = true;  // Alt+Enter still works
            PlayerSettings.runInBackground     = true;    // do not stall when focus moves
            PlayerSettings.visibleInBackground  = true;
            PlayerSettings.usePlayerLog        = true;    // keeps Player.log for triage
            PlayerSettings.SetAspectRatio(AspectRatio.Aspect16by9, true);

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone, ApiCompatibilityLevel.NET_Standard_2_0);

            // Personal licences force the "Made with Unity" splash regardless of this
            // flag; setting it is harmless and matters if the machine is ever upgraded.
            PlayerSettings.SplashScreen.show = false;

            // Highest available quality level: the recording should not look like a
            // preview build. Quality names are ordered low -> high by convention.
            var topQuality = QualitySettings.names.Length - 1;
            QualitySettings.SetQualityLevel(topQuality, true);
            Note("quality=" + QualitySettings.names[topQuality] + " (" + topQuality + ")");

            // ---- 4. scenes ---------------------------------------------------
            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Note("FATAL: no enabled scenes in EditorBuildSettings.");
                Finish(log, false);
                return;
            }
            Note("scenes=" + string.Join(" | ", scenes));

            // ---- 5. build ----------------------------------------------------
            Directory.CreateDirectory(OutputDir);
            var exePath = Path.Combine(OutputDir, ExeName);
            Note("output=" + Path.GetFullPath(exePath));

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            Note("result=" + summary.result);
            Note("errors=" + summary.totalErrors + " warnings=" + summary.totalWarnings);
            Note("size.mb=" + (summary.totalSize / 1024f / 1024f).ToString("F1"));
            Note("time.sec=" + summary.totalTime.TotalSeconds.ToString("F1"));

            var ok = summary.result == BuildResult.Succeeded && File.Exists(exePath);
            Note(ok ? "EXE.OK=" + exePath : "EXE.MISSING");
            Finish(log, ok);
        }

        static void ClearPerQualityPipelines()
        {
            try
            {
                var singleton = Unsupported.GetSerializedAssetInterfaceSingleton("QualitySettings");
                if (singleton == null) return;

                var so = new SerializedObject(singleton);
                var list = so.FindProperty("m_QualitySettings");
                if (list == null) return;

                var changed = false;
                for (var i = 0; i < list.arraySize; i++)
                {
                    var p = list.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline");
                    if (p != null && p.objectReferenceValue != null)
                    {
                        p.objectReferenceValue = null;
                        changed = true;
                    }
                }
                if (changed) so.ApplyModifiedProperties();
            }
            catch (Exception e)
            {
                // Non-fatal: the per-level overrides are already empty in this project.
                Debug.LogWarning("[SHORELESS-BUILD] quality pipeline sweep skipped: " + e.Message);
            }
        }

        static void Finish(StringBuilder log, bool ok)
        {
            Note(log, ok ? "=== BUILD OK ===" : "=== BUILD FAILED ===");

            // Write next to the build so the result survives the batch log being lost.
            try
            {
                var dir = Path.GetFullPath("Builds");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "build-report.txt"), log.ToString(), Encoding.UTF8);
            }
            catch (Exception e)
            {
                Debug.LogError("[SHORELESS-BUILD] cannot write report: " + e.Message);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        static void Note(StringBuilder log, string s)
        {
            log.AppendLine(s);
            Debug.Log("[SHORELESS-BUILD] " + s);
        }

        static string DescribePipeline()
        {
            var p = GraphicsSettings.currentRenderPipeline;
            return p == null ? "NULL (built-in)" : (p.name + " [" + p.GetType().Name + "]");
        }
    }
}
