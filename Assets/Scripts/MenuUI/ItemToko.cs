using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Item TOKO (dibeli lewat simulasi pembayaran / Poin Nightmare) dan efeknya di dalam game.
/// Item ini BUKAN fitur Edisi Premium (Edisi Premium tetap hanya dari itch.io).
/// Kepemilikan & status pakai disimpan di PlayerPrefs ("TokoItem_<id>", "TokoPakai_<id>").
public static class ItemToko
{
    public class Info
    {
        public string id, nama, ikon, isi, kategori; public int normal, promo, poin;
        public Info(string id, string ikon, string nama, string isi, string kategori, int normal, int promo, int poin)
        { this.id = id; this.ikon = ikon; this.nama = nama; this.isi = isi; this.kategori = kategori; this.normal = normal; this.promo = promo; this.poin = poin; }
    }

    public const string JIMAT = "jimat", SEPATU = "sepatu", SENTER = "senter", BOTOL = "botol", DETEKTOR = "detektor", WARNA = "warna";

    public static readonly Info[] SEMUA =
    {
        new Info(JIMAT,    "♥", "JIMAT NYAWA CADANGAN", "Sekali tiap permainan: saat darah habis, kamu bangkit lagi dengan 50 darah. Tidak perlu mengulang dari awal!", "Bertahan", 25000, 7000, 1500),
        new Info(DETEKTOR, "◎", "DETEKTOR SATPAM", "Layar menunjukkan arah & jarak satpam terdekat (hingga 25 m). Tidak ada lagi kejutan di tikungan.", "Stealth", 20000, 6000, 1200),
        new Info(SEPATU,   "▲", "SEPATU SENYAP", "Lari hampir tanpa suara: satpam hanya mendengar langkah larimu dari 3 m (biasanya 8 m).", "Stealth", 18000, 5000, 1000),
        new Info(SENTER,   "✦", "SENTER LED SUPER", "Cahaya senter 60% lebih jauh dan 40% lebih terang. Lorong gelap jadi jelas.", "Alat", 15000, 4000, 800),
        new Info(BOTOL,    "▮", "BOTOL MINUM", "Tekan B untuk minum di mana saja: +40 darah, 2 kali tiap permainan. Tidak perlu mencari galon.", "Bertahan", 12000, 3000, 600),
        new Info(WARNA,    "●", "WARNA SENTER", "Ganti warna cahaya senter: Putih, Kuning Hangat, Biru Es, Merah Darah, Hijau Malam.", "Kosmetik", 5000, 0, 0),
    };
    public static readonly string[] BUNDEL = { JIMAT, DETEKTOR, SEPATU, SENTER, BOTOL, WARNA };

    public static Info Cari(string id) { foreach (var i in SEMUA) if (i.id == id) return i; return null; }
    public static bool Punya(string id) => PlayerPrefs.GetInt("TokoItem_" + id, 0) == 1;
    public static bool Dipakai(string id) => Punya(id) && PlayerPrefs.GetInt("TokoPakai_" + id, 1) == 1;
    public static void SetPakai(string id, bool v) { PlayerPrefs.SetInt("TokoPakai_" + id, v ? 1 : 0); PlayerPrefs.Save(); }
    public static void Berikan(string id) { PlayerPrefs.SetInt("TokoItem_" + id, 1); PlayerPrefs.SetInt("TokoPakai_" + id, 1); PlayerPrefs.Save(); }

    public static readonly string[] NAMA_WARNA = { "Putih", "Kuning Hangat", "Biru Es", "Merah Darah", "Hijau Malam" };
    static readonly Color[] WARNA_SENTER = { new Color(1f, 1f, 1f), new Color(1f, 0.86f, 0.62f), new Color(0.65f, 0.85f, 1f), new Color(1f, 0.45f, 0.42f), new Color(0.6f, 1f, 0.65f) };
    public static int PilihanWarna { get => PlayerPrefs.GetInt("TokoWarnaSenter", 1); set { PlayerPrefs.SetInt("TokoWarnaSenter", value); PlayerPrefs.Save(); } }

    // ---- poin
    public static int Poin { get => PlayerPrefs.GetInt("TokoSimulasi_Poin", 0); set { PlayerPrefs.SetInt("TokoSimulasi_Poin", Mathf.Max(0, value)); PlayerPrefs.Save(); } }

    // ---- promo hari ini: satu item diskon tambahan 50%, berganti tiap hari
    public static string PromoHariIni { get { int h = DateTime.Now.DayOfYear + DateTime.Now.Year; return SEMUA[h % 5].id; } }

    // ------------------------------------------------------------------ efek di dalam game
    static bool _jimatTerpakai; static int _sisaBotol;

    /// Dipanggil DarahPemain.Luka saat darah habis. true = pemain diselamatkan Jimat.
    public static bool SelamatkanDariMati(DarahPemain d)
    {
        if (!Dipakai(JIMAT) || _jimatTerpakai || d == null) return false;
        _jimatTerpakai = true;
        d.darah = 50f;
        PesanLayar.Tampilkan("♥ JIMAT NYAWA CADANGAN menyelamatkanmu! Darah kembali 50%. (sekali tiap permainan)", 4f, new Color(1f, 0.85f, 0.3f));
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Daftar()
    {
        SceneManager.sceneLoaded -= Dimuat; SceneManager.sceneLoaded += Dimuat;
        Mulai();
    }
    static void Dimuat(Scene s, LoadSceneMode m) { Mulai(); }
    static void Mulai()
    {
        _jimatTerpakai = false; _sisaBotol = 2;
        if (UnityEngine.Object.FindAnyObjectByType<SenterPonsel>() == null && UnityEngine.Object.FindAnyObjectByType<SatpamAI>() == null) return;  // bukan scene game
        if (UnityEngine.Object.FindAnyObjectByType<EfekItemToko>() != null) return;
        new GameObject("Efek_Item_Toko").AddComponent<EfekItemToko>();
    }

    public static int SisaBotol { get => _sisaBotol; set => _sisaBotol = value; }
    public static Color WarnaSenter => WARNA_SENTER[Mathf.Clamp(PilihanWarna, 0, WARNA_SENTER.Length - 1)];
}

/// Menerapkan efek item toko di scene game (senter, sepatu, botol, detektor) + memberi poin saat ending tercapai.
public class EfekItemToko : MonoBehaviour
{
    readonly HashSet<SenterPonsel> _senterDiubah = new HashSet<SenterPonsel>();
    readonly Dictionary<SatpamAI, float> _radiusAsli = new Dictionary<SatpamAI, float>();
    float _cek; bool _poinDiberikan;
    SatpamAI _terdekat; float _jarak;
    GUIStyle _gaya;

    void Update()
    {
        _cek -= Time.unscaledDeltaTime;
        if (_cek <= 0f) { _cek = 1f; Terapkan(); }

        if (!_poinDiberikan && GameManager.SudahBerakhir)
        {
            _poinDiberikan = true;
            ItemToko.Poin += 300;
            PesanLayar.Tampilkan("+300 Poin Nightmare karena mencapai ending! Tukarkan di TOKO menu utama.", 4f, new Color(1f, 0.85f, 0.3f));
        }

        // botol minum (B)
        if (ItemToko.Dipakai(ItemToko.BOTOL) && Time.timeScale > 0f && !GameManager.SudahBerakhir && Input.GetKeyDown(KeyCode.B))
        {
            var d = DarahPemain.Ini;
            if (d == null) { }
            else if (ItemToko.SisaBotol <= 0) PesanLayar.Tampilkan("Botol minum sudah kosong. Cari galon atau keran.", 2f);
            else if (d.darah >= 99.5f) PesanLayar.Tampilkan("Belum haus. Simpan botolnya untuk nanti.", 2f);
            else { ItemToko.SisaBotol--; d.Pulih(40f, "botol minum (sisa " + ItemToko.SisaBotol + ")"); }
        }

        // detektor satpam
        _terdekat = null; _jarak = 999f;
        if (ItemToko.Dipakai(ItemToko.DETEKTOR) && Camera.main)
        {
            var p = Camera.main.transform.position;
            foreach (var s in _radiusAsli.Keys)
            {
                if (!s || !s.isActiveAndEnabled) continue;
                float j = Vector3.Distance(p, s.transform.position);
                if (j < _jarak) { _jarak = j; _terdekat = s; }
            }
        }
    }

    void Terapkan()
    {
        foreach (var s in FindObjectsByType<SatpamAI>(FindObjectsInactive.Exclude))
        {
            if (s.GetComponent<MonsterNyawa>() != null) continue;          // hanya satpam
            if (!_radiusAsli.ContainsKey(s)) _radiusAsli[s] = s.radiusSuaraLari;
            s.radiusSuaraLari = ItemToko.Dipakai(ItemToko.SEPATU) ? Mathf.Min(3f, _radiusAsli[s]) : _radiusAsli[s];
        }
        foreach (var sp in FindObjectsByType<SenterPonsel>(FindObjectsInactive.Include))
        {
            if (!sp.lampuSenter) continue;
            if (ItemToko.Dipakai(ItemToko.SENTER) && _senterDiubah.Add(sp))
            { sp.lampuSenter.range *= 1.6f; sp.lampuSenter.intensity *= 1.4f; }
            if (ItemToko.Dipakai(ItemToko.WARNA)) sp.lampuSenter.color = ItemToko.WarnaSenter;
        }
    }

    void OnGUI()
    {
        if (GameManager.SudahBerakhir || Time.timeScale == 0f) return;
        if (_gaya == null) { _gaya = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.022f), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; }
        float w = Screen.width, h = Screen.height;

        if (ItemToko.Dipakai(ItemToko.DETEKTOR))
        {
            string t; Color c;
            if (_terdekat != null && _jarak <= 25f && Camera.main)
            {
                var arah = _terdekat.transform.position - Camera.main.transform.position; arah.y = 0;
                var maju = Camera.main.transform.forward; maju.y = 0;
                float sudut = Vector3.SignedAngle(maju, arah, Vector3.up);
                string panah = Mathf.Abs(sudut) < 30 ? "▲ depan" : Mathf.Abs(sudut) > 150 ? "▼ belakang" : sudut > 0 ? "▶ kanan" : "◀ kiri";
                t = "◎ SATPAM " + Mathf.RoundToInt(_jarak) + " m  " + panah;
                c = _jarak < 10f ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.8f, 0.3f);
            }
            else { t = "◎ Detektor: aman, tidak ada satpam dalam 25 m"; c = new Color(0.5f, 0.95f, 0.6f); }
            Kotak(new Rect(w / 2 - w * 0.17f, h * 0.06f, w * 0.34f, h * 0.045f), t, c);
        }
        if (ItemToko.Dipakai(ItemToko.BOTOL))
            Kotak(new Rect(w * 0.015f, h * 0.80f, w * 0.17f, h * 0.04f), "▮ Botol Minum [B] x" + ItemToko.SisaBotol, new Color(0.5f, 0.85f, 1f));
    }

    void Kotak(Rect r, string t, Color c)
    {
        var lama = GUI.color; GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = lama;
        _gaya.normal.textColor = c; GUI.Label(r, t, _gaya);
    }
}
