using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Genesis.Editor
{
    public static class Art03EditorTools
    {
        static readonly string[] RequiredShaders = { "Genesis/Clay", "Genesis/Water", "Genesis/Inscription" };

        [MenuItem("Genesis/Art03/Verify Shaders And Assets")]
        public static void VerifyShadersAndAssets()
        {
            var sb = new StringBuilder();
            int errors = 0;
            sb.AppendLine("=== Genesis Art 0.3 Editor Audit ===");
            sb.AppendLine($"Unity: {Application.unityVersion}  GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            sb.AppendLine($"ColorSpace: {QualitySettings.activeColorSpace}  Pipeline: {(QualitySettings.renderPipeline ? QualitySettings.renderPipeline.name : "null")}");

            foreach (var name in RequiredShaders)
            {
                var shader = Shader.Find(name);
                if (!shader)
                {
                    sb.AppendLine($"ERROR: Shader.Find(\"{name}\") returned null");
                    errors++;
                    continue;
                }
                bool supported = shader.isSupported;
                bool hasErr = ShaderUtil.ShaderHasError(shader);
                int msgCount = ShaderUtil.GetShaderMessageCount(shader);
                sb.AppendLine($"Shader \"{name}\": supported={supported}, hasError={hasErr}, messages={msgCount}");
                if (!supported || hasErr)
                {
                    errors++;
                    var msgs = ShaderUtil.GetShaderMessages(shader);
                    foreach (var m in msgs)
                        sb.AppendLine($"  [{m.severity}] line {m.line}: {m.message} ({m.messageDetails})");
                }
            }

            var clayMat = Resources.Load<Material>("InstancedClay");
            sb.AppendLine($"InstancedClay.mat: {(clayMat ? $"loaded, instancing={clayMat.enableInstancing}, shader={clayMat.shader?.name}" : "not yet generated (Prepare will create it)")}");

            var observer = Resources.Load<TextAsset>("Presentation/Observer");
            if (!observer) { sb.AppendLine("ERROR: Missing Resources/Presentation/Observer.txt"); errors++; }
            else sb.AppendLine($"Observer.txt: {observer.text.Length} chars");

            var russian = Resources.Load<TextAsset>("Russian");
            if (!russian) { sb.AppendLine("ERROR: Missing Resources/Russian.txt"); errors++; }

            var brandingDir = Path.Combine(Application.dataPath, "Resources", "Art03", "Branding");
            if (Directory.Exists(brandingDir))
            {
                var files = Directory.GetFiles(brandingDir).Where(f => !f.EndsWith(".meta")).Select(Path.GetFileName).OrderBy(x => x).ToArray();
                sb.AppendLine($"Branding resources ({files.Length}): {string.Join(", ", files)}");
            }
            else
            {
                sb.AppendLine("NOTE: Assets/Resources/Art03/Branding directory not present");
            }

            // Quick pure-Core sanity check inside Editor
            var w = Village.Found(7841);
            int houseVerts = 0;
            foreach (var h in w.houses)
            {
                var v = new Voxels();
                Models.Building(v, h, 0, 0, 0, 7841);
                houseVerts += v.points.Count;
                if (v.points.Count == 0 || v.points.Count % 4 != 0)
                {
                    sb.AppendLine($"ERROR: House #{h.id} ({h.kind}) invalid vertex count {v.points.Count}");
                    errors++;
                }
            }
            sb.AppendLine($"Core seed 7841: houses={w.houses.Count}, totalBuildingVerts={houseVerts}");
            sb.AppendLine(errors == 0 ? "RESULT: PASS" : $"RESULT: FAIL ({errors} errors)");

            string report = sb.ToString();
            Debug.Log(report);

            string outPath = GetArg("-art03AuditOut");
            if (string.IsNullOrEmpty(outPath))
                outPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Build", "Art03EditorAudit.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, report, Encoding.UTF8);

            if (Application.isBatchMode && errors > 0)
                throw new Exception($"Art03EditorTools audit failed with {errors} errors. See {outPath}");
        }

        public static void PrepareAndAudit()
        {
            GenesisBuild.Prepare();
            VerifyShadersAndAssets();
        }

        [MenuItem("Genesis/Art03/Build Windows Player (Art03 Verify)")]
        public static void BuildWindowsVerify()
        {
            GenesisBuild.Prepare();
            VerifyShadersAndAssets();
            GenesisBuild.Windows();
        }

        static string GetArg(string flag)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == flag) return args[i + 1];
            return null;
        }
    }
}
