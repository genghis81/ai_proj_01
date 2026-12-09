using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 프리팹·머티리얼·씬을 만들고 WebGL로 빌드하는 배치 스크립트
public static class DemoBuilder
{
    // Resources/Models 이름 ← NAS 원본 폴더
    static readonly (string name, string folder)[] Models = {
        ("BusanMom",  "Assets/NAS/Characters/quest_header"),
        ("Minjun",    "Assets/NAS/Characters/quest_harvin"),
        ("OsakaOkan", "Assets/NAS/Characters/func_kafra_geffen_01"),
        ("Hazuki",    "Assets/NAS/Characters/quest_seedmer_Yurina"),
        ("Ferry",     "Assets/NAS/Props/vehicle_warship_001"),
        ("Mascot",    "Assets/NAS/Props/vehicle_goldporing_001"),
    };

    [MenuItem("Okan/Setup Assets")]
    public static void Setup()
    {
        Directory.CreateDirectory("Assets/Resources/Models");
        Directory.CreateDirectory("Assets/Resources/Materials");
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Resources/Anim");

        // 보드용 기본 머티리얼
        var lit = new Material(Shader.Find("Standard")) { color = Color.white };
        lit.SetFloat("_Glossiness", 0.2f);
        AssetDatabase.CreateAsset(lit, "Assets/Resources/Materials/Lit.mat");

        // 연출용 파티클 머티리얼 (NAS 이펙트 텍스처)
        var alpha = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
        var add = Shader.Find("Legacy Shaders/Particles/Additive");
        foreach (var (fxName, tex, additive) in new[] {
            ("FxSparkle", "b_particle001", true), ("FxGlow", "b_petal001", true), ("FxPetal", "b_petal001", false),
            ("FxFoam", "b_wave001", false), ("FxRing", "b_circle003", true), ("FxPoof", "b_explode001", false),
            ("FxSmoke", "b_smoke003", false), ("FxHeart", "b_heart001", true), ("FxSplash", "b_water_003", false) })
        {
            var m = new Material(additive ? add : alpha);
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/NAS/Effects/{tex}.png");
            m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            AssetDatabase.CreateAsset(m, $"Assets/Resources/Materials/{fxName}.mat");
        }

        var charShader = Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse");
        foreach (var (name, folder) in Models)
        {
            var files = Directory.GetFiles(folder, "*.FBX").Select(f => f.Replace('\\', '/')).ToArray();
            var baseFbx = files.First(f => !Path.GetFileName(f).Contains("@") && !Path.GetFileNameWithoutExtension(f).EndsWith("_stand") && !Path.GetFileNameWithoutExtension(f).Contains("_idle") && !Path.GetFileNameWithoutExtension(f).Contains("_fall") && !Path.GetFileNameWithoutExtension(f).Contains("_jump") && !Path.GetFileNameWithoutExtension(f).Contains("_run"));
            var png = Directory.GetFiles(folder, "*.png").Select(f => f.Replace('\\', '/')).First();
            var mat = new Material(charShader) { mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(png) };
            mat.SetFloat("_Cutoff", 0.4f);
            AssetDatabase.CreateAsset(mat, $"Assets/Resources/Materials/{name}.mat");

            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(baseFbx));
            go.name = name;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            var anim = go.GetComponent<Animation>() ?? go.AddComponent<Animation>();
            foreach (var c in AnimationUtility.GetAnimationClips(go)) anim.RemoveClip(c);
            string defaultClip = null;
            foreach (var f in files)
            {
                if (f == baseFbx) continue;
                string lower = Path.GetFileNameWithoutExtension(f).ToLower();
                string kind = lower.Contains("idle") ? "idle" : lower.Contains("talk") ? "talk" : lower.Contains("walk") || lower.Contains("run") ? "walk" : lower.Contains("stand") ? "stand" : null;
                if (kind == null) continue;
                var clip = AssetDatabase.LoadAllAssetsAtPath(f).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (clip == null) continue;
                string clipName = $"{name}_{kind}";
                if (anim.GetClip(clipName) != null) continue;
                var copy = Object.Instantiate(clip);
                copy.name = clipName; copy.legacy = true;
                AssetDatabase.CreateAsset(copy, $"Assets/Resources/Anim/{clipName}.anim");
                anim.AddClip(copy, clipName);
                if (kind == "idle" || (defaultClip == null && kind == "stand")) defaultClip = clipName;
            }
            if (defaultClip != null) { anim.clip = anim.GetClip(defaultClip); anim.playAutomatically = true; anim.wrapMode = WrapMode.Loop; }
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            string clipNames = string.Join(",", anim.Cast<AnimationState>().Select(s => s.name));
            PrefabUtility.SaveAsPrefabAsset(go, $"Assets/Resources/Models/{name}.prefab");
            Object.DestroyImmediate(go);
            Debug.Log($"PREFAB {name} base={Path.GetFileName(baseFbx)} clips={clipNames}");
        }

        // 씬
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var game = new GameObject("Game");
        game.AddComponent<Okan.GameManager>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };

        PlayerSettings.productName = "오캉과 엄마 (Demo)";
        PlayerSettings.companyName = "Dev2Div";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.WebGL.template = "PROJECT:Okan";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
    }

    // 자동 플레이 테스트용 윈도우 빌드 (저장소 밖 폴더)
    public static void BuildWindows()
    {
        Setup();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = Path.GetFullPath("../../wintest/Okan.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log("BUILD RESULT " + report.summary.result + " errors=" + report.summary.totalErrors);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    public static void BuildWebGL()
    {
        Setup();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        var outDir = Path.GetFullPath("../WebGLBuild");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = outDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        });
        Debug.Log("BUILD RESULT " + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
