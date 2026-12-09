using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class PreviewRenderer
{
    public static void RenderAll()
    {
        var outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../previews"));
        Directory.CreateDirectory(outDir);
        var shader = Shader.Find("Unlit/Transparent Cutout");
        foreach (var dir in Directory.GetDirectories("Assets/NAS/Characters").Concat(Directory.GetDirectories("Assets/NAS/Props")))
        {
            var name = Path.GetFileName(dir);
            var fbx = Directory.GetFiles(dir, "*.FBX").FirstOrDefault(f => !Path.GetFileName(f).Contains("@") && !Path.GetFileName(f).Contains("_stand") && !Path.GetFileName(f).Contains("_talk") && !Path.GetFileName(f).Contains("_idle"));
            var png = Directory.GetFiles(dir, "*.png").FirstOrDefault(f => !f.Contains("emo") && !f.Contains("alpha"));
            if (fbx == null) { Debug.Log("NOFBX " + name); continue; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx.Replace('\\', '/'));
            var go = Object.Instantiate(prefab);
            var mat = new Material(shader);
            if (png != null) mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(png.Replace('\\', '/'));
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            // 대기 포즈 샘플
            var clipPath = Directory.GetFiles(dir, "*.FBX").FirstOrDefault(f => f.Contains("idle")) ?? Directory.GetFiles(dir, "*.FBX").FirstOrDefault(f => f.Contains("stand"));
            if (clipPath != null)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(clipPath.Replace('\\', '/')).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (clip != null) clip.SampleAnimation(go, 0f);
            }
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            var camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.85f, 0.88f, 0.92f);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            cam.transform.position = b.center + new Vector3(0, 0, 1) * size * 2.2f;
            cam.transform.LookAt(b.center);
            cam.fieldOfView = 30;
            var rt = new RenderTexture(384, 384, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(384, 384); tex.ReadPixels(new Rect(0, 0, 384, 384), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            Debug.Log($"PREVIEW {name} bounds={b.size} clip={(clipPath != null ? Path.GetFileName(clipPath) : "none")}");
            Object.DestroyImmediate(go); Object.DestroyImmediate(camGo);
        }
    }
}
