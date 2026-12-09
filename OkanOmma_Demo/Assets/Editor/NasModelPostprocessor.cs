using UnityEditor;

// NAS에서 복사한 FBX는 Legacy 애니메이션으로 임포트 (Animation 컴포넌트로 간단히 재생)
public class NasModelPostprocessor : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/NAS/")) return;
        var mi = (ModelImporter)assetImporter;
        mi.animationType = ModelImporterAnimationType.Legacy;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = false;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/NAS/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.maxTextureSize = 1024;
        ti.alphaIsTransparency = true;
    }
}
