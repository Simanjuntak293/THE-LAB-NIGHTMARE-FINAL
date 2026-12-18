using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using GedungE;

/// Darah pemain (0-100).
/// - Berkurang saat JATUH dari tempat tinggi (makin tinggi makin parah; jatuh dari lantai 3 = tewas)
///   dan saat DITANGKAP satpam / monster (satpam lalu tertahan sebentar, pemain kebal beberapa detik untuk kabur).
/// - Darah habis = Game Over.
/// - SEKARAT (di bawah 25%): jalan melambat, tidak bisa lari, layar berdenyut merah.
///   Pulihkan dengan MINUM dari galon (dispenser) atau keran air di Gedung E & F (tekan E pada keran/galon).
/// Dibuat otomatis saat scene game dimuat (objek bertag Player).
public class DarahPemain : MonoBehaviour
{
    public const float MAKS = 100f;
    [Header("Darah")]
    public float darah = MAKS;
    [Range(0f, 1f)] public float batasSekarat = 0.25f;

    [Header("Ditangkap")]
    public float lukaSatpam = 35f;
    public float lukaMonster = 50f;
    [Tooltip("Pemain kebal sesaat setelah tertangkap (detik)")] public float lamaKebal = 3.5f;
    [Tooltip("Satpam/monster tertahan sesaat setelah menangkap (detik)")] public float lamaTahanPenangkap = 2.5f;

    [Header("Jatuh")]
    [Tooltip("Jatuh lebih rendah dari ini (m) tidak melukai")] public float jatuhAman = 3.5f;
    [Tooltip("Luka per meter di atas batas aman")] public float lukaPerMeter = 22f;

    [Header("Minum")]
    public float pulihGalon = 50f;
    public float pulihKeran = 35f;
    public float jarakMinum = 3.5f;

    static DarahPemain _ini;
    public static DarahPemain Ini { get { return _ini; } }
    public bool Sekarat { get { return darah > 0f && darah < MAKS * batasSekarat; } }

    Transform _pemain; CharacterController _cc;
    float _yTertinggi; bool _diUdara; Vector3 _posLalu; bool _adaPosLalu;
    float _kebalHingga, _kilasMerah, _pesanSekarat;
    Component _gerak; FieldInfo _fJalan, _fLari, _fJongkok; float _jalanAsli, _lariAsli, _jongkokAsli; bool _dilambatkan;
    readonly List<ItemInteraktif> _keran = new List<ItemInteraktif>();
    readonly Dictionary<ItemInteraktif, bool> _statusKeran = new Dictionary<ItemInteraktif, bool>();
    float _cariKeranLagi;
    GUIStyle _gaya;

    // ---------------------------------------------------------------- pemasangan otomatis
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Daftar()
    {
        SceneManager.sceneLoaded -= SaatDimuat;
        SceneManager.sceneLoaded += SaatDimuat;
    }

    static void SaatDimuat(Scene s, LoadSceneMode m) { if (m == LoadSceneMode.Single) Pastikan(); }

    // cadangan: pasti dibuat juga setelah scene pertama dimuat (Play langsung dari scene game)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void SetelahSceneDimuat() { Pastikan(); }

    /// Selalu ada satu DarahPemain per scene. Di scene tanpa pemain (menu) ia diam saja dan tidak menggambar apa pun.
    public static DarahPemain Pastikan()
    {
        if (_ini == null)
        {
            _ini = new GameObject("DarahPemain").AddComponent<DarahPemain>();
            Debug.Log("[Darah] Sistem darah pemain aktif di scene " + SceneManager.GetActiveScene().name);
        }
        return _ini;
    }

    void Awake() { _ini = this; }
    void OnDestroy() { if (_ini == this) _ini = null; KembalikanKecepatan(); }

    // ---------------------------------------------------------------- ditangkap satpam / monster
    /// Dipanggil SatpamAI saat menangkap pemain. true = sudah ditangani (pemain masih hidup), false = game over.
    public static bool Tertangkap(SatpamAI penangkap)
    {
        var d = Pastikan();
        if (GameManager.SudahBerakhir) return true;
        if (Time.time < d._kebalHingga) return true;              // baru saja terluka: kebal sebentar
        bool monster = penangkap && (penangkap.GetComponent<MonsterNyawa>() != null || penangkap.GetComponent<MonsterAnimasi>() != null);
        float luka = monster ? d.lukaMonster : d.lukaSatpam;
        if (penangkap) penangkap.TahanSebentar(d.lamaTahanPenangkap);
        if (!monster && EdisiPremium.KebalSatpam)
        {
            PesanLayar.Tampilkan("Satpam tidak bisa melukaimu (Edisi Premium). Cepat kabur!", 2.5f, new Color(1f, 0.78f, 0.25f));
            d._kebalHingga = Time.time + d.lamaKebal;
            return true;
        }
        d.Luka(luka, monster ? "Monster mencakarmu!" : "Satpam menangkapmu! Cepat lepaskan diri dan kabur!");
        d._kebalHingga = Time.time + d.lamaKebal;
        return d.darah > 0f;
    }

    public void Luka(float jumlah, string pesan)
    {
        if (jumlah <= 0f || darah <= 0f) return;
        darah = Mathf.Max(0f, darah - jumlah);
        _kilasMerah = 1f;
        if (darah <= 0f && ItemToko.SelamatkanDariMati(this)) return;   // item TOKO: Jimat Nyawa Cadangan
        if (darah <= 0f)
        {
            PesanLayar.Tampilkan(pesan + " Darahmu habis...", 3f, new Color(1f, 0.35f, 0.3f));
            if (GameManager.Instance != null) GameManager.Instance.TriggerGameOver();
            EndingMimpi.SiapkanSetelahGameOver();        // GAME OVER dulu, lalu SPASI -> ending plot twist (hanya mimpi)
            return;
        }
        PesanLayar.Tampilkan(pesan + "  (Darah " + Mathf.CeilToInt(darah) + "%)", 2.8f, new Color(1f, 0.45f, 0.4f));
        if (Sekarat) { _pesanSekarat = 0f; }
    }

    public void Pulih(float jumlah, string sumber)
    {
        if (darah >= MAKS - 0.5f) { PesanLayar.Tampilkan("Belum haus. Darahmu masih penuh.", 2f); return; }
        darah = Mathf.Min(MAKS, darah + jumlah);
        PesanLayar.Tampilkan("Glek... glek... segar! Minum air dari " + sumber + ". Darah " + Mathf.CeilToInt(darah) + "%", 3f, new Color(0.45f, 0.85f, 1f));
    }

    // ---------------------------------------------------------------- tiap frame
    void Update()
    {
        if (_pemain == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p == null) return;
            _pemain = p.transform; _cc = p.GetComponent<CharacterController>();
            SiapkanKecepatan(p);
            _adaPosLalu = false;
        }
        if (GameManager.SudahBerakhir) { KembalikanKecepatan(); return; }

        CekJatuh();
        CekMinum();

        // sekarat: lambat + peringatan berkala
        if (Sekarat) { Lambatkan(); if (Time.time >= _pesanSekarat) { _pesanSekarat = Time.time + 12f; PesanLayar.Tampilkan("Aku sekarat... harus minum air dari galon atau keran!", 3.5f, new Color(1f, 0.4f, 0.35f)); } }
        else KembalikanKecepatan();
        _kilasMerah = Mathf.MoveTowards(_kilasMerah, 0f, Time.deltaTime * 1.5f);
    }

    void CekJatuh()
    {
        if (!_pemain.gameObject.activeInHierarchy) { _adaPosLalu = false; _diUdara = false; return; }   // di dalam loker
        Vector3 pos = _pemain.position;
        // teleport / pindah paksa (pintu teleport, keluar loker): jangan dihitung jatuh
        if (_adaPosLalu && (pos - _posLalu).sqrMagnitude > 2.5f * 2.5f) { _diUdara = false; }
        _posLalu = pos; _adaPosLalu = true;
        bool menapak = _cc != null ? _cc.isGrounded : true;
        if (!menapak)
        {
            if (!_diUdara) { _diUdara = true; _yTertinggi = pos.y; }
            else _yTertinggi = Mathf.Max(_yTertinggi, pos.y);
        }
        else if (_diUdara)
        {
            _diUdara = false;
            float tinggi = _yTertinggi - pos.y;
            if (tinggi > jatuhAman && EdisiPremium.KebalJatuh)
                PesanLayar.Tampilkan("Mendarat dengan selamat (Edisi Premium).", 2f, new Color(1f, 0.78f, 0.25f));
            else if (tinggi > jatuhAman)
            {
                float luka = (tinggi - jatuhAman) * lukaPerMeter;
                Luka(luka, "Aduh! Jatuh dari ketinggian " + tinggi.ToString("0.0") + " m.");
            }
        }
    }

    void CekMinum()
    {
        if (Time.time >= _cariKeranLagi)
        {
            _cariKeranLagi = Time.time + 5f;
            _keran.Clear();
            foreach (var it in Object.FindObjectsByType<ItemInteraktif>(FindObjectsSortMode.None))
                if (it.jenis == ItemInteraktif.Jenis.Keran && it.induk == null) _keran.Add(it);
        }
        foreach (var k in _keran)
        {
            if (!k) continue;
            bool lama; _statusKeran.TryGetValue(k, out lama);
            bool kini = k.aktif;
            _statusKeran[k] = kini;
            if (!kini || lama) continue;                                   // baru saja dinyalakan pemain
            if ((PosisiKeran(k) - _pemain.position).sqrMagnitude > jarakMinum * jarakMinum) continue;
            bool galon = k.label == "dispenser";
            Pulih(galon ? pulihGalon : pulihKeran, galon ? "galon" : "keran");
        }
    }

    /// Posisi nyata keran/galon. Objek dari model OBJ titik pusatnya di pangkal model (bukan di keran),
    /// jadi dipakai pusat collider / renderer-nya.
    static Vector3 PosisiKeran(ItemInteraktif k)
    {
        var c = k.GetComponentInChildren<Collider>();
        if (c) return c.bounds.center;
        var r = k.GetComponentInChildren<Renderer>();
        if (r) return r.bounds.center;
        return k.transform.position;
    }

    // ---------------------------------------------------------------- kecepatan (playerMovement milik game, lewat refleksi)
    void SiapkanKecepatan(GameObject p)
    {
        foreach (var c in p.GetComponents<Component>())
        {
            if (c == null || c.GetType().Name != "playerMovement") continue;
            _gerak = c; var t = c.GetType(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            _fJalan = t.GetField("walkSpeed", bf); _fLari = t.GetField("runSpeed", bf); _fJongkok = t.GetField("crouchSpeed", bf);
        }
    }

    void Lambatkan()
    {
        if (_dilambatkan || _gerak == null || _fJalan == null || _fLari == null) return;
        _jalanAsli = (float)_fJalan.GetValue(_gerak); _lariAsli = (float)_fLari.GetValue(_gerak);
        _jongkokAsli = _fJongkok != null ? (float)_fJongkok.GetValue(_gerak) : 0f;
        float lambat = _jalanAsli * 0.55f;
        _fJalan.SetValue(_gerak, lambat); _fLari.SetValue(_gerak, lambat);          // tidak bisa lari
        if (_fJongkok != null) _fJongkok.SetValue(_gerak, Mathf.Min(_jongkokAsli, lambat));
        _dilambatkan = true;
    }

    void KembalikanKecepatan()
    {
        if (!_dilambatkan || _gerak == null) return;
        _fJalan.SetValue(_gerak, _jalanAsli); _fLari.SetValue(_gerak, _lariAsli);
        if (_fJongkok != null) _fJongkok.SetValue(_gerak, _jongkokAsli);
        _dilambatkan = false;
    }

    // ---------------------------------------------------------------- tampilan
    void OnGUI()
    {
        if (_pemain == null || GameManager.SudahBerakhir || Time.timeScale <= 0f || NoteInteractable.SedangMembaca || KeypadHUD.SedangTerbuka) return;
        float W = Screen.width, H = Screen.height;

        // layar merah: berdenyut saat sekarat, berkilas saat terluka
        float alfa = _kilasMerah * 0.45f;
        if (Sekarat) alfa = Mathf.Max(alfa, 0.18f + 0.14f * Mathf.Sin(Time.unscaledTime * 4.2f));
        if (alfa > 0.01f)
        {
            GUI.color = new Color(0.6f, 0f, 0f, alfa);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
        }

        // bar darah (kiri bawah, di atas bar stamina)
        if (_gaya == null) _gaya = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        int fs = Mathf.Max(12, (int)(H / 50f)); _gaya.fontSize = fs;
        float w = W * 0.14f, h = Mathf.Max(6f, H * 0.012f), x = W * 0.07f, y = H * 0.86f;
        GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, h + 4), Texture2D.whiteTexture);
        float k = darah / MAKS;
        GUI.color = Sekarat ? new Color(1f, 0.15f, 0.1f, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.2f))) : new Color(0.85f, 0.12f, 0.1f, 0.95f);
        GUI.DrawTexture(new Rect(x, y, w * k, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
        _gaya.normal.textColor = Sekarat ? new Color(1f, 0.45f, 0.4f) : Color.white;
        GUI.Label(new Rect(x, y - fs * 1.5f, w * 2f, fs * 1.4f), Sekarat ? "DARAH " + Mathf.CeilToInt(darah) + "%  -  SEKARAT! Minum di galon / keran" : "DARAH " + Mathf.CeilToInt(darah) + "%", _gaya);
    }
}
