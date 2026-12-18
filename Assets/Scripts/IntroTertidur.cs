using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// Intro awal game: pemain terbangun dari tidur pulas di kursi kelas E101.
/// Layar gelap + teks cerita singkat -> mata berkedip terbuka.
/// Intro TIDAK mematikan script Player sama sekali (WASD langsung bisa dipakai; menekan tombol apa saja = lewati intro).
/// Intro PASTI selesai (batas waktu pengaman) dan di akhir memastikan Player bisa bergerak.
/// Dipasang otomatis di titik spawn "Spawn_Kelas_E101" oleh menu Pasang Toilet, Urinal & Laptop.
public class IntroTertidur : MonoBehaviour
{
    [TextArea(1, 3)]
    public string[] baris =
    {
        "Pukul 02:14 - Gedung E, Kelas E101",
        "Kamu tertidur pulas di kursi kelas setelah tiga malam begadang.",
        "Laptopmu masih di meja dosen. Semua tugasmu ada di sana.",
    };
    public string tugas = "Ambil laptopmu di meja dosen.";
    [Tooltip("Lama tiap baris teks tampil (detik)")]
    public float lamaBaris = 2.2f;
    [Tooltip("Batas waktu pengaman: intro dipaksa selesai setelah sekian detik")]
    public float batasWaktu = 14f;

    /// true selama layar intro tampil (dialog menunggu sampai intro selesai supaya tidak tertutup layar gelap)
    public static bool SedangBerjalan { get; private set; }

    enum Fase { Tunggu, Teks, Bangun, Selesai }
    Fase _fase = Fase.Tunggu;
    float _mulai, _t;
    int _baris;

    float _waktuSelesai, _diamSejak = -1f; Vector3 _posTerakhir; bool _sudahLapor;
    GameObject _kanvas;
    Image _hitam;
    TMP_Text _teks;

    void Update()
    {
        if (_fase == Fase.Selesai) { try { Diagnosa(); } catch { } return; }
        try { Jalan(); }
        catch (System.Exception e)
        {
            Debug.LogWarning("[IntroTertidur] dihentikan: " + e.Message);
            Selesai();
        }
    }

    void Jalan()
    {
        if (_fase == Fase.Selesai) return;

        if (_fase == Fase.Tunggu)
        {
            // frame pertama: tunggu PlayerSpawner memindahkan pemain, lalu mulai
            if (GameManager.SudahBerakhir) { _fase = Fase.Selesai; return; }
            BangunUI();
            _mulai = Time.unscaledTime; _t = 0f; _baris = 0;
            _fase = Fase.Teks;
            SedangBerjalan = true;
            return;
        }

        float dt = Time.unscaledDeltaTime;
        _t += dt;

        // lewati / pengaman
        bool lewat = Input.anyKeyDown || Input.GetMouseButtonDown(0);
        if (GameManager.SudahBerakhir || Time.unscaledTime - _mulai > batasWaktu) { Selesai(); return; }
        if (lewat) { Selesai(); return; }

        switch (_fase)
        {
            case Fase.Teks:
                if (_baris >= baris.Length) { _fase = Fase.Bangun; _t = 0f; _teks.text = ""; break; }
                _teks.text = baris[_baris];
                float a = Mathf.Clamp01(_t / 0.4f) * Mathf.Clamp01((lamaBaris - _t) / 0.3f);
                _teks.color = new Color(1f, 1f, 1f, a);
                if (_t >= lamaBaris) { _baris++; _t = 0f; }
                break;

            case Fase.Bangun:
                // kedipan mata: gelap -> terang sebentar -> gelap -> terang
                float k = _t < 0.4f ? Mathf.Lerp(1f, 0.4f, _t / 0.4f)
                        : _t < 0.7f ? Mathf.Lerp(0.4f, 1f, (_t - 0.4f) / 0.3f)
                        : Mathf.Lerp(1f, 0f, (_t - 0.7f) / 1.0f);
                _hitam.color = new Color(0f, 0f, 0f, Mathf.Clamp01(k));
                if (_t >= 1.7f) Selesai();
                break;
        }
    }

    /// Mengakhiri intro: layar terang, kamera kembali, Player bisa bergerak, tugas pertama tampil. Aman dipanggil berkali-kali.
    void Selesai()
    {
        if (_fase == Fase.Selesai) return;
        _fase = Fase.Selesai;
        SedangBerjalan = false;
        _waktuSelesai = Time.unscaledTime;
        if (_kanvas != null) Destroy(_kanvas);
        try { PastikanBisaGerak(); } catch (System.Exception e) { Debug.LogWarning("[IntroTertidur] " + e.Message); }
        try { if (!GameManager.SudahBerakhir) TugasHUD.Atur(tugas); } catch { }
    }

    void OnDisable() { Selesai(); }

    /// Jaga-jaga: pastikan Character Controller & script gerak Player menyala dan waktu game berjalan.
    void PastikanBisaGerak()
    {
        if (GameManager.SudahBerakhir) return;
        if (Time.timeScale == 0f && !NoteInteractable.SedangMembaca && !KeypadHUD.MenahanEsc) Time.timeScale = 1f;
        var pemain = GameObject.FindWithTag("Player");
        if (pemain == null) return;
        var cc = pemain.GetComponent<CharacterController>();
        if (cc != null && !cc.enabled) cc.enabled = true;
        foreach (var b in pemain.GetComponents<MonoBehaviour>())
            if (b != null && !b.enabled && b.GetType().Name == "playerMovement") b.enabled = true;
    }

    /// 60 detik pertama setelah intro: kalau WASD ditekan tapi Player tidak berpindah, tulis penyebabnya di Console
    /// (dan coba pulihkan sekali). Tidak mengubah apa pun selama Player bisa bergerak normal.
    void Diagnosa()
    {
        if (_sudahLapor || Time.unscaledTime - _waktuSelesai > 60f || GameManager.SudahBerakhir) return;
        var pemain = GameObject.FindWithTag("Player");
        if (pemain == null) return;
        bool tekan = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);
        Vector3 pos = pemain.transform.position;
        if (!tekan || (pos - _posTerakhir).sqrMagnitude > 0.0004f) { _diamSejak = -1f; _posTerakhir = pos; return; }
        if (_diamSejak < 0f) { _diamSejak = Time.unscaledTime; return; }
        if (Time.unscaledTime - _diamSejak < 1.5f) return;

        _sudahLapor = true;
        var sb = new System.Text.StringBuilder("[IntroTertidur] WASD ditekan tapi Player tidak bergerak. Cek:\n");
        sb.AppendFormat("  Player = {0} (aktif {1}), Time.timeScale = {2}\n", pemain.name, pemain.activeInHierarchy, Time.timeScale);
        var cc = pemain.GetComponent<CharacterController>();
        sb.AppendFormat("  CharacterController: {0}\n", cc == null ? "TIDAK ADA" : (cc.enabled ? "menyala" : "MATI"));
        foreach (var b in pemain.GetComponentsInChildren<MonoBehaviour>(true))
            if (b != null && !b.enabled) sb.AppendFormat("  script MATI: {0} (di {1})\n", b.GetType().Name, b.name);
        if (cc != null)
            foreach (var c in Physics.OverlapCapsule(cc.bounds.center + Vector3.up * (cc.height / 2f - cc.radius), cc.bounds.center - Vector3.up * (cc.height / 2f - cc.radius - 0.05f), cc.radius * 0.95f, ~0, QueryTriggerInteraction.Ignore))
                if (c != cc && !c.transform.IsChildOf(pemain.transform)) sb.AppendFormat("  menabrak/terjepit: {0}\n", c.name);
        Debug.LogWarning(sb.ToString());
        PastikanBisaGerak();
    }

    void BangunUI()
    {
        _kanvas = new GameObject("KanvasIntroTertidur");
        var kanvas = _kanvas.AddComponent<Canvas>();
        kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        kanvas.sortingOrder = 600;
        var skala = _kanvas.AddComponent<CanvasScaler>();
        skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        skala.referenceResolution = new Vector2(1920f, 1080f);
        skala.matchWidthOrHeight = 0.5f;

        var h = new GameObject("Hitam", typeof(RectTransform), typeof(Image));
        h.transform.SetParent(_kanvas.transform, false);
        var rt = h.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        _hitam = h.GetComponent<Image>();
        _hitam.color = new Color(0f, 0f, 0f, 0.92f);      // gelap, tapi tidak hitam total
        _hitam.raycastTarget = false;

        _teks = Teks("Cerita", 40f, FontStyles.Normal, Vector2.zero, new Vector2(1500f, 220f), new Color(1f, 1f, 1f, 0f));
        var lewati = Teks("Lewati", 22f, FontStyles.Italic, new Vector2(0f, -470f), new Vector2(900f, 40f), new Color(1f, 1f, 1f, 0.6f));
        lewati.text = "Tekan tombol apa saja untuk melewati";
    }

    TMP_Text Teks(string nama, float ukuran, FontStyles gaya, Vector2 pos, Vector2 size, Color warna)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(_kanvas.transform, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = ukuran; t.fontStyle = gaya; t.alignment = TextAlignmentOptions.Center;
        t.color = warna; t.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return t;
    }
}
