// Tools > The Lab Nightmare > Perbagus Menu Jeda
// Mengganti tampilan menu jeda (ESC) di scene "game" dengan gaya yang sama seperti menu utama baru:
// layar digelapkan + vinyet, judul "JEDA" merah, tombol teks LANJUTKAN / MENU UTAMA dengan efek sorot,
// dan konfirmasi sebelum kembali ke menu utama. Logika tetap memakai PauseMenu.cs (Resume / LoadMainMenu).
// Panel jeda lama TIDAK dihapus: hanya dinonaktifkan dan diberi nama "(cadangan)".
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class PasangMenuJeda
{
    const string FOLDER = "Assets/UI/Menu";
    const string NAMA = "Menu_Jeda";
    static readonly Color MERAH = new Color(0.91f, 0.15f, 0.12f, 1f);
    static readonly Color ABU = new Color(0.62f, 0.62f, 0.66f, 1f);
    static readonly Color PUTIH = new Color(0.86f, 0.86f, 0.88f, 1f);

    [MenuItem("Tools/The Lab Nightmare/Perbagus Menu Jeda")]
    public static void Pasang()
    {
        var pm = Object.FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
        if (!pm)
        {
            EditorUtility.DisplayDialog("Perbagus Menu Jeda", "PauseMenu tidak ditemukan. Buka scene 'game' dulu.", "OK");
            return;
        }
        var so = new SerializedObject(pm);
        var prop = so.FindProperty("pauseMenuUI");
        var panelLama = prop.objectReferenceValue as GameObject;

        // induk: kanvas tempat panel lama berada (atau kanvas baru kalau tidak ada)
        Transform induk = null;
        if (panelLama && panelLama.name == NAMA) { induk = panelLama.transform.parent; Undo.DestroyObjectImmediate(panelLama); panelLama = null; }
        var lamaCadangan = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name.EndsWith("(cadangan menu jeda)"));
        if (panelLama)
        {
            induk = panelLama.transform.parent;
            Undo.RecordObject(panelLama, "Panel jeda lama");
            panelLama.name = panelLama.name + " (cadangan menu jeda)";
            panelLama.SetActive(false);
        }
        else if (lamaCadangan) induk = lamaCadangan.parent;
        if (!induk)
        {
            var c = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.isRootCanvas);
            induk = c ? c.transform : null;
        }
        if (!induk) { EditorUtility.DisplayDialog("Perbagus Menu Jeda", "Canvas tidak ditemukan.", "OK"); return; }
        var sisa = induk.Find(NAMA); if (sisa) Undo.DestroyObjectImmediate(sisa.gameObject);

        Directory.CreateDirectory(FOLDER);
        var font = TMP_Settings.defaultFontAsset;

        // ---- panel layar penuh dengan kanvas sendiri (selalu di atas HUD)
        var akar = Buat(NAMA, induk); Penuh(akar);
        Undo.RegisterCreatedObjectUndo(akar.gameObject, "Menu jeda");
        var kanvas = akar.gameObject.AddComponent<Canvas>();
        kanvas.overrideSorting = true; kanvas.sortingOrder = 500;
        akar.gameObject.AddComponent<GraphicRaycaster>();
        var gelap = akar.gameObject.AddComponent<Image>(); gelap.color = new Color(0.01f, 0f, 0f, 0.74f);   // menahan klik ke game
        var vin = Buat("Vinyet", akar); Penuh(vin);
        var rv = vin.gameObject.AddComponent<RawImage>(); rv.texture = Tekstur("Vinyet.png", true); rv.raycastTarget = false;
        var kiri = Buat("Bayangan_Kiri", akar); kiri.anchorMin = Vector2.zero; kiri.anchorMax = new Vector2(0.6f, 1); kiri.offsetMin = kiri.offsetMax = Vector2.zero;
        var rk = kiri.gameObject.AddComponent<RawImage>(); rk.texture = Tekstur("Gradasi_Kiri.png", false); rk.raycastTarget = false;

        // ---- kolom kiri: judul + tombol (posisi relatif tengah-kiri layar, aman untuk semua resolusi)
        var kolom = Buat("Kolom", akar);
        kolom.anchorMin = kolom.anchorMax = new Vector2(0, 0.5f); kolom.pivot = new Vector2(0, 0.5f);
        kolom.anchoredPosition = new Vector2(150, 0); kolom.sizeDelta = new Vector2(900, 800);

        var judul = Teks("Judul", kolom, font, "JEDA", 120, MERAH, TextAlignmentOptions.TopLeft, FontStyles.Bold);
        Tempel(judul.rectTransform, new Vector2(0, 1), Vector2.zero, new Vector2(900, 140));
        judul.characterSpacing = 14f;
        var mat = AssetDatabase.LoadAssetAtPath<Material>(FOLDER + "/Judul_Glow.mat");
        if (mat) judul.fontSharedMaterial = mat;
        var sub = Teks("Subjudul", kolom, font, "PERMAINAN DIHENTIKAN SEMENTARA", 24, ABU, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        Tempel(sub.rectTransform, new Vector2(0, 1), new Vector2(6, -150), new Vector2(900, 36)); sub.characterSpacing = 4f;
        var garis = Buat("Garis", kolom); Tempel(garis, new Vector2(0, 1), new Vector2(6, -200), new Vector2(380, 4));
        garis.gameObject.AddComponent<Image>().color = MERAH;

        var bLanjut = TombolMenu("Tombol_Lanjutkan", kolom, font, "LANJUTKAN", new Vector2(6, -260));
        UnityEventTools.AddPersistentListener(bLanjut.onClick, new UnityAction(pm.Resume));
        var bMenu = TombolMenu("Tombol_MenuUtama", kolom, font, "MENU UTAMA", new Vector2(6, -352));
        var nav1 = bLanjut.navigation; nav1.mode = Navigation.Mode.Explicit; nav1.selectOnDown = bMenu; bLanjut.navigation = nav1;
        var nav2 = bMenu.navigation; nav2.mode = Navigation.Mode.Explicit; nav2.selectOnUp = bLanjut; bMenu.navigation = nav2;

        // kecerahan: slider + mode GELAP / NORMAL / TERANG (pengaturan sama dengan menu utama)
        var wadah = Buat("Kecerahan", kolom); Tempel(wadah, new Vector2(0, 1), new Vector2(6, -470), new Vector2(820, 210));
        PasangMenuUtama.BarisKecerahan(wadah, font, new Vector2(0, 50));

        var petunjuk = Teks("Petunjuk", kolom, font, "Tekan ESC untuk melanjutkan", 22, new Color(0.5f, 0.5f, 0.54f), TextAlignmentOptions.TopLeft, FontStyles.Italic);
        Tempel(petunjuk.rectTransform, new Vector2(0, 1), new Vector2(6, -700), new Vector2(900, 34));

        // ---- konfirmasi kembali ke menu utama
        var konf = Buat("Konfirmasi", akar); Penuh(konf);
        konf.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);
        var kartu = Buat("Kartu", konf); Tempel(kartu, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 360), new Vector2(0.5f, 0.5f));
        kartu.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.06f, 0.96f);
        var atas = Buat("Garis_Atas", kartu); atas.anchorMin = new Vector2(0, 1); atas.anchorMax = Vector2.one; atas.pivot = new Vector2(0.5f, 1); atas.sizeDelta = new Vector2(0, 5); atas.anchoredPosition = Vector2.zero;
        atas.gameObject.AddComponent<Image>().color = MERAH;
        var tk = Teks("Judul", kartu, font, "KEMBALI KE MENU UTAMA?", 40, MERAH, TextAlignmentOptions.Center, FontStyles.Bold);
        Tempel(tk.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(760, 60), new Vector2(0.5f, 0.5f)); tk.characterSpacing = 4f;
        var isi = Teks("Isi", kartu, font, "Progres permainan saat ini akan hilang.", 26, PUTIH, TextAlignmentOptions.Center, FontStyles.Normal);
        Tempel(isi.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(760, 40), new Vector2(0.5f, 0.5f));
        var bYa = TombolKecil("Tombol_Ya", kartu, font, "YA, KELUAR", new Vector2(-170, 70));
        UnityEventTools.AddPersistentListener(bYa.onClick, new UnityAction(pm.LoadMainMenu));
        var bBatal = TombolKecil("Tombol_Batal", kartu, font, "BATAL", new Vector2(170, 70));
        UnityEventTools.AddBoolPersistentListener(bBatal.onClick, new UnityAction<bool>(konf.gameObject.SetActive), false);
        UnityEventTools.AddBoolPersistentListener(bMenu.onClick, new UnityAction<bool>(konf.gameObject.SetActive), true);
        konf.gameObject.SetActive(false);
        // konfirmasi selalu tertutup lagi setiap menu jeda dibuka
        var reset = akar.gameObject.AddComponent<TutupSaatAktif>(); reset.target = konf.gameObject;

        prop.objectReferenceValue = akar.gameObject;
        so.ApplyModifiedProperties();
        akar.gameObject.SetActive(false);
        foreach (Transform t in akar.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);

        EditorSceneManager.MarkSceneDirty(pm.gameObject.scene);
        Selection.activeGameObject = akar.gameObject;
        EditorUtility.DisplayDialog("Perbagus Menu Jeda", "Menu jeda baru terpasang (panel lama disimpan nonaktif).\n\nTekan Ctrl+S untuk menyimpan scene game.", "OK");
    }

    // ================================================================== pembantu
    static RectTransform Buat(string nama, Transform induk)
    {
        var g = new GameObject(nama, typeof(RectTransform));
        g.layer = 5;
        g.transform.SetParent(induk, false);
        return (RectTransform)g.transform;
    }
    static void Penuh(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0.5f); }
    static void Tempel(RectTransform r, Vector2 jangkar, Vector2 posisi, Vector2 ukuran, Vector2? pivot = null)
    {
        r.anchorMin = r.anchorMax = jangkar; r.pivot = pivot ?? new Vector2(0, 1);
        r.anchoredPosition = posisi; r.sizeDelta = ukuran;
    }
    static TextMeshProUGUI Teks(string nama, Transform induk, TMP_FontAsset font, string isi, float ukuran, Color warna, TextAlignmentOptions rata, FontStyles gaya)
    {
        var t = Buat(nama, induk).gameObject.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.text = isi; t.fontSize = ukuran; t.color = warna; t.alignment = rata; t.fontStyle = gaya;
        t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }
    static Button TombolMenu(string nama, Transform induk, TMP_FontAsset font, string label, Vector2 posisi)
    {
        var r = Buat(nama, induk); Tempel(r, new Vector2(0, 1), posisi, new Vector2(560, 76));
        r.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        var pen = Buat("Penanda", r); pen.anchorMin = pen.anchorMax = new Vector2(0, 0.5f); pen.pivot = new Vector2(0, 0.5f); pen.anchoredPosition = Vector2.zero; pen.sizeDelta = new Vector2(0, 4);
        pen.gameObject.AddComponent<Image>().color = MERAH;
        var t = Teks("Label", r, font, label, 46, PUTIH, TextAlignmentOptions.Left, FontStyles.Bold);
        t.characterSpacing = 8f; Penuh(t.rectTransform); t.rectTransform.pivot = new Vector2(0, 0.5f);
        var ef = r.gameObject.AddComponent<MenuTombolEfek>();
        ef.label = t; ef.penanda = pen; ef.warnaNormal = PUTIH; ef.warnaSorot = MERAH; ef.geser = 64f; ef.lebarPenanda = 46f;
        return b;
    }
    static Button TombolKecil(string nama, Transform kartu, TMP_FontAsset font, string label, Vector2 posisi)
    {
        var r = Buat(nama, kartu); Tempel(r, new Vector2(0.5f, 0), posisi, new Vector2(300, 64), new Vector2(0.5f, 0.5f));
        var img = r.gameObject.AddComponent<Image>(); img.color = new Color(0.12f, 0.12f, 0.13f, 1f);
        var b = r.gameObject.AddComponent<Button>();
        var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.55f, 0.5f); cb.pressedColor = new Color(0.8f, 0.3f, 0.25f); cb.selectedColor = Color.white; b.colors = cb;
        b.targetGraphic = img;
        var g = Buat("Garis", r); g.anchorMin = Vector2.zero; g.anchorMax = new Vector2(1, 0); g.pivot = new Vector2(0.5f, 0); g.sizeDelta = new Vector2(0, 3); g.anchoredPosition = Vector2.zero;
        g.gameObject.AddComponent<Image>().color = MERAH;
        var t = Teks("Label", r, font, label, 28, PUTIH, TextAlignmentOptions.Center, FontStyles.Bold);
        t.characterSpacing = 5f; Penuh(t.rectTransform);
        return b;
    }
    static Texture2D Tekstur(string file, bool radial)
    {
        string path = FOLDER + "/" + file;
        if (!File.Exists(path))
        {
            Texture2D tx;
            if (radial)
            {
                const int N = 256; tx = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N - 0.5f, dy = (y + 0.5f) / N - 0.5f;
                    float d = Mathf.Sqrt(dx * dx * 1.2f + dy * dy) / 0.62f;
                    tx.SetPixel(x, y, new Color(0, 0, 0, Mathf.Clamp01(Mathf.SmoothStep(0.45f, 1.05f, d)) * 0.92f));
                }
            }
            else
            {
                const int W = 256; tx = new Texture2D(W, 4, TextureFormat.RGBA32, false);
                for (int x = 0; x < W; x++) { float a = Mathf.Pow(1f - x / (W - 1f), 1.6f) * 0.85f; for (int y = 0; y < 4; y++) tx.SetPixel(x, y, new Color(0, 0, 0, a)); }
            }
            File.WriteAllBytes(path, tx.EncodeToPNG()); Object.DestroyImmediate(tx);
            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp) { imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport(); }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
