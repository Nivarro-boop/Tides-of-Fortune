using System;
using System.IO;
using System.Linq;
using Tides.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tides.Editing
{
/// <summary>Makes the scene of the game and builds the Windows and the Mac version.</summary>
public static class Builder
{
	const string Place = "Assets/Game/Tides.unity", Pipe = "Assets/Game/TidesPipeline.asset";

	/// <summary>The scene holds only the host. Everything else comes from the game itself.</summary>
	[MenuItem("Tides/Szene und Einstellungen einrichten")]
	public static void Prepare()
	{
		var pipe = AssetDatabase.LoadAssetAtPath<TidesPipelineAsset>(Pipe);
		if (!pipe) AssetDatabase.CreateAsset(pipe = ScriptableObject.CreateInstance<TidesPipelineAsset>(), Pipe);
		GraphicsSettings.defaultRenderPipeline = pipe;
		// Quality levels without an own pipeline use the default one.
		int level = QualitySettings.GetQualityLevel();
		for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = null; }
		QualitySettings.SetQualityLevel(level, false);

		PlayerSettings.companyName = PlayerSettings.productName = "Tides of Fortune";
		PlayerSettings.bundleVersion = TidesRuntime.ProjectSettings.get_setting("application/config/version").Str;
		PlayerSettings.runInBackground = true;
		PlayerSettings.resizableWindow = true;
		PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
		PlayerSettings.defaultScreenWidth = 1440;
		PlayerSettings.defaultScreenHeight = 810;
		PlayerSettings.forceSingleInstance = false;
		PlayerSettings.colorSpace = ColorSpace.Linear;
		PlayerSettings.gcIncremental = true;
		PlayerSettings.SplashScreen.show = false;
		PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
		PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);
		PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
		PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
		PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX, false);
		PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX, new[] { GraphicsDeviceType.Metal });
		PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.tidesoffortune.game");
		PlayerSettings.macOS.microphoneUsageDescription = "Damit du im Spiel mit Figuren und Mitspielern sprechen kannst.";
		var badge = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/badge.png");
		if (badge) PlayerSettings.SetIcons(NamedBuildTarget.Standalone, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Select(s => badge).ToArray(), IconKind.Application);

		var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
		var host = new GameObject("Tides of Fortune", typeof(Camera), typeof(AudioListener), typeof(View.Game));
		host.GetComponent<Camera>().cullingMask = 0;
		// Shaders are found by name, so the scene has to keep them in the build.
		host.GetComponent<View.Game>().shaders = AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Game/Shaders" }).Select(g => AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(s => s.name).ToArray();
		RenderSettings.skybox = null;
		RenderSettings.ambientMode = AmbientMode.Flat;
		RenderSettings.ambientLight = Color.black;
		if (!EditorSceneManager.SaveScene(scene, Place)) throw new IOException("The scene could not be saved");
		EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Place, true) };
		AssetDatabase.SaveAssets();
	}

	/// <summary>-out folder: where the version goes; -for mac: an app for Intel and Apple processors; -with tests: test scripts can be started with -script.</summary>
	public static void Build()
	{
		int code = 1;
		try
		{
			Prepare();
			foreach (var s in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Game/Shaders" }).Select(g => AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g))))
				if (ShaderUtil.ShaderHasError(s)) throw new Exception("Shader error in " + s.name);
			var to = Path.GetFullPath(Shots.Arg("-out", "../../.work/unity/tides"));
			Directory.CreateDirectory(to);
			bool mac = Shots.Arg("-for") == "mac";
			if (mac && !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX)) throw new Exception("Mac Build Support (Mono) fehlt im Editor");
			if (mac) EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "x64ARM64");
			var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Place }, locationPathName = Path.Combine(to, mac ? "Tides of Fortune.app" : "TidesOfFortune.exe"), target = mac ? BuildTarget.StandaloneOSX : BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4HC | BuildOptions.StrictMode, extraScriptingDefines = Shots.Arg("-with") == "tests" ? new[] { "TIDES_TESTS" } : null });
			if (r.summary.result != BuildResult.Succeeded) throw new Exception("Build " + r.summary.result);
			Debug.Log("SPEED build ok, " + (r.summary.totalSize / 1000000) + " MB, " + (int)r.summary.totalTime.TotalSeconds + " s");
			code = 0;
		}
		catch (Exception e) { Debug.LogException(e); }
		EditorApplication.Exit(code);
	}
}
}
