using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;

/// Menu: Tools > The Lab Nightmare > Pasang Video Proyektor
/// Membuat objek "Proyektor_Video_Acak" di scene dan mengisinya dengan semua video di Assets/Videos/Proyektor.
/// Video dibagikan acak ke proyektor kelas setiap kali game dimulai (lihat ProyektorVideoAcak.cs).
public static class PasangVideoProyektor
{
    const string FOLDER = "Assets/Videos/Proyektor";

    [MenuItem("Tools/The Lab Nightmare/Pasang Video Proyektor")]
    static void Pasang()
    {
        var klip = AssetDatabase.FindAssets("t:VideoClip", new[] { FOLDER })
            .Select(g => AssetDatabase.LoadAssetAtPath<VideoClip>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(v => v != null).OrderBy(v => v.name).ToArray();
        if (klip.Length == 0)
        {
            EditorUtility.DisplayDialog("Video Proyektor", "Tidak ada video di " + FOLDER + ".", "OK");
            return;
        }
        var m = Object.FindAnyObjectByType<ProyektorVideoAcak>();
        if (m == null)
        {
            var go = new GameObject("Proyektor_Video_Acak");
            Undo.RegisterCreatedObjectUndo(go, "Pasang Video Proyektor");
            m = go.AddComponent<ProyektorVideoAcak>();
        }
        Undo.RecordObject(m, "Pasang Video Proyektor");
        m.video = klip;
        EditorUtility.SetDirty(m);
        Selection.activeGameObject = m.gameObject;
        EditorSceneManager.MarkSceneDirty(m.gameObject.scene);
        EditorUtility.DisplayDialog("Video Proyektor",
            klip.Length + " video dipasang.\nVideo dibagikan ke kelas Gedung E (E101 - E307), 1 proyektor = 1 video,\n" +
            "dan pembagiannya selalu sama setiap main. Proyektor sisanya (Gedung F) tetap slide.\n\nTekan Ctrl+S untuk menyimpan scene.", "OK");
    }
}
