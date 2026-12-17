using UnityEditor;
using UnityEngine;

public sealed class CharacterSourceImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetImporter.importSettingsMissing || !assetPath.StartsWith("Assets/CharacterTests/Sources/") ||
            !assetPath.EndsWith(".fbx",System.StringComparison.OrdinalIgnoreCase)) return;
        var importer = (ModelImporter)assetImporter;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.Import;
        importer.importBlendShapes = true;
        importer.importBlendShapeNormals = ModelImporterNormals.Import;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.generateSecondaryUV = false;
        importer.weldVertices = false;
    }
}
