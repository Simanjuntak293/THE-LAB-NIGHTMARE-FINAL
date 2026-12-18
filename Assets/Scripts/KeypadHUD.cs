using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// Tampilan keypad di layar (HUD) untuk mengetik kode pintu kelas.
/// Dibuka oleh KeypadKelas (tekan E di keypad). Tata letaknya meniru model keypad: layar, 1-9, CLEAR, 0, ENTER.
/// - Klik tombol dengan mouse, atau ketik angka di keyboard (0-9 / numpad).
/// - Enter = cek kode, Backspace = hapus satu angka, Esc / E = tutup.
/// - Kalau sudah punya Keycard: tombol TEMPEL KEYCARD (atau tekan K) langsung membuka kunci.
/// Selama keypad terbuka, Player diam (tidak bisa jalan / melihat sekitar), satpam tetap berpatroli.
public class KeypadHUD : MonoBehaviour
{
    static KeypadHUD _ini;
    public static bool SedangTerbuka { get { return _ini != null && _ini._keypad != null; } }
    /// true selama keypad terbuka atau baru ditutup di frame ini (supaya Esc tidak membuka menu pause)
    public static bool MenahanEsc { get { return SedangTerbuka || (_ini != null && _ini._frameTutup >= Time.frameCount - 1); } }

    KeypadKelas _keypad;
    string _ketik = "";
    int _frameTutup = -10, _frameBuka = -10;
    float _pesanHingga;
    GameObject _kanvas, _tombolKeycard;
    TMP_Text _layar, _judul, _info;
    Image _latarLayar;
    readonly List<Behaviour> _dimatikan = new List<Behaviour>();
    CursorLockMode _kursorLama; bool _kursorTampilLama;

    static readonly Color WARNA_BADAN = new Color(0.22f, 0.22f, 0.22f, 0.97f);
    static readonly Color WARNA_LAYAR = new Color(0.09f, 0.10f, 0.11f, 1f);
    static readonly Color WARNA_TOMBOL = new Color(0.03f, 0.03f, 0.03f, 1f);
    static readonly Color WARNA_BIRU = new Color(0.06f, 0.10f, 0.65f, 1f);

    public static void Buka(KeypadKelas keypad)
    {
        if (_ini == null)
        {
            var go = new GameObject("KeypadHUD");
            _ini = go.AddComponent<KeypadHUD>();
            _ini.Bangun();
        }
        _ini.Tampilkan(keypad);
    }

    public static void Tutup() { if (_ini != null) _ini.TutupHUD(true); }

    void Tampilkan(KeypadKelas keypad)
    {
        _keypad = keypad;
        _ruangTerakhir = keypad.namaRuang;
        _frameBuka = Time.frameCount;
        _ketik = "";
        _judul.text = "KEYPAD RUANG " + keypad.namaRuang;
        _tombolKeycard.SetActive(KeycardItem.PunyaKeycard);
        Info("Masukkan kode 4 angka", Color.white, 0f);
        PerbaruiLayar();
        _kanvas.SetActive(true);

        _kursorLama = Cursor.lockState; _kursorTampilLama = Cursor.visible;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        BekukanPemain(true);
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }

    void TutupHUD(bool kembalikanPemain)
    {
        if (_keypad == null) return;
        _keypad = null;
        _frameTutup = Time.frameCount;
        _kanvas.SetActive(false);
        if (kembalikanPemain)
        {
            BekukanPemain(false);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        else _dimatikan.Clear();
    }

    // matikan script Player (gerak, lihat, interaksi) selama mengetik, lalu hidupkan lagi
    void BekukanPemain(bool beku)
    {
        if (beku)
        {
            _dimatikan.Clear();
            var pemain = GameObject.FindWithTag("Player");
            if (pemain == null) return;
            foreach (var b in pemain.GetComponentsInChildren<Behaviour>(true))
            {
                if (b == null || !b.enabled) continue;
                var t = b.GetType();
                string ns = t.Namespace ?? "";
                if (ns.StartsWith("Unity") && !t.Name.Contains("InputAxisController")) continue;
                b.enabled = false;
                _dimatikan.Add(b);
            }
        }
        else
        {
            foreach (var b in _dimatikan) if (b != null) b.enabled = true;
            _dimatikan.Clear();
        }
    }

    void Update()
    {
        if (_keypad == null) return;
        if (GameManager.SudahBerakhir) { TutupHUD(false); return; }     // tertangkap satpam saat mengetik
        if (Time.frameCount <= _frameBuka) return;                         // tombol E yang membuka keypad jangan langsung menutupnya

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) { TutupHUD(true); return; }
        for (int i = 0; i <= 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i)) Tekan(i.ToString());
        if (Input.GetKeyDown(KeyCode.Backspace)) Hapus();
        if (Input.GetKeyDown(KeyCode.Delete)) Bersihkan();
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Enter();
        if (Input.GetKeyDown(KeyCode.K) && KeycardItem.PunyaKeycard) TempelKeycard();

        if (_pesanHingga > 0f && Time.unscaledTime > _pesanHingga)
        {
            _pesanHingga = 0f;
            _latarLayar.color = WARNA_LAYAR;
            Info("Masukkan kode 4 angka", Color.white, 0f);
            PerbaruiLayar();
        }
    }

    void Tekan(string angka)
    {
        if (_keypad == null || _ketik.Length >= 4) return;
        if (_pesanHingga > 0f) { _pesanHingga = 0f; _latarLayar.color = WARNA_LAYAR; }
        _ketik += angka;
        PerbaruiLayar();
    }

    void Hapus() { if (_ketik.Length > 0) { _ketik = _ketik.Substring(0, _ketik.Length - 1); PerbaruiLayar(); } }
    void Bersihkan() { _ketik = ""; PerbaruiLayar(); }

    void Enter()
    {
        if (_keypad == null) return;
        if (_ketik.Length == 0) { Info("Ketik kodenya dulu", new Color(1f, 0.8f, 0.3f), 1.2f); return; }
        if (_keypad.CobaKode(_ketik))
        {
            _latarLayar.color = new Color(0.05f, 0.35f, 0.08f, 1f);
            _layar.text = "OK";
            TutupHUD(true);
            PesanLayar.Tampilkan("AKSES DITERIMA - pintu " + _keypad_nama + " terbuka", 1.8f, new Color(0.4f, 1f, 0.45f));
        }
        else
        {
            _latarLayar.color = new Color(0.45f, 0.05f, 0.05f, 1f);
            _ketik = "";
            _layar.text = "SALAH";
            Info("KODE SALAH - cari catatan berisi kode", new Color(1f, 0.4f, 0.35f), 1.3f);
        }
    }

    string _keypad_nama { get { return _ruangTerakhir; } }
    string _ruangTerakhir = "";

    void TempelKeycard()
    {
        if (_keypad == null) return;
        _ruangTerakhir = _keypad.namaRuang;
        _keypad.PakaiKeycard();
        TutupHUD(true);
        PesanLayar.Tampilkan("KEYCARD DITERIMA - pintu " + _ruangTerakhir + " terbuka", 1.8f, new Color(0.4f, 1f, 0.45f));
    }

    void PerbaruiLayar()
    {
        if (_keypad != null) _ruangTerakhir = _keypad.namaRuang;
        string s = "";
        for (int i = 0; i < 4; i++) s += (i < _ketik.Length ? _ketik[i].ToString() : "_") + (i < 3 ? " " : "");
        _layar.text = s;
    }

    void Info(string teks, Color warna, float detik)
    {
        _info.text = teks; _info.color = warna;
        if (detik > 0f) _pesanHingga = Time.unscaledTime + detik;
    }

    // ------------------------------------------------------------------ membangun UI
    void Bangun()
    {
        DontDestroyOnLoad(gameObject);
        _kanvas = new GameObject("KanvasKeypadHUD");
        _kanvas.transform.SetParent(transform, false);
        var kanvas = _kanvas.AddComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 450;
        var skala = _kanvas.AddComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.matchWidthOrHeight = 0.5f;
        _kanvas.AddComponent<GraphicRaycaster>();

        // gelapkan latar
        var latar = Kotak(_kanvas.transform, "Latar", new Color(0f, 0f, 0f, 0.45f));
        Penuh(latar);

        // badan keypad
        var badan = Kotak(_kanvas.transform, "Badan", WARNA_BADAN);
        Atur(badan, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(430f, 720f));

        _judul = Teks(badan.transform, "Judul", "KEYPAD", 26f, FontStyles.Bold, Color.white);
        Atur(_judul.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(400f, 40f));

        var layar = Kotak(badan.transform, "Layar", WARNA_LAYAR);
        Atur(layar, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(370f, 90f));
        _latarLayar = layar.GetComponent<Image>();
        _layar = Teks(layar.transform, "Angka", "_ _ _ _", 54f, FontStyles.Bold, new Color(0.55f, 1f, 0.6f));
        Penuh(_layar.gameObject);

        string[] label = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLEAR", "0", "ENTER" };
        for (int i = 0; i < label.Length; i++)
        {
            int kol = i % 3, bar = i / 3;
            string l = label[i];
            var t = Tombol(badan.transform, "Tombol_" + l, l, l.Length > 1 ? 24f : 44f, WARNA_TOMBOL);
            Atur(t, new Vector2(0.5f, 1f), new Vector2((kol - 1) * 118f, -230f - bar * 104f), new Vector2(108f, 94f));
            var btn = t.GetComponent<Button>();
            if (l == "CLEAR") btn.onClick.AddListener(Bersihkan);
            else if (l == "ENTER") btn.onClick.AddListener(Enter);
            else btn.onClick.AddListener(() => Tekan(l));
        }

        var biru = Kotak(badan.transform, "GarisBiru", WARNA_BIRU);
        Atur(biru, new Vector2(0.5f, 0f), new Vector2(118f, 70f), new Vector2(108f, 16f));

        _tombolKeycard = Tombol(badan.transform, "TempelKeycard", "TEMPEL KEYCARD  [K]", 22f, new Color(0.55f, 0.42f, 0.05f, 1f));
        Atur(_tombolKeycard, new Vector2(0.5f, 0f), new Vector2(-60f, 34f), new Vector2(250f, 46f));
        _tombolKeycard.GetComponent<Button>().onClick.AddListener(TempelKeycard);

        var tutup = Tombol(badan.transform, "Tutup", "X", 26f, new Color(0.45f, 0.08f, 0.08f, 1f));
        Atur(tutup, new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(44f, 44f));
        tutup.GetComponent<Button>().onClick.AddListener(() => TutupHUD(true));

        _info = Teks(_kanvas.transform, "Info", "", 24f, FontStyles.Bold, Color.white);
        Atur(_info.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, -390f), new Vector2(900f, 40f));
        var petunjuk = Teks(_kanvas.transform, "Petunjuk", "Klik tombol atau ketik angka 0-9   |   Enter = cek   |   Backspace = hapus   |   Esc / E = tutup", 20f, FontStyles.Italic, new Color(1f, 1f, 1f, 0.8f));
        Atur(petunjuk.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, -430f), new Vector2(1200f, 34f));

        _kanvas.SetActive(false);
    }

    static GameObject Kotak(Transform induk, string nama, Color warna)
    {
        var go = new GameObject(nama, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(induk, false);
        go.GetComponent<Image>().color = warna;
        return go;
    }

    static GameObject Tombol(Transform induk, string nama, string label, float ukuran, Color warna)
    {
        var go = Kotak(induk, nama, Color.white);
        var btn = go.AddComponent<Button>();
        var w = btn.colors;
        w.normalColor = warna;
        w.highlightedColor = Color.Lerp(warna, Color.white, 0.25f);
        w.pressedColor = Color.Lerp(warna, Color.white, 0.5f);
        w.selectedColor = warna;
        w.fadeDuration = 0.05f;
        btn.colors = w;
        var t = Teks(go.transform, "Label", label, ukuran, FontStyles.Bold, Color.white);
        Penuh(t.gameObject);
        return go;
    }

    static TMP_Text Teks(Transform induk, string nama, string isi, float ukuran, FontStyles gaya, Color warna)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = isi; t.fontSize = ukuran; t.fontStyle = gaya; t.color = warna;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static void Atur(GameObject go, Vector2 jangkar, Vector2 posisi, Vector2 ukuran)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = jangkar;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posisi;
        rt.sizeDelta = ukuran;
    }

    static void Penuh(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
