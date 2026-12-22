using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NeonRush3D.Editor
{
    public static class BuildProject
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        public static void SetupSceneAndShaders()
        {
            // Ensure Assets/Scenes/Main.unity exists with Main Camera, EventSystem, and GameManager3D
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.03f, 0.14f, 1f);
            camGo.AddComponent<AudioListener>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            var gmGo = new GameObject("GameManager3D");
            gmGo.AddComponent<NeonRush3D.GameManager3D>();

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            // Register all custom shaders in AlwaysIncludedShaders so WebGL never strips them
            EnsureAlwaysIncludedShaders(new[]
            {
                "NeonRush3D/SynthWetRoad",
                "NeonRush3D/SynthWireframe",
                "NeonRush3D/SynthSun",
                "NeonRush3D/SynthSky",
                "NeonRush3D/SynthCarBody",
                "NeonRush3D/SynthGlow",
                "Unlit/Color",
                "UI/Default"
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BuildProject] Scene and shaders configured.");
        }

        private static void EnsureAlwaysIncludedShaders(string[] shaderNames)
        {
            var graphicsSettings = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettings == null) return;

            var so = new SerializedObject(graphicsSettings);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null) return;

            var existing = new HashSet<string>();
            for (int i = 0; i < prop.arraySize; i++)
            {
                var sh = prop.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (sh != null) existing.Add(sh.name);
            }

            foreach (var name in shaderNames)
            {
                if (existing.Contains(name)) continue;
                var sh = Shader.Find(name);
                if (sh != null)
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                }
                else
                {
                    Debug.LogWarning("[BuildProject] Shader not found: " + name);
                }
            }
            so.ApplyModifiedProperties();
        }

        public static void BuildWebGL()
        {
            try
            {
                Debug.Log("=== Neon Rush 3D WebGL Build ===");
                SetupSceneAndShaders();

                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

                PlayerSettings.companyName = "Atallah Games";
                PlayerSettings.productName = "Neon Rush 3D";
                PlayerSettings.bundleVersion = "1.0.0";
                PlayerSettings.colorSpace = ColorSpace.Gamma;
                PlayerSettings.runInBackground = true;
                PlayerSettings.defaultWebScreenWidth = 1280;
                PlayerSettings.defaultWebScreenHeight = 720;

                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.dataCaching = true;
                PlayerSettings.WebGL.memorySize = 256;
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
                PlayerSettings.WebGL.template = "PROJECT:Neon3D";
                PlayerSettings.stripEngineCode = true;
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.Low);

                string outputPath = "Build/WebGL";
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = outputPath,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                });

                if (report.summary.result != BuildResult.Succeeded)
                    throw new Exception("WebGL build failed: " + report.summary.result);

                Debug.Log($"[BuildProject] Build succeeded! Size: {report.summary.totalSize / (1024f * 1024f):F2} MB, Time: {report.summary.totalTime.TotalSeconds:F1}s");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("[BuildProject] Build failed: " + ex);
                EditorApplication.Exit(1);
            }
        }
    }
}
