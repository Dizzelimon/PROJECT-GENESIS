using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Genesis.Editor
{
    public static class GenesisBuild
    {
        const string Scene = "Assets/Dawn.unity";
        const string Pipeline = "Assets/DawnPipeline.asset";
        const string Renderer = "Assets/DawnRenderer.asset";
        const string BuildInfoAsset = "Assets/Resources/Art03/BuildInfo.txt";
        const string TargetVersion = "0.4.1";
        const string TargetUrp = "17.3.0";

        static string RunGit(string args)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var proc = Process.Start(psi))
                {
                    if (proc == null) return null;
                    string output = proc.StandardOutput.ReadToEnd().Trim();
                    proc.WaitForExit(2000);
                    return proc.ExitCode == 0 && !string.IsNullOrEmpty(output) ? output : null;
                }
            }
            catch { return null; }
        }

        static void StampBuildInfo()
        {
            string existingSha = "unknown";
            string existingBranch = "main";
            if (File.Exists(BuildInfoAsset))
            {
                foreach (var line in File.ReadAllLines(BuildInfoAsset))
                {
                    if (line.StartsWith("sha=", StringComparison.Ordinal)) existingSha = line.Substring(4).Trim();
                    else if (line.StartsWith("branch=", StringComparison.Ordinal)) existingBranch = line.Substring(7).Trim();
                }
            }
            string sha = RunGit("rev-parse --short HEAD") ?? existingSha;
            string branch = RunGit("rev-parse --abbrev-ref HEAD") ?? existingBranch;
            string unityVer = Application.unityVersion;
            string content = $"version={TargetVersion}\nsha={sha}\nbranch={branch}\nunity={unityVer}\nurp={TargetUrp}\n";
            string dir = Path.GetDirectoryName(BuildInfoAsset);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            bool changed = !File.Exists(BuildInfoAsset) || File.ReadAllText(BuildInfoAsset, Encoding.UTF8) != content;
            if (changed)
            {
                File.WriteAllText(BuildInfoAsset, content, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(BuildInfoAsset, ImportAssetOptions.ForceUpdate);
            }
            UnityEngine.Debug.Log($"[GenesisBuild] BuildInfo version={TargetVersion} sha={sha} branch={branch} unity={unityVer} urp={TargetUrp}");
        }
        [InitializeOnLoadMethod]
        static void FirstOpen()
        {
            if (!Application.isBatchMode)
                EditorApplication.delayCall += Prepare;
        }

        [MenuItem("Genesis/Prepare scene and URP")]
        public static void Prepare()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Pipeline);
            if (!pipeline)
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer);
                if (!data)
                {
                    data = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(data, Renderer);
                }
                pipeline = UniversalRenderPipelineAsset.Create(data);
                pipeline.shadowDistance = 115;
                pipeline.shadowCascadeCount = 2;
                var settings = new SerializedObject(pipeline);
                settings.FindProperty("m_SoftShadowsSupported").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(pipeline, Pipeline);
            }
            // Retain the instanced variant even though all people are created at runtime.
            const string clay = "Assets/Resources/InstancedClay.mat";
            if (!AssetDatabase.LoadAssetAtPath<Material>(clay))
            {
                var mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Clay.shader"));
                mat.enableInstancing = true;
                AssetDatabase.CreateAsset(mat, clay);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            PlayerSettings.companyName = "Dizzelimon";
            PlayerSettings.productName = "Project Genesis";
            PlayerSettings.bundleVersion = "0.4.1";
            StampBuildInfo();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);
            if (!File.Exists(Scene))
            {
                var current = EditorSceneManager.GetActiveScene();
                bool untitled = string.IsNullOrEmpty(current.path);
                if (untitled && current.isDirty && !Application.isBatchMode)
                {
                    UnityEngine.Debug.LogWarning("Save the current scene and run Genesis / Prepare scene and URP.");
                    return;
                }
                var mode = untitled ? NewSceneMode.Single : NewSceneMode.Additive;
                var created = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
                if (!EditorSceneManager.SaveScene(created, Scene))
                    throw new BuildFailedException("Could not save " + Scene);
                if (!untitled)
                    EditorSceneManager.CloseScene(created, true);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets();
            if (!Application.isBatchMode && EditorSceneManager.GetActiveScene().path == "" && !EditorSceneManager.GetActiveScene().isDirty)
                EditorSceneManager.OpenScene(Scene);
        }

        [MenuItem("Genesis/Build Windows x64")]
        public static void Windows()
        {
            Prepare();
            var target = BuildTarget.StandaloneWindows64;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new BuildFailedException("Windows x64 Mono player support is missing.");
            Directory.CreateDirectory("Build/Win64");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                target = target,
                locationPathName = "Build/Win64/Genesis.exe",
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(report.summary.result.ToString());
        }
    }
}
