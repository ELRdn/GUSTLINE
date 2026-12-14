using System;
using System.IO;
using System.Linq;
using Gust;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GustBuild
{
    const string ScenePath = "Assets/Port07.unity";

    [MenuItem("Gustline/Prepare arena")]
    public static void Prepare()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var game = new GameObject("Gustline").AddComponent<Arena>();
        game.paint = Shader.Find("Universal Render Pipeline/Lit");
        game.flat = Shader.Find("Universal Render Pipeline/Unlit");
        game.caldera = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Gust/Caldera.shader");
        game.contact = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Gust/ContactShadow.shader");
        if (!game.contact || ShaderUtil.ShaderHasError(game.contact))
            throw new Exception("Contact shadow shader not available");
        if (!game.caldera) throw new Exception("Missing Caldera shader");
        if (ShaderUtil.ShaderHasError(game.caldera))
            throw new Exception(string.Join("\n",ShaderUtil.GetShaderMessages(game.caldera)
                .Select(s=>$"Caldera shader line {s.line}: {s.message}")));
        if (!Resources.Load<Texture2D>("Caldera/Cataracts")) throw new Exception("Missing waterfalls");
        if (!game.paint || !game.flat ||
            !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            throw new Exception("URP setup incomplete");
        foreach (var id in new[] { "Kite", "Mica", "Port", "Horizon" })
        {
            var model = Resources.Load<GameObject>("Models/" + id);
            if (!model) throw new Exception("Missing model: " + id);
            var rs = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = rs[0].bounds;
            foreach (var r in rs) bounds.Encapsulate(r.bounds);
            Debug.Log($"Gustline {id} bounds {bounds} parts {rs.Length} paint {rs[0].sharedMaterial.name}");
            if (id == "Port" && Mathf.Abs(bounds.size.x - 14) > .1f) throw new Exception("Port scale");
            if (id == "Port" && rs.Count(r=>r.name.StartsWith("Balcony_")) != 2)
                throw new Exception("Missing balcony mesh");
            if ((id == "Kite" || id == "Mica") && (!model.GetComponentsInChildren<Transform>().Any(o=>o.name=="PivotHead")
                || bounds.size.y < 1.6f || bounds.size.y > 3f)) throw new Exception("Pilot scale/rig: " + id);
        }
        PlayerSettings.companyName = "Gustline";
        PlayerSettings.productName = "GUSTLINE";
        PlayerSettings.bundleVersion = "0.1.1";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "local.gustline.arena");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Gustline/Build Windows")]
    public static void Windows() => Build(false);
    public static void TestPlayer() => Build(true);

    static void Build(bool qa)
    {
        Prepare();
        string path = qa ? "Build/QA/Gustline.exe" : "Build/Windows/Gustline.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath }, locationPathName = path, target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None, extraScriptingDefines = qa ? new[] { "GUST_QA" } : Array.Empty<string>()
        });
        if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
            throw new Exception("Gustline build failed: " + report.summary.result);
        Debug.Log("Gustline built: " + path + " bytes " + report.summary.totalSize);
    }
}
