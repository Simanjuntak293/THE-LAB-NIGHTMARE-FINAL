using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Menu: Tools > The Lab Nightmare > Pasang Crosshair
/// Menambahkan objek "Crosshair" (CrosshairHUD + tekstur Crosshair_04 OccaSoftware) ke scene yang sedang dibuka.
public static class PasangCrosshair
{
    const string PATH_TEKSTUR = "Assets/OccaSoftware/Crosshairs/Art/Textures/Crosshair_04.png";

    [MenuItem("Tools/The Lab Nightmare/Pasang Crosshair")]
    static void Pasang()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PATH_TEKSTUR);
        if (tex == null)
        {
            EditorUtility.DisplayDialog("Crosshair", "Tekstur tidak ditemukan:\n" + PATH_TEKSTUR + "\n\nImport paket 'Crosshairs' (OccaSoftware) dari Package Manager > My Assets.", "OK");
            return;
        }
        var ada = Object.FindAnyObjectByType<CrosshairHUD>();
        if (ada == null)
        {
            var go = new GameObject("Crosshair");
            Undo.RegisterCreatedObjectUndo(go, "Pasang Crosshair");
            ada = go.AddComponent<CrosshairHUD>();
        }
        Undo.RecordObject(ada, "Pasang Crosshair");
        ada.tekstur = tex;
        EditorUtility.SetDirty(ada);
        Selection.activeGameObject = ada.gameObject;
        EditorSceneManager.MarkSceneDirty(ada.gameObject.scene);
        EditorUtility.DisplayDialog("Crosshair", "Crosshair dipasang (Crosshair_04 - OccaSoftware).\nTekan Ctrl+S untuk menyimpan scene.", "OK");
    }
}
