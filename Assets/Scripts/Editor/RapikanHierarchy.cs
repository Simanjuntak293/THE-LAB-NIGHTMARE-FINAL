using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Merapikan Hierarchy supaya objek mudah dicari (mis. oleh dosen penguji):
/// semua objek di akar (root) scene dikelompokkan ke grup bernomor seperti folder,
/// dan setiap grup punya komponen PenjelasanObjek yang bisa dibaca di Inspector.
///
/// Aman:
///  - hanya memindahkan objek AKAR scene ke dalam grup; isi objek & anak-anaknya tidak disentuh;
///  - grup berada di (0,0,0) tanpa rotasi & skala 1, jadi posisi dunia semua objek tetap sama;
///  - tidak ada objek yang diganti nama atau dihapus;
///  - sebelum merapikan, file scene dicadangkan ke folder <project>/Cadangan_Scene;
///  - bisa di-Undo (Ctrl+Z) dan bisa dibongkar lagi lewat menu "Bongkar Grup".
public static class RapikanHierarchy
{
    const string MENU = "Tools/The Lab Nightmare/Hierarchy/";
    const string AWALAN = "▸ ";   // awalan nama grup

    // ------------------------------------------------------------------ definisi grup
    class Grup
    {
        public string kunci, judul, isi;
        public Func<GameObject, Konteks, bool> cocok;
        public Grup(string kunci, string judul, string isi, Func<GameObject, Konteks, bool> cocok)
        { this.kunci = kunci; this.judul = judul; this.isi = isi; this.cocok = cocok; }
        public string NamaObjek => AWALAN + kunci + "  " + judul;
    }

    class Konteks
    {
        public Bounds? rumahSakit;
        public Bounds? toilet;
    }

    static bool Awal(GameObject g, params string[] awalan)
    {
        string n = g.name.Trim();
        foreach (var a in awalan) if (n.StartsWith(a, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    static Vector3 Pusat(GameObject g)
    {
        var r = g.GetComponentsInChildren<Renderer>(true);
        if (r.Length == 0) return g.transform.position;
        var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
        return b.center;
    }

    static Bounds? BatasDari(IEnumerable<GameObject> akar, float tambah, params string[] awalan)
    {
        Bounds? hasil = null;
        foreach (var g in akar)
        {
            if (!Awal(g, awalan)) continue;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (hasil == null) hasil = r.bounds;
                else { var b = hasil.Value; b.Encapsulate(r.bounds); hasil = b; }
            }
            if (hasil == null) hasil = new Bounds(g.transform.position, Vector3.one);
        }
        if (hasil == null) return null;
        var bb = hasil.Value; bb.Expand(tambah * 2f); return bb;
    }

    static bool Dalam(Bounds? b, GameObject g) => b.HasValue && b.Value.Contains(Pusat(g));

    static List<Grup> DaftarGrupGame()
    {
        return new List<Grup>
        {
            new Grup("01", "SISTEM GAME",
                "GameManager (menang/kalah, Game Over), PauseManager (menu jeda, tombol Esc), EventSystem (input UI), Crosshair, Spawnpoint.\n" +
                "Script: GameManager.cs, PauseMenu.cs, CrosshairHUD.cs, playerspawner.cs.",
                (g, k) => Awal(g, "GameManager", "PauseManager", "EventSystem", "Crosshair", "Spawnpoint", "MenuManager")),
            new Grup("02", "UI (HUD, MENU JEDA, GAME OVER)",
                "Canvas berisi menu jeda, panel Game Over/Victory, dan HUD bawaan scene.\n" +
                "Catatan: HUD tugas, bar darah, prompt 'Tekan E', keypad, dialog, dan layar ending dibuat otomatis oleh script saat Play " +
                "(TugasHUD.cs, DarahPemain.cs, PromptMudahDibaca.cs, KeypadHUD.cs, DialogManager.cs, EndingMimpi.cs), jadi baru terlihat di Hierarchy saat Play.",
                (g, k) => g.GetComponent<Canvas>() != null),
            new Grup("03", "PEMAIN & KAMERA",
                "Player: gerak (PlayerMovement.cs), interaksi E (interactor.cs), senter F (SenterPonsel.cs), stamina (StaminaDetakJantung.cs), " +
                "mengintip Q/R (PeekLean.cs), tahan napas (HoldBreath.cs), langkah kaki (LangkahPemain.cs).\n" +
                "Darah pemain (DarahPemain.cs) dan APAR yang dipegang (AparPemain.cs) dipasang otomatis saat Play.",
                (g, k) => g.CompareTag("Player") || g.GetComponent<Camera>() != null || Awal(g, "Player", "MainCamera", "MainMenuPos", "SettingsMenuPos", "CreditsMenuPos")),
            new Grup("04", "MUSUH: SATPAM & MONSTER",
                "Satpam (SkelMesh_Bodyguard_03): AI Patrol/Chase/Search di SatpamAI.cs, kaki menapak tanah di SatpamTapakTanah.cs. Waypoint = titik patroli.\n" +
                "Monster_Shepbird: monster Lab Terpadu 2 (SatpamAI.cs + MonsterNyawa.cs + MonsterAnimasi.cs).\n" +
                "Pertarungan_Monster_Lab: memunculkan monster saat jeriken diambil & mengunci lobi (PertarunganMonster.cs).\n" +
                "Satpam di dalam Gedung E & F ada di grup 05 (anak GedungEF_ITK_Horor).",
                (g, k) => !Awal(g, "GedungEF_ITK", "LabTerpadu2") && (Awal(g, "SkelMesh_Bodyguard", "Waypoint", "Monster_", "Pertarungan_Monster") || g.GetComponent<SatpamAI>() != null)),
            new Grup("05", "GEDUNG E & F (LEVEL UTAMA)",
                "GedungEF_ITK_Horor: Gedung E, Gedung F, parkiran, kelas E101 (awal game), keypad kelas, catatan, item cerita (laptop, keycard, kunci motor), " +
                "pintu kaca, loker, motor pemain, lampu kelas.\n" +
                "Buka anak-anaknya untuk melihat per lantai/ruang. Script terkait: ItemCerita.cs, KeypadKelas.cs, NoteInteractable.cs, PintuKacaKartu.cs, HidingLocker.cs, MotorCerita.cs.",
                (g, k) => Awal(g, "GedungEF_ITK")),
            new Grup("06", "LAB TERPADU 2 (AREA AKHIR)",
                "Gedung Lab Terpadu 2: lobi berpintu kaca (Keycard Lab), jeriken bensin, APAR (AparItem.cs), erlenmeyer acak (ErlenmeyerItem.cs, ErlenmeyerAcak.cs), dispenser/keran.",
                (g, k) => Awal(g, "LabTerpadu2")),
            new Grup("07", "KAMAR RUMAH SAKIT (ENDING PLOT TWIST)",
                "Ruangan tempat pemain terbangun setelah Game Over + SPASI. Diatur oleh EndingMimpi.cs (mencari objek 'Bed' di ruangan ini).",
                (g, k) => Awal(g, "Hospital") || Dalam(k.rumahSakit, g)),
            new Grup("08", "LOKER (TEMPAT SEMBUNYI)",
                "Loker tambahan di luar Gedung E & F. Script: HidingLocker.cs (masuk/keluar E) dan PandanganLoker.cs (pandangan hitam bergaris).",
                (g, k) => Awal(g, "loker", "locker")),
            new Grup("09", "TOILET",
                "Toilet, urinal, keran air (minum = tambah darah, lihat DarahPemain.cs), dinding/collider toilet, titik teleport toilet.",
                (g, k) => Awal(g, "toilet", "Urinal", "water", "titik dalam toilet", "titik luar toilet") || Dalam(k.toilet, g)),
            new Grup("10", "KENDARAAN",
                "Mobil parkir (FINAL_MODEL_16) dan motor (SZH2I2). Motor cerita pemain ada di Gedung E & F (MotorCerita.cs).",
                (g, k) => Awal(g, "FINAL_MODEL", "SZH2I2", "Motor", "Mobil")),
            new Grup("11", "ITEM & TITIK ENDING ALTERNATIF",
                "M9+Beretta (ItemSenjataEnding.cs), TitikDuduk (KursiEnding.cs), TitikSopir (MobilEnding.cs).",
                (g, k) => Awal(g, "M9+Beretta", "TitikDuduk", "TitikSopir")),
            new Grup("12", "SUASANA, CAHAYA & VIDEO",
                "Directional Light, Global Volume (post-processing), Suasana_Malam (gelap + lampu jalan saat Play: SuasanaMalamSaatMain.cs), " +
                "Proyektor_Video_Acak (video proyektor kelas: ProyektorVideoAcak.cs). Kecerahan diatur Kecerahan.cs.",
                (g, k) => Awal(g, "Directional Light", "Global Volume", "Suasana_Malam", "Proyektor_Video") || g.GetComponent<Light>() != null || g.GetComponent("Volume") != null),
            new Grup("13", "KAMPUS LUAR & GEDUNG ITK LAIN",
                "GedITK = model gedung ITK di sekitar kampus (Bang Junior), area parkir, tanah (Plane), pagar, titik teleport.",
                (g, k) => Awal(g, "GedITK", "Modern Parking", "Plane", "fence", "TeleportDestination")),
            new Grup("14", "WARUNG / KANTIN",
                "Meja warung, etalase, kulkas, makanan.",
                (g, k) => Awal(g, "22. MEJA", "MEJA KAYU", "Table", "Glass+Display", "SM_Food", "chest-freezer", "322349c2")),
            new Grup("15", "RUANG KELAS AWAL & PROPERTI",
                "Ruang kelas lama di sekitar titik (0,0,0): kursi, meja, papan tulis, proyektor, lampu, AC, pintu kayu, keypad, jam dinding, lantai.",
                (g, k) => Awal(g, "Chair", "Desk", "Wood_Door", "Lounge-Chair", "cgtrader", "Proektor", "011008", "Air01", "Keypad", "White_board", "Clock", "Floor", "door_")),
            new Grup("16", "BLOK, COLLIDER & PENANDA",
                "Objek bantu: Cube (dinding/penghalang/trigger) dan GameObject kosong (penanda posisi). Jangan dihapus walau terlihat tidak penting.",
                (g, k) => Awal(g, "Cube", "GameObject")),
            new Grup("99", "LAIN-LAIN",
                "Objek yang belum masuk grup mana pun.",
                (g, k) => true),
        };
    }

    // ------------------------------------------------------------------ menu
    [MenuItem(MENU + "Rapikan Hierarchy Scene Ini", false, 1)]
    static void Rapikan()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Rapikan Hierarchy", "Keluar dari Play Mode dulu.", "OK"); return; }
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        if (scene.isDirty && !EditorUtility.DisplayDialog("Rapikan Hierarchy",
                "Scene '" + scene.name + "' punya perubahan yang belum disimpan.\nSimpan dulu supaya cadangan berisi versi terbaru?", "Simpan & lanjut", "Batal"))
            return;
        if (scene.isDirty) EditorSceneManager.SaveScene(scene);

        string cadangan = Cadangkan(scene);

        var akar = scene.GetRootGameObjects().Where(g => !AdalahGrup(g)).ToList();
        var kt = new Konteks
        {
            rumahSakit = BatasDari(akar, 3f, "Hospital"),
            toilet = BatasDari(akar, 2f, "toilet", "Urinal"),
        };
        bool sceneMenu = akar.Any(g => g.GetComponentInChildren<MainMenu>(true) != null);
        var daftar = sceneMenu ? DaftarGrupMenu() : DaftarGrupGame();

        int grupUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Rapikan Hierarchy");

        var isi = new Dictionary<Grup, List<GameObject>>();
        foreach (var g in akar)
        {
            var grup = daftar.First(x => x.cocok(g, kt));
            if (!isi.ContainsKey(grup)) isi[grup] = new List<GameObject>();
            isi[grup].Add(g);
        }

        // README paling atas
        var readme = CariAtauBuat(scene, AWALAN + "00  BACA SAYA (PANDUAN DOSEN)", "Panduan proyek The Lab Nightmare", TeksBacaSaya(sceneMenu));
        readme.transform.SetSiblingIndex(0);

        int urutan = 1, dipindah = 0;
        foreach (var grup in daftar)
        {
            if (!isi.TryGetValue(grup, out var anggota) || anggota.Count == 0) continue;
            var induk = CariAtauBuat(scene, grup.NamaObjek, grup.judul, grup.isi + "\n\nIsi grup: " + anggota.Count + " objek.");
            induk.transform.SetSiblingIndex(urutan++);
            foreach (var g in anggota.OrderBy(x => x.transform.GetSiblingIndex()))
            {
                Undo.SetTransformParent(g.transform, induk.transform, "Rapikan Hierarchy");   // posisi dunia tetap
                dipindah++;
            }
        }
        Undo.CollapseUndoOperations(grupUndo);
        EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log("[Rapikan Hierarchy] " + dipindah + " objek dikelompokkan ke " + (urutan - 1) + " grup. Cadangan scene: " + cadangan +
                  "\nTekan Ctrl+S untuk menyimpan, Ctrl+Z untuk membatalkan.");
        EditorUtility.DisplayDialog("Rapikan Hierarchy",
            dipindah + " objek dikelompokkan ke " + (urutan - 1) + " grup.\n\nPosisi objek tidak berubah. Cadangan scene:\n" + cadangan +
            "\n\nCek dengan Play sebentar, lalu simpan (Ctrl+S). Batalkan dengan Ctrl+Z atau menu 'Bongkar Grup'.", "OK");
    }

    [MenuItem(MENU + "Bongkar Grup (kembalikan ke akar)", false, 2)]
    static void Bongkar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetActiveScene();
        int grupUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Bongkar Grup Hierarchy");
        int n = 0, ng = 0;
        foreach (var g in scene.GetRootGameObjects().Where(AdalahGrup).ToList())
        {
            int idx = g.transform.GetSiblingIndex();
            foreach (var anak in g.transform.Cast<Transform>().ToList())
            {
                Undo.SetTransformParent(anak, null, "Bongkar Grup");
                anak.SetSiblingIndex(++idx);
                n++;
            }
            Undo.DestroyObjectImmediate(g); ng++;
        }
        Undo.CollapseUndoOperations(grupUndo);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[Rapikan Hierarchy] " + ng + " grup dibongkar, " + n + " objek dikembalikan ke akar scene.");
    }

    // ------------------------------------------------------------------ bantuan
    static bool AdalahGrup(GameObject g)
    {
        var p = g.GetComponent<PenjelasanObjek>();
        return p != null && p.adalahGrup;
    }

    static GameObject CariAtauBuat(Scene scene, string nama, string judul, string isi)
    {
        var g = scene.GetRootGameObjects().FirstOrDefault(x => x.name == nama && AdalahGrup(x));
        if (g == null)
        {
            g = new GameObject(nama);
            SceneManager.MoveGameObjectToScene(g, scene);
            Undo.RegisterCreatedObjectUndo(g, "Buat grup");
        }
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        g.transform.localScale = Vector3.one;
        g.isStatic = false;
        var p = g.GetComponent<PenjelasanObjek>();
        if (p == null) p = Undo.AddComponent<PenjelasanObjek>(g);
        Undo.RecordObject(p, "Isi penjelasan");
        p.judul = judul; p.isi = isi + "\n\n(Grup ini hanya wadah. Jangan geser/putar/skala objek grup.)"; p.adalahGrup = true;
        try
        {
            var ikon = EditorGUIUtility.IconContent("Folder Icon").image as Texture2D;
            if (ikon) EditorGUIUtility.SetIconForObject(g, ikon);
        }
        catch { }
        return g;
    }

    static string Cadangkan(Scene scene)
    {
        try
        {
            string proyek = Path.GetDirectoryName(Application.dataPath);
            string folder = Path.Combine(proyek, "Cadangan_Scene");
            Directory.CreateDirectory(folder);
            string tujuan = Path.Combine(folder, scene.name + "_sebelum_rapikan_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity");
            File.Copy(Path.Combine(proyek, scene.path), tujuan, false);
            return tujuan;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Rapikan Hierarchy] Cadangan gagal dibuat: " + e.Message);
            return "(gagal dibuat: " + e.Message + ")";
        }
    }

    static List<Grup> DaftarGrupMenu()
    {
        return new List<Grup>
        {
            new Grup("01", "UI MAIN MENU",
                "Canvas: tombol MULAI, PENGATURAN, KREDIT, KELUAR, panel Pengaturan (Volume, Sensitivitas, Kecerahan) dan panel Kredit.\n" +
                "MenuManager: script MainMenu.cs. Tampilan dibuat oleh Tools > The Lab Nightmare > Perbagus Menu Utama (PasangMenuUtama.cs). " +
                "Teks kredit: Assets/UI/Menu/Kredit.txt.",
                (g, k) => g.GetComponent<Canvas>() != null || Awal(g, "EventSystem", "MenuManager") || g.GetComponentInChildren<MainMenu>(true) != null),
            new Grup("02", "KAMERA MENU & POSISI KAMERA",
                "Kamera menu dan titik posisi kamera untuk Main Menu, Pengaturan, dan Kredit.",
                (g, k) => g.GetComponent<Camera>() != null || Awal(g, "Menu", "MainMenuPos", "SettingsMenuPos", "CreditsMenuPos")),
            new Grup("03", "CAHAYA",
                "Directional Light scene menu.",
                (g, k) => g.GetComponent<Light>() != null),
            new Grup("99", "LAIN-LAIN", "Objek lain di scene menu.", (g, k) => true),
        };
    }

    static string TeksBacaSaya(bool sceneMenu)
    {
        return
"THE LAB NIGHTMARE - Brian Frisco Simanjuntak (11241019), Informatika ITK\n" +
"Unity 6 (6000.6.6f1, URP). Scene: Assets/Scenes/menu.unity (Main Menu) dan Assets/Scenes/game.unity (permainan).\n\n" +
"CARA MENCARI OBJEK\n" +
"- Hierarchy sudah dikelompokkan ke grup bernomor (awalan ▸). Klik grup untuk membaca penjelasannya di Inspector.\n" +
"- Menu Tools > The Lab Nightmare > Navigator Proyek: tombol untuk langsung memilih Player, Satpam, Monster, Loker, Item, Keypad, APAR, dll., " +
"dan untuk membuka script setiap fitur.\n" +
"- Kotak pencarian Hierarchy: ketik nama (mis. 'Satpam', 'Keypad') atau 't:SatpamAI' untuk mencari berdasarkan script.\n\n" +
"OBJEK YANG BARU MUNCUL SAAT PLAY (dibuat script, tidak tersimpan di scene)\n" +
"- HUD tugas (TugasHUD), bar darah (DarahPemain), prompt 'Tekan E' (PromptMudahDibaca), HUD keypad (KeypadHUD), dialog (DialogManager),\n" +
"  layar ending & tombol Main Lagi (TombolMainLagi, EndingMimpi), pandangan loker (PandanganLoker), kecerahan (Kecerahan), lencana premium (EdisiPremium).\n" +
"  Saat Play, sebagian ada di bagian 'DontDestroyOnLoad' di Hierarchy.\n\n" +
"FITUR -> SCRIPT (Assets/Scripts)\n" +
"- Gerak pemain: Assets/PlayerMovement.cs | Interaksi E: interactor.cs | Senter: SenterPonsel.cs | Stamina: StaminaDetakJantung.cs\n" +
"- Item cerita & keycard: ItemCerita.cs, KeycardItem.cs | Pintu kaca: PintuKacaKartu.cs | Keypad: KeypadKelas.cs, KeypadHUD.cs | Catatan: NoteInteractable.cs\n" +
"- Loker: HidingLocker.cs, PandanganLoker.cs, HoldBreath.cs | Satpam: SatpamAI.cs, SatpamTapakTanah.cs\n" +
"- Darah, jatuh, minum: DarahPemain.cs | APAR & erlenmeyer: AparItem.cs, AparPemain.cs, ErlenmeyerItem.cs\n" +
"- Monster: PertarunganMonster.cs, MonsterNyawa.cs, MonsterAnimasi.cs | Motor & bensin: MotorCerita.cs\n" +
"- Game Over / Victory: GameManager.cs | Ending Plot Twist: EndingMimpi.cs | Ending alternatif: KursiEnding.cs, MobilEnding.cs, ItemSenjataEnding.cs\n" +
"- Menu utama: MainMenu.cs | Menu jeda: PauseMenu.cs | Kecerahan: MenuUI/Kecerahan.cs | Edisi Premium: EdisiPremium.cs\n" +
"- Alat editor (Tools > The Lab Nightmare): Assets/Scripts/Editor/*.cs\n\n" +
(sceneMenu ? "Scene ini adalah MAIN MENU. Tekan Play untuk mencoba menu, lalu MULAI untuk masuk ke game.\n"
           : "Scene ini adalah GAME. Untuk mencoba dari awal, buka scene menu lalu Play, atau Play langsung dari scene ini.\n");
    }
}
