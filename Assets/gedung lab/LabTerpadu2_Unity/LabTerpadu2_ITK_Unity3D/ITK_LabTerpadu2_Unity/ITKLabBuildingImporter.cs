#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Auto-setup script for Laboratorium Terpadu 2 - Institut Teknologi Kalimantan (ITK).
/// Place this script inside an "Editor" folder in your Unity project (e.g. Assets/ITK_LabTerpadu2/Editor/).
/// Then click: Tools -> ITK Lab Terpadu 2 -> Setup Model & Create Prefab
/// </summary>
public class ITKLabBuildingImporter : EditorWindow
{
    [MenuItem("Tools/ITK Lab Terpadu 2/Setup Model & Create Prefab")]
    public static void SetupLabModel()
    {
        string[] guids = AssetDatabase.FindAssets("LabTerpadu2_ITK t:Model");
        if (guids.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "Model Tidak Ditemukan",
                "Pastikan file 'LabTerpadu2_ITK.obj' dan 'LabTerpadu2_ITK.mtl' sudah dimasukkan ke dalam folder Assets Unity.",
                "OK"
            );
            return;
        }

        string modelPath = AssetDatabase.GUIDToAssetPath(guids[0]);
        ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer != null)
        {
            importer.globalScale = 1.0f;
            importer.useFileScale = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
        }

        GameObject sourceAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(sourceAsset);
        instance.name = "LabTerpadu2_ITK_Building";

        // Configure materials (Glass transparency & PBR smoothness) & MeshColliders
        foreach (MeshRenderer mr in instance.GetComponentsInChildren<MeshRenderer>(true))
        {
            GameObject child = mr.gameObject;

            // Add MeshCollider to walkable floors, stairs, walls, and skybridge
            if (!child.name.Contains("Glass") && !child.name.Contains("Louvers"))
            {
                if (child.GetComponent<MeshCollider>() == null)
                {
                    child.AddComponent<MeshCollider>();
                }
            }

            foreach (Material mat in mr.sharedMaterials)
            {
                if (mat == null) continue;
                if (mat.name.Contains("Glass_Window"))
                {
                    // Set Standard / URP transparent mode
                    if (mat.HasProperty("_Surface"))
                    {
                        mat.SetFloat("_Surface", 1f); // URP Transparent
                    }
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_ALPHABLEND_ON");
                    mat.renderQueue = 3000;
                    Color c = mat.color;
                    c.a = 0.35f;
                    mat.color = c;
                }
                else if (mat.name.Contains("Facade_Yellow_ACP"))
                {
                    if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.55f);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.55f);
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.25f);
                }
                else if (mat.name.Contains("Stainless_Steel") || mat.name.Contains("Galvanized_Steel"))
                {
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.85f);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.70f);
                }
            }
        }

        string prefabFolder = "Assets/ITK_LabTerpadu2/Prefabs";
        if (!AssetDatabase.IsValidFolder("Assets/ITK_LabTerpadu2"))
            AssetDatabase.CreateFolder("Assets", "ITK_LabTerpadu2");
        if (!AssetDatabase.IsValidFolder(prefabFolder))
            AssetDatabase.CreateFolder("Assets/ITK_LabTerpadu2", "Prefabs");

        string prefabPath = prefabFolder + "/LabTerpadu2_ITK.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(instance, prefabPath, InteractionMode.AutomatedAction);
        Selection.activeGameObject = instance;

        EditorUtility.DisplayDialog(
            "Berhasil!",
            "Model 3D Gedung Laboratorium Terpadu 2 ITK berhasil di-setup lengkap dengan Collider dan Prefab di:\n" + prefabPath,
            "Mantap!"
        );
    }
}
#endif
