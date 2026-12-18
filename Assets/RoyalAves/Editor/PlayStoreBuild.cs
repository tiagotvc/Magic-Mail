using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RoyalAves.EditorTools
{
    // Gera o .aab assinado para a Play Store.
    // A chave de upload e as senhas ficam FORA do repositório (ele é público), em
    // Documentos/RoyalMagic-PlayStore/keystore.properties (keystore=, alias=, storepass=, keypass=).
    // O caminho da chave só é posto no PlayerSettings durante o build e depois volta ao que era,
    // para não ir parar no ProjectSettings.asset versionado.
    public static class PlayStoreBuild
    {
        const int TargetSdk = 36;
        public static string LastLogPath => Path.Combine(ProjectRoot, "Builds", "last-build.txt");
        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        static string PropsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "RoyalMagic-PlayStore", "keystore.properties");

        [MenuItem("Royal Magic/Build/Gerar AAB para a Play Store")]
        public static void BuildFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Build", "Saia do Play antes de gerar o build.", "Ok");
                return;
            }
            Build();
        }

        [MenuItem("Royal Magic/Build/Próxima versão (+1 no código da versão)")]
        public static void BumpVersionCode()
        {
            PlayerSettings.Android.bundleVersionCode++;
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlayStoreBuild] versão {PlayerSettings.bundleVersion}, código {PlayerSettings.Android.bundleVersionCode}");
        }

        // Compressão só para Android, nas texturas que entram no build (cenas do build + tudo em Resources).
        // ASTC 6x6 no geral; ASTC 4x4 nas que estavam "Sem compressão" (mais qualidade);
        // imagens quase quadradas (ícones, botões, selos) limitadas a 1024 px, fundos/painéis alongados e folhas de sprite até 2048.
        // Não mexe no PC/editor (é override da plataforma Android).
        [MenuItem("Royal Magic/Build/Otimizar texturas para Android")]
        public static void OptimizeAndroidTextures()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path);
            var res = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.Contains("/Resources/")
                && !p.Contains("/Editor/") && !AssetDatabase.IsValidFolder(p));
            var deps = AssetDatabase.GetDependencies(scenes.Concat(res).ToArray(), true);
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var p in deps)
                {
                    if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                    // a UI RoyalPostman tem regra própria de importação (ASTC 6x6, mesmas dimensões)
                    if (RoyalPostmanTextureImportPolicy.Owns(p) || RoyalPostmanUserSpriteImportPolicy.Owns(p)) continue;
                    // botões, modais e containers ficam sem compressão
                    if (UiTexturePolicy.Owns(p)) continue;
                    // personagens (folhas de animação do gerente etc.): o limite de 1024 deixava o velho borrado no HUD
                    if (p.Contains("/Characters/")) continue;
                    // folhas de quadros cortadas por código (orbe, line cleaner, seeker, frascos): reduzidas, os quadros
                    // não batiam e a light ball girava o sprite no plano
                    if (p.Contains("/Boosters/") || p.Contains("/RouteCentral/") || p.Contains("/Particles/")) continue;
                    ti.GetSourceTextureWidthAndHeight(out var sw, out var sh);
                    var aspect = Mathf.Max(sw, sh) / (float)Mathf.Max(1, Mathf.Min(sw, sh));
                    var sheet = ti.spriteImportMode == SpriteImportMode.Multiple;
                    var cap = !sheet && aspect < 1.4f ? 1024 : 2048;
                    var ps = ti.GetPlatformTextureSettings("Android");
                    var keepFormat = ps.overridden && ps.format.ToString().StartsWith("ASTC");
                    var format = keepFormat ? ps.format
                        : ti.textureCompression == TextureImporterCompression.Uncompressed ? TextureImporterFormat.ASTC_4x4
                        : TextureImporterFormat.ASTC_6x6;
                    var max = Mathf.Min(ps.overridden ? ps.maxTextureSize : ti.maxTextureSize, cap);
                    if (ps.overridden && ps.format == format && ps.maxTextureSize == max) continue;
                    ps.overridden = true;
                    ps.format = format;
                    ps.maxTextureSize = max;
                    ti.SetPlatformTextureSettings(ps);
                    ti.SaveAndReimport();
                    changed++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[PlayStoreBuild] texturas otimizadas para Android: {changed}");
            Directory.CreateDirectory(Path.Combine(ProjectRoot, "Builds"));
            File.WriteAllText(Path.Combine(ProjectRoot, "Builds", "last-optimize.txt"), "OK " + changed);
        }

        public static string Build()
        {
            var log = new List<string> { DateTime.Now.ToString("s") };
            var props = ReadProps(PropsPath);
            if (props == null)
            {
                var msg = "Não achei " + PropsPath + " (keystore, alias, storepass, keypass).";
                Finish(log, "FALHOU: " + msg);
                EditorUtility.DisplayDialog("Build", msg, "Ok");
                return msg;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            UiTexturePolicy.Apply();

            // configuração exigida pela Play: AAB, IL2CPP, 64 bits, API alvo atual
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            // dados do jogo num asset pack de instalação (Play Asset Delivery): o módulo base fica abaixo de 200 MB
            PlayerSettings.Android.splitApplicationBinary = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetSdk;

            // assinatura só durante o build
            var oldUseCustom = PlayerSettings.Android.useCustomKeystore;
            var oldKeystore = PlayerSettings.Android.keystoreName;
            var oldAlias = PlayerSettings.Android.keyaliasName;
            string result;
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = props["keystore"];
                PlayerSettings.Android.keystorePass = props["storepass"];
                PlayerSettings.Android.keyaliasName = props["alias"];
                PlayerSettings.Android.keyaliasPass = props["keypass"];

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var dir = Path.Combine(ProjectRoot, "Builds");
                Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, $"RoyalMagic-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.aab");
                log.Add("cenas: " + string.Join(", ", scenes));
                log.Add("saída: " + file);

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = file,
                    target = BuildTarget.Android,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                result = s.result == BuildResult.Succeeded
                    ? $"OK {file} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime.TotalMinutes:0.0} min)"
                    : $"FALHOU: {s.result}, {s.totalErrors} erro(s)";
                if (s.result != BuildResult.Succeeded)
                    foreach (var step in report.steps)
                        foreach (var m in step.messages)
                            if (m.type == LogType.Error || m.type == LogType.Exception) log.Add(m.content);
            }
            catch (Exception e)
            {
                result = "FALHOU: " + e.Message;
            }
            finally
            {
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.keystoreName = oldKeystore;
                PlayerSettings.Android.keyaliasName = oldAlias;
                PlayerSettings.Android.useCustomKeystore = oldUseCustom;
            }
            Finish(log, result);
            Debug.Log("[PlayStoreBuild] " + result);
            if (result.StartsWith("OK")) EditorUtility.RevealInFinder(Path.Combine(ProjectRoot, "Builds"));
            return result;
        }

        static void Finish(List<string> log, string result)
        {
            log.Add(result);
            Directory.CreateDirectory(Path.GetDirectoryName(LastLogPath));
            File.WriteAllLines(LastLogPath, log);
        }

        static Dictionary<string, string> ReadProps(string path)
        {
            if (!File.Exists(path)) return null;
            var d = new Dictionary<string, string>();
            foreach (var line in File.ReadAllLines(path))
            {
                var i = line.IndexOf('=');
                if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
            }
            foreach (var k in new[] { "keystore", "alias", "storepass", "keypass" })
                if (!d.ContainsKey(k) || d[k].Length == 0) return null;
            return d;
        }
    }
}
