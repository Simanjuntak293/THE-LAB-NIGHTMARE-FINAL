// Tools > The Lab Nightmare > Perbagus Menu Utama
// Menyusun ulang UI scene "menu": latar sinematik gelap + judul berkedip, tombol teks di kiri dengan efek sorot,
// panel Pengaturan (slider volume & sensitivitas dengan angka) dan panel Kredit yang bergulir otomatis.
// UI lama TIDAK dihapus: dipindah ke "UI_Lama (cadangan)" dan dinonaktifkan. Fungsi tombol tetap memakai MainMenu.cs.
// Isi kredit dibaca dari Assets/UI/Menu/Kredit.txt (bisa diedit, lalu jalankan menu ini lagi).
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class PasangMenuUtama
{
    const string FOLDER = "Assets/UI/Menu";
    const string FILE_KREDIT = FOLDER + "/Kredit.txt";
    const string NAMA_UI = "UI_Menu";
    const string NAMA_LAMA = "UI_Lama (cadangan)";

    static readonly Color MERAH = new Color(0.91f, 0.15f, 0.12f, 1f);
    static readonly Color ABU = new Color(0.62f, 0.62f, 0.66f, 1f);
    static readonly Color PUTIH = new Color(0.86f, 0.86f, 0.88f, 1f);
    static readonly Color KARTU = new Color(0.05f, 0.05f, 0.06f, 0.94f);

    [MenuItem("Tools/The Lab Nightmare/Perbagus Menu Utama")]
    public static void Pasang()
    {
        var mm = Object.FindAnyObjectByType<MainMenu>();
        var canvas = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(c => c.isRootCanvas);
        if (!mm || !canvas)
        {
            EditorUtility.DisplayDialog("Perbagus Menu Utama", "Buka scene 'menu' dulu (butuh MainMenu dan Canvas).", "OK");
            return;
        }
        Directory.CreateDirectory(FOLDER);
        var font = TMP_Settings.defaultFontAsset;

        // ---- 1. simpan UI lama (sekali saja), hapus UI baru versi sebelumnya
        var lamaUI = canvas.transform.Find(NAMA_LAMA);
        Sprite spriteLatar = null;
        foreach (var img in canvas.GetComponentsInChildren<Image>(true))
            if (img.sprite && img.sprite.texture && img.sprite.texture.name.Contains("lab-komputer")) { spriteLatar = img.sprite; break; }
        if (!lamaUI)
        {
            lamaUI = new GameObject(NAMA_LAMA, typeof(RectTransform)).transform;
            Undo.RegisterCreatedObjectUndo(lamaUI.gameObject, "UI lama");
            lamaUI.SetParent(canvas.transform, false);
            Penuh((RectTransform)lamaUI);
            foreach (Transform t in canvas.transform.Cast<Transform>().ToList())
                if (t != lamaUI && t.name != NAMA_UI) Undo.SetTransformParent(t, lamaUI, "UI lama");
        }
        lamaUI.gameObject.SetActive(false);
        var lamaBaru = canvas.transform.Find(NAMA_UI);
        if (lamaBaru) Undo.DestroyObjectImmediate(lamaBaru.gameObject);

        // ---- 2. skala kanvas mengikuti layar (1920x1080)
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler)
        {
            Undo.RecordObject(scaler, "Canvas");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        var akar = Buat(NAMA_UI, canvas.transform); Penuh(akar);
        Undo.RegisterCreatedObjectUndo(akar.gameObject, "UI menu");

        // ---- 3. latar
        var latar = Buat("Latar", akar); Penuh(latar);
        var gLatar = latar.gameObject.AddComponent<Image>();
        gLatar.sprite = spriteLatar; gLatar.color = spriteLatar ? new Color(0.78f, 0.74f, 0.74f) : new Color(0.08f, 0.08f, 0.09f);
        gLatar.raycastTarget = false;
        if (spriteLatar)
        {
            var arf = latar.gameObject.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            arf.aspectRatio = spriteLatar.rect.width / Mathf.Max(1f, spriteLatar.rect.height);
        }
        var gelap = Buat("Gelap", akar); Penuh(gelap);
        var gGelap = gelap.gameObject.AddComponent<Image>(); gGelap.color = new Color(0.02f, 0.0f, 0.0f, 0.62f); gGelap.raycastTarget = false;
        var vinyet = Buat("Vinyet", akar); Penuh(vinyet);
        var rVinyet = vinyet.gameObject.AddComponent<RawImage>(); rVinyet.texture = TeksturVinyet(); rVinyet.raycastTarget = false;
        var kiri = Buat("Bayangan_Kiri", akar);
        kiri.anchorMin = new Vector2(0, 0); kiri.anchorMax = new Vector2(0.62f, 1); kiri.offsetMin = kiri.offsetMax = Vector2.zero;
        var rKiri = kiri.gameObject.AddComponent<RawImage>(); rKiri.texture = TeksturGradasi(); rKiri.raycastTarget = false;

        // ---- 4. menu utama (kolom kiri)
        var utama = Buat("Panel_Utama", akar); Penuh(utama);
        var judul = Teks("Judul", utama, font, "THE LAB\nNIGHTMARE", 128, MERAH, TextAlignmentOptions.TopLeft, FontStyles.Bold);
        Tempel(judul.rectTransform, new Vector2(0, 1), new Vector2(150, -120), new Vector2(1100, 300));
        judul.characterSpacing = 6f; judul.lineSpacing = -18f;
        judul.fontSharedMaterial = MaterialJudul(font);
        var sub = Teks("Subjudul", utama, font, "INSTITUT TEKNOLOGI KALIMANTAN  ·  GEDUNG E, F & LAB TERPADU 2", 24, ABU, TextAlignmentOptions.TopLeft, FontStyles.Normal);
        Tempel(sub.rectTransform, new Vector2(0, 1), new Vector2(156, -425), new Vector2(1200, 40));
        sub.characterSpacing = 4f;
        var garis = Buat("Garis", utama); Tempel(garis, new Vector2(0, 1), new Vector2(156, -472), new Vector2(380, 4));
        garis.gameObject.AddComponent<Image>().color = MERAH;

        var tombol = new[] { ("MULAI", (UnityAction)mm.StartGame), ("PENGATURAN", (UnityAction)mm.OpenSettings), ("KREDIT", (UnityAction)mm.OpenCredits), ("KELUAR", (UnityAction)mm.QuitGame) };
        Selectable sebelumnya = null; Button pertama = null;
        for (int i = 0; i < tombol.Length; i++)
        {
            var b = TombolMenu("Tombol_" + tombol[i].Item1, utama, font, tombol[i].Item1, new Vector2(156, -560 - i * 92), tombol[i].Item2);
            if (!pertama) pertama = b;
            if (sebelumnya) { var na = sebelumnya.navigation; na.mode = Navigation.Mode.Explicit; na.selectOnDown = b; sebelumnya.navigation = na; var nb = b.navigation; nb.mode = Navigation.Mode.Explicit; nb.selectOnUp = sebelumnya; b.navigation = nb; }
            sebelumnya = b;
        }
        var kaki = Teks("Kaki", utama, font, "© 2026  Brian Frisco Simanjuntak  ·  Informatika ITK", 20, new Color(0.5f, 0.5f, 0.54f), TextAlignmentOptions.BottomLeft, FontStyles.Normal);
        Tempel(kaki.rectTransform, new Vector2(0, 0), new Vector2(156, 56), new Vector2(1000, 30), new Vector2(0, 0));
        var versi = Teks("Versi", utama, font, "Unity 6  ·  v1.0", 20, new Color(0.5f, 0.5f, 0.54f), TextAlignmentOptions.BottomRight, FontStyles.Normal);
        Tempel(versi.rectTransform, new Vector2(1, 0), new Vector2(-80, 56), new Vector2(500, 30), new Vector2(1, 0));

        var efek = akar.gameObject.AddComponent<MenuLatarEfek>();
        efek.latar = latar; efek.lapisanGelap = gGelap; efek.judul = judul; efek.alfaGelap = 0.62f;

        // ---- 5. panel Pengaturan
        var pengaturan = PanelLayar("Panel_Pengaturan", akar, font, "PENGATURAN", new Vector2(980, 800), out RectTransform kartuP);
        var sVol = BarisSlider(kartuP, font, "Volume", new Vector2(0, 190), 0f, 1f, true);
        var sSen = BarisSlider(kartuP, font, "Sensitivitas Mouse", new Vector2(0, 70), 0.5f, 10f, false);
        BarisKecerahan(kartuP, font, new Vector2(0, -50));
        var petunjuk = Teks("Petunjuk", kartuP, font, "Tekan ESC untuk kembali", 20, new Color(0.5f, 0.5f, 0.54f), TextAlignmentOptions.Center, FontStyles.Italic);
        Tempel(petunjuk.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 118), new Vector2(700, 30), new Vector2(0.5f, 0.5f));
        TombolKecil("Tombol_Kembali", kartuP, font, "KEMBALI", new Vector2(0, 58), mm.CloseSettings);

        // ---- 6. panel Kredit (bergulir)
        var kredit = PanelLayar("Panel_Kredit", akar, font, "KREDIT", new Vector2(1320, 940), out RectTransform kartuK);
        var vp = Buat("Viewport", kartuK);
        vp.anchorMin = new Vector2(0, 0); vp.anchorMax = new Vector2(1, 1); vp.offsetMin = new Vector2(50, 120); vp.offsetMax = new Vector2(-50, -130);
        vp.gameObject.AddComponent<RectMask2D>();
        var vpImg = vp.gameObject.AddComponent<Image>(); vpImg.color = new Color(0, 0, 0, 0.001f);
        var isi = Teks("Isi_Kredit", vp, font, BacaKredit(), 28, PUTIH, TextAlignmentOptions.Top, FontStyles.Normal);
        var rIsi = isi.rectTransform; rIsi.anchorMin = new Vector2(0, 1); rIsi.anchorMax = new Vector2(1, 1); rIsi.pivot = new Vector2(0.5f, 1);
        rIsi.anchoredPosition = Vector2.zero; rIsi.sizeDelta = new Vector2(0, 2000);
        isi.lineSpacing = 8f; isi.textWrappingMode = TextWrappingModes.Normal; isi.richText = true;
        var csf = isi.gameObject.AddComponent<ContentSizeFitter>(); csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = kartuK.gameObject.AddComponent<ScrollRect>();
        sr.viewport = vp; sr.content = rIsi; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40f; sr.inertia = true;
        var gl = kartuK.gameObject.AddComponent<KreditGulir>(); gl.gulir = sr; gl.kecepatan = 45f;
        var pk = Teks("Petunjuk", kartuK, font, "Gulir dengan mouse  ·  ESC untuk kembali", 20, new Color(0.5f, 0.5f, 0.54f), TextAlignmentOptions.Center, FontStyles.Italic);
        Tempel(pk.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(800, 30), new Vector2(0.5f, 0.5f));
        TombolKecil("Tombol_Kembali", kartuK, font, "KEMBALI", new Vector2(0, 50), mm.CloseCredits);

        // ---- 7. sambungkan ke MainMenu
        var so = new SerializedObject(mm);
        so.FindProperty("settingsPanel").objectReferenceValue = pengaturan.gameObject;
        so.FindProperty("creditsPanel").objectReferenceValue = kredit.gameObject;
        so.FindProperty("volumeSlider").objectReferenceValue = sVol;
        so.FindProperty("sensitivitySlider").objectReferenceValue = sSen;
        so.ApplyModifiedProperties();
        pengaturan.gameObject.SetActive(false);
        kredit.gameObject.SetActive(false);

        var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (es && pertama) { Undo.RecordObject(es, "EventSystem"); es.firstSelectedGameObject = null; }

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Selection.activeGameObject = akar.gameObject;
        EditorUtility.DisplayDialog("Perbagus Menu Utama",
            "Menu utama baru terpasang.\n\n- UI lama disimpan (nonaktif) di Canvas > " + NAMA_LAMA + "\n- Isi kredit: " + FILE_KREDIT +
            "\n\nTekan Ctrl+S untuk menyimpan scene menu.", "OK");
    }

    // ================================================================== pembantu UI
    static RectTransform Buat(string nama, Transform induk)
    {
        var g = new GameObject(nama, typeof(RectTransform));
        g.layer = LayerMask.NameToLayer("UI") >= 0 ? LayerMask.NameToLayer("UI") : 5;
        g.transform.SetParent(induk, false);
        return (RectTransform)g.transform;
    }

    static void Penuh(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0.5f); }

    static void Tempel(RectTransform r, Vector2 jangkar, Vector2 posisi, Vector2 ukuran, Vector2? pivot = null)
    {
        r.anchorMin = r.anchorMax = jangkar;
        r.pivot = pivot ?? new Vector2(0, 1);
        r.anchoredPosition = posisi; r.sizeDelta = ukuran;
    }

    static TextMeshProUGUI Teks(string nama, Transform induk, TMP_FontAsset font, string isi, float ukuran, Color warna, TextAlignmentOptions rata, FontStyles gaya)
    {
        var r = Buat(nama, induk);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (font) t.font = font;
        t.text = isi; t.fontSize = ukuran; t.color = warna; t.alignment = rata; t.fontStyle = gaya;
        t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    static Button TombolMenu(string nama, Transform induk, TMP_FontAsset font, string label, Vector2 posisi, UnityAction aksi)
    {
        var r = Buat(nama, induk); Tempel(r, new Vector2(0, 1), posisi, new Vector2(560, 76));
        var hit = r.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0.001f);
        var b = r.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(b.onClick, aksi);
        var pen = Buat("Penanda", r);
        pen.anchorMin = pen.anchorMax = new Vector2(0, 0.5f); pen.pivot = new Vector2(0, 0.5f);
        pen.anchoredPosition = new Vector2(0, 0); pen.sizeDelta = new Vector2(0, 4);
        pen.gameObject.AddComponent<Image>().color = MERAH;
        var t = Teks("Label", r, font, label, 46, PUTIH, TextAlignmentOptions.Left, FontStyles.Bold);
        t.characterSpacing = 8f;
        var tr = t.rectTransform; tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0, 0.5f);
        tr.offsetMin = new Vector2(0, 0); tr.offsetMax = new Vector2(0, 0); tr.anchoredPosition = new Vector2(0, 0);
        var ef = r.gameObject.AddComponent<MenuTombolEfek>();
        ef.label = t; ef.penanda = pen; ef.warnaNormal = PUTIH; ef.warnaSorot = MERAH; ef.geser = 64f; ef.lebarPenanda = 46f;
        return b;
    }

    static RectTransform PanelLayar(string nama, Transform induk, TMP_FontAsset font, string judul, Vector2 ukuran, out RectTransform kartu)
    {
        var p = Buat(nama, induk); Penuh(p);
        var bg = p.gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, 0.78f);      // menutup & menahan klik ke menu di belakang
        kartu = Buat("Kartu", p); Tempel(kartu, new Vector2(0.5f, 0.5f), Vector2.zero, ukuran, new Vector2(0.5f, 0.5f));
        kartu.gameObject.AddComponent<Image>().color = KARTU;
        var atas = Buat("Garis_Atas", kartu);
        atas.anchorMin = new Vector2(0, 1); atas.anchorMax = new Vector2(1, 1); atas.pivot = new Vector2(0.5f, 1); atas.sizeDelta = new Vector2(0, 5); atas.anchoredPosition = Vector2.zero;
        atas.gameObject.AddComponent<Image>().color = MERAH;
        var j = Teks("Judul", kartu, font, judul, 56, MERAH, TextAlignmentOptions.Center, FontStyles.Bold);
        j.characterSpacing = 10f;
        Tempel(j.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(ukuran.x - 80, 80), new Vector2(0.5f, 0.5f));
        return p;
    }

    static Slider BarisSlider(Transform kartu, TMP_FontAsset font, string label, Vector2 posisi, float min, float max, bool persen)
    {
        var baris = Buat("Baris_" + label, kartu); Tempel(baris, new Vector2(0.5f, 0.5f), posisi, new Vector2(820, 100), new Vector2(0.5f, 0.5f));
        var t = Teks("Label", baris, font, label.ToUpperInvariant(), 26, ABU, TextAlignmentOptions.Left, FontStyles.Bold);
        t.characterSpacing = 4f;
        Tempel(t.rectTransform, new Vector2(0, 1), new Vector2(0, 0), new Vector2(600, 40));
        var nilai = Teks("Nilai", baris, font, "", 26, PUTIH, TextAlignmentOptions.Right, FontStyles.Bold);
        Tempel(nilai.rectTransform, new Vector2(1, 1), new Vector2(0, 0), new Vector2(200, 40), new Vector2(1, 1));

        var sGo = DefaultControls.CreateSlider(new DefaultControls.Resources());
        sGo.name = "Slider";
        sGo.layer = baris.gameObject.layer;
        foreach (Transform c in sGo.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = baris.gameObject.layer;
        var sr = (RectTransform)sGo.transform; sr.SetParent(baris, false);
        sr.anchorMin = new Vector2(0, 0); sr.anchorMax = new Vector2(1, 0); sr.pivot = new Vector2(0.5f, 0);
        sr.anchoredPosition = new Vector2(0, 12); sr.sizeDelta = new Vector2(0, 26);
        var s = sGo.GetComponent<Slider>();
        s.minValue = min; s.maxValue = max; s.value = persen ? 1f : 2f;
        // gaya: jalur gelap, isi merah, pegangan putih
        var bg = sGo.transform.Find("Background")?.GetComponent<Image>(); if (bg) { bg.sprite = null; bg.color = new Color(0.18f, 0.18f, 0.2f, 1f); var rb = bg.rectTransform; rb.anchorMin = new Vector2(0, 0.35f); rb.anchorMax = new Vector2(1, 0.65f); }
        var fillArea = sGo.transform.Find("Fill Area") as RectTransform; if (fillArea) { fillArea.anchorMin = new Vector2(0, 0.35f); fillArea.anchorMax = new Vector2(1, 0.65f); }
        var fill = sGo.transform.Find("Fill Area/Fill")?.GetComponent<Image>(); if (fill) { fill.sprite = null; fill.color = MERAH; }
        var handle = sGo.transform.Find("Handle Slide Area/Handle")?.GetComponent<Image>(); if (handle) { handle.color = new Color(0.95f, 0.95f, 0.96f, 1f); handle.rectTransform.sizeDelta = new Vector2(26, 0); }
        var ns = baris.gameObject.AddComponent<NilaiSlider>(); ns.slider = s; ns.teks = nilai; ns.persen = persen;
        return s;
    }

    /// Baris slider "Kecerahan" + tombol mode GELAP / NORMAL / TERANG (dipakai juga oleh menu jeda).
    public static void BarisKecerahan(Transform kartu, TMP_FontAsset font, Vector2 posisi)
    {
        var s = BarisSlider(kartu, font, "Kecerahan", posisi, 0f, 1f, true);
        var baris = s.transform.parent;
        var ns = baris.GetComponent<NilaiSlider>(); var teks = ns ? ns.teks : null;
        if (ns) Object.DestroyImmediate(ns);
        var sk = s.gameObject.AddComponent<SliderKecerahan>(); sk.teksMode = teks;
        s.value = Kecerahan.NORMAL;
        var mode = new[] { ("GELAP", Kecerahan.GELAP), ("NORMAL", Kecerahan.NORMAL), ("TERANG", Kecerahan.TERANG) };
        for (int i = 0; i < mode.Length; i++)
        {
            var r = Buat("Mode_" + mode[i].Item1, kartu);
            Tempel(r, new Vector2(0.5f, 0.5f), posisi + new Vector2((i - 1) * 270f, -100f), new Vector2(240, 54), new Vector2(0.5f, 0.5f));
            var img = r.gameObject.AddComponent<Image>(); img.color = new Color(0.12f, 0.12f, 0.13f, 1f);
            var b = r.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.55f, 0.5f); cb.pressedColor = new Color(0.8f, 0.3f, 0.25f); cb.selectedColor = Color.white; b.colors = cb;
            b.targetGraphic = img;
            var g = Buat("Garis", r);
            g.anchorMin = new Vector2(0, 0); g.anchorMax = new Vector2(1, 0); g.pivot = new Vector2(0.5f, 0); g.sizeDelta = new Vector2(0, 3); g.anchoredPosition = Vector2.zero;
            var gi = g.gameObject.AddComponent<Image>(); gi.color = MERAH;
            var t = Teks("Label", r, font, mode[i].Item1, 24, PUTIH, TextAlignmentOptions.Center, FontStyles.Bold);
            t.characterSpacing = 6f; Penuh(t.rectTransform);
            var tm = r.gameObject.AddComponent<TombolModeKecerahan>(); tm.nilai = mode[i].Item2; tm.penanda = gi;
        }
    }

    static void TombolKecil(string nama, Transform kartu, TMP_FontAsset font, string label, Vector2 posisi, UnityAction aksi)
    {
        var r = Buat(nama, kartu); Tempel(r, new Vector2(0.5f, 0), posisi, new Vector2(300, 64), new Vector2(0.5f, 0.5f));
        var img = r.gameObject.AddComponent<Image>(); img.color = new Color(0.12f, 0.12f, 0.13f, 1f);
        var b = r.gameObject.AddComponent<Button>();
        var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.55f, 0.5f); cb.pressedColor = new Color(0.8f, 0.3f, 0.25f); cb.selectedColor = Color.white; b.colors = cb;
        b.targetGraphic = img;
        UnityEventTools.AddPersistentListener(b.onClick, aksi);
        var garis = Buat("Garis", r);
        garis.anchorMin = new Vector2(0, 0); garis.anchorMax = new Vector2(1, 0); garis.pivot = new Vector2(0.5f, 0); garis.sizeDelta = new Vector2(0, 3); garis.anchoredPosition = Vector2.zero;
        garis.gameObject.AddComponent<Image>().color = MERAH;
        var t = Teks("Label", r, font, label, 28, PUTIH, TextAlignmentOptions.Center, FontStyles.Bold);
        t.characterSpacing = 6f; Penuh(t.rectTransform);
    }

    // ================================================================== aset pendukung
    static string BacaKredit()
    {
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(FILE_KREDIT);
        return ta ? ta.text : "<size=40>THE LAB NIGHTMARE</size>\n\nBrian Frisco Simanjuntak\nInformatika - 11241019";
    }

    static Material MaterialJudul(TMP_FontAsset font)
    {
        string path = FOLDER + "/Judul_Glow.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m && font && font.material)
        {
            m = new Material(font.material) { name = "Judul_Glow" };
            AssetDatabase.CreateAsset(m, path);
        }
        if (!m) return font ? font.material : null;
        m.EnableKeyword("UNDERLAY_ON");
        if (m.HasProperty("_UnderlayColor")) m.SetColor("_UnderlayColor", new Color(0.75f, 0f, 0f, 0.55f));
        if (m.HasProperty("_UnderlayDilate")) m.SetFloat("_UnderlayDilate", 0.35f);
        if (m.HasProperty("_UnderlaySoftness")) m.SetFloat("_UnderlaySoftness", 0.9f);
        if (m.HasProperty("_UnderlayOffsetX")) m.SetFloat("_UnderlayOffsetX", 0f);
        if (m.HasProperty("_UnderlayOffsetY")) m.SetFloat("_UnderlayOffsetY", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D TeksturVinyet()
    {
        string path = FOLDER + "/Vinyet.png";
        if (!File.Exists(path))
        {
            const int N = 256; var tx = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N - 0.5f, dy = (y + 0.5f) / N - 0.5f;
                float d = Mathf.Sqrt(dx * dx * 1.2f + dy * dy) / 0.62f;
                float a = Mathf.Clamp01(Mathf.SmoothStep(0.45f, 1.05f, d)) * 0.92f;
                tx.SetPixel(x, y, new Color(0, 0, 0, a));
            }
            File.WriteAllBytes(path, tx.EncodeToPNG()); Object.DestroyImmediate(tx);
            AssetDatabase.ImportAsset(path);
            AturTekstur(path);
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D TeksturGradasi()
    {
        string path = FOLDER + "/Gradasi_Kiri.png";
        if (!File.Exists(path))
        {
            const int W = 256; var tx = new Texture2D(W, 4, TextureFormat.RGBA32, false);
            for (int x = 0; x < W; x++)
            {
                float a = Mathf.Pow(1f - x / (W - 1f), 1.6f) * 0.85f;
                for (int y = 0; y < 4; y++) tx.SetPixel(x, y, new Color(0, 0, 0, a));
            }
            File.WriteAllBytes(path, tx.EncodeToPNG()); Object.DestroyImmediate(tx);
            AssetDatabase.ImportAsset(path);
            AturTekstur(path);
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void AturTekstur(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!imp) return;
        imp.textureType = TextureImporterType.Default;
        imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }
}
