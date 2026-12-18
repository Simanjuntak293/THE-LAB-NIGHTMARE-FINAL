using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// ENDING PLOT TWIST "Hanya Mimpi Buruk".
/// Saat darah pemain habis (jatuh dari lantai 3, ditangkap satpam / dicakar monster) layar GAME OVER tampil seperti biasa.
/// Di bawahnya muncul "Tekan SPASI untuk melanjutkan...". Kalau ditekan: layar gelap -> pemain membuka mata
/// di ranjang kamar rumah sakit (model "Hospital Room Illustration" di scene, objek "Bed") -> dialog ->
/// tulisan ENDING PLOT TWIST: semua kejadian di kampus ternyata hanya mimpi buruk.
/// Dipanggil oleh DarahPemain. Tidak perlu dipasang manual.
public class EndingMimpi : MonoBehaviour
{
    struct Baris { public string nama, teks; public Baris(string n, string t) { nama = n; teks = t; } }
    static readonly Baris[] DIALOG =
    {
        new Baris("", "Beep... beep... beep..."),
        new Baris("Kamu", "...Ugh. Di mana aku?"),
        new Baris("Kamu", "Ini... kamar rumah sakit?"),
        new Baris("Perawat", "Syukurlah, kamu sudah sadar. Semalam kamu ditemukan pingsan di kelas E101."),
        new Baris("Perawat", "Satpam kampus yang membawamu ke sini. Kamu demam tinggi dan terus mengigau."),
        new Baris("Kamu", "Satpam... monster... Lab Terpadu 2... jadi semua itu cuma mimpi?"),
        new Baris("Perawat", "Cuma mimpi buruk. Istirahatlah, orang tuamu sebentar lagi datang."),
        new Baris("Kamu", "...Syukurlah. Hanya mimpi buruk."),
    };

    static EndingMimpi _ini;
    enum Tahap { Menunggu, Gelap, Bangun, Dialog, Ending, Selesai }
    Tahap _tahap = Tahap.Menunggu;
    float _mulai, _gelap, _kelopak = 0f, _tWaktu;
    int _baris = -1; string _teksTampil = ""; bool _barisSelesai;
    Camera _kamera; Vector3 _posMata; Quaternion _lihatAtas, _lihatDepan;
    AudioSource _beep;
    GUIStyle _gJudul, _gSub, _gDialog, _gNama, _gPetunjuk;

    /// Dipanggil setelah Game Over karena darah habis.
    public static void SiapkanSetelahGameOver()
    {
        if (_ini) return;
        _ini = new GameObject("Ending_Mimpi").AddComponent<EndingMimpi>();
        _ini._mulai = Time.unscaledTime;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatis() { _ini = null; }

    static bool TombolLanjut()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
    }

    void Update()
    {
        switch (_tahap)
        {
            case Tahap.Menunggu:
                // SPASI jangan sampai "menekan" tombol UI Game Over yang sedang terpilih
                var es = UnityEngine.EventSystems.EventSystem.current;
                if (es && es.currentSelectedGameObject) es.SetSelectedGameObject(null);
                if (Time.unscaledTime - _mulai > 1.2f && TombolLanjut()) StartCoroutine(Jalankan());
                break;
            case Tahap.Dialog:
                if (_baris >= 0 && _baris < DIALOG.Length && TombolLanjut()) { if (!_barisSelesai) { _teksTampil = DIALOG[_baris].teks; _barisSelesai = true; } else _tWaktu = 0f; }
                break;
            case Tahap.Selesai:
                if (TombolLanjut()) { Time.timeScale = 1f; AudioListener.pause = false; SceneManager.LoadScene("menu"); }
                break;
        }
    }

    IEnumerator Jalankan()
    {
        // ---- 1. layar menggelap
        _tahap = Tahap.Gelap;
        for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime) { _gelap = t / 1.2f; yield return null; }
        _gelap = 1f;
        SiapkanKamarRumahSakit();
        yield return new WaitForSecondsRealtime(1.5f);

        // ---- 2. membuka mata (berkedip dua kali), pandangan dari langit-langit turun ke depan
        _tahap = Tahap.Bangun; _gelap = 0f;
        float[] kedip = { 0f, 0.35f, 0.05f, 0.6f, 0.15f, 1f };
        float[] lama = { 0f, 1.2f, 0.5f, 1.0f, 0.4f, 1.4f };
        for (int i = 1; i < kedip.Length; i++)
            for (float t = 0f; t < lama[i]; t += Time.unscaledDeltaTime) { _kelopak = Mathf.Lerp(kedip[i - 1], kedip[i], Mathf.SmoothStep(0f, 1f, t / lama[i])); yield return null; }
        _kelopak = 1f;
        for (float t = 0f; t < 3.5f; t += Time.unscaledDeltaTime)
        {
            if (_kamera) _kamera.transform.rotation = Quaternion.Slerp(_lihatAtas, _lihatDepan, Mathf.SmoothStep(0f, 1f, t / 3.5f));
            yield return null;
        }

        // ---- 3. dialog (diketik; SPASI = percepat / lanjut)
        _tahap = Tahap.Dialog;
        for (_baris = 0; _baris < DIALOG.Length; _baris++)
        {
            _teksTampil = ""; _barisSelesai = false;
            string isi = DIALOG[_baris].teks;
            for (int c = 1; c <= isi.Length && !_barisSelesai; c++) { _teksTampil = isi.Substring(0, c); yield return new WaitForSecondsRealtime(0.035f); }
            _teksTampil = isi; _barisSelesai = true;
            _tWaktu = 3.2f;
            while (_tWaktu > 0f) { _tWaktu -= Time.unscaledDeltaTime; yield return null; }
        }
        _baris = -1;

        // ---- 4. ENDING PLOT TWIST
        _tahap = Tahap.Ending;
        for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { _gelap = 0.85f * t / 1.5f; yield return null; }
        yield return new WaitForSecondsRealtime(3f);
        _tahap = Tahap.Selesai;
    }

    // ------------------------------------------------------------------ kamar rumah sakit
    void SiapkanKamarRumahSakit()
    {
        // sembunyikan layar Game Over & semua HUD, hentikan suara dunia game
        if (GameManager.Instance && GameManager.Instance.gameOverPanel) GameManager.Instance.gameOverPanel.SetActive(false);
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.isRootCanvas) cv.gameObject.SetActive(false);
        AudioListener.pause = true;
        foreach (var al in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) al.enabled = false;
        foreach (var c in Camera.allCameras) c.enabled = false;

        // ranjang rumah sakit
        Transform ranjang = null;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if ((t.name == "Bed" || t.name == "Bed_") && t.root.name.ToLowerInvariant().Contains("hospital")) { ranjang = t; if (t.name == "Bed") break; }
        Bounds bRanjang, bKamar;
        if (ranjang && BatasRenderer(ranjang, out bRanjang))
        {
            ranjang.root.gameObject.SetActive(true);
            if (!BatasRenderer(ranjang.root, out bKamar)) bKamar = bRanjang;
            // sumbu panjang ranjang; kepala = ujung yang lebih dekat ke dinding kamar
            bool sumbuX = bRanjang.size.x >= bRanjang.size.z;
            Vector3 arah = sumbuX ? Vector3.right : Vector3.forward;
            float setengah = (sumbuX ? bRanjang.extents.x : bRanjang.extents.z);
            Vector3 ujungA = bRanjang.center + arah * setengah, ujungB = bRanjang.center - arah * setengah;
            float jarakA = sumbuX ? bKamar.max.x - ujungA.x : bKamar.max.z - ujungA.z;
            float jarakB = sumbuX ? ujungB.x - bKamar.min.x : ujungB.z - bKamar.min.z;
            Vector3 kepala = jarakA < jarakB ? ujungA : ujungB;
            Vector3 keKaki = (bRanjang.center - kepala); keKaki.y = 0f; keKaki.Normalize();
            _posMata = new Vector3(kepala.x, bRanjang.min.y + 0.85f, kepala.z) + keKaki * 0.45f;
            _lihatDepan = Quaternion.LookRotation(keKaki * 1f + Vector3.down * 0.18f, Vector3.up);
            _lihatAtas = Quaternion.LookRotation(Vector3.up * 1f + keKaki * 0.25f, -keKaki);
            // lampu kamar (pagi, terang lembut)
            var lg = new GameObject("Lampu_Kamar_RS").AddComponent<Light>();
            lg.transform.position = new Vector3(bKamar.center.x, bKamar.max.y - 0.3f, bKamar.center.z);
            lg.type = LightType.Point; lg.range = Mathf.Max(8f, bKamar.extents.magnitude * 1.6f); lg.intensity = 2.2f;
            lg.color = new Color(0.95f, 0.97f, 1f); lg.shadows = LightShadows.Soft;
            lg.transform.SetParent(transform, true);
        }
        else
        {
            // cadangan: kelas E101 (tempat pemain tertidur)
            var sp = GameObject.Find("Spawn_Kelas_E101");
            _posMata = sp ? sp.transform.position + Vector3.up * 0.1f : Vector3.up * 1.6f;
            _lihatDepan = sp ? sp.transform.rotation : Quaternion.identity;
            _lihatAtas = Quaternion.LookRotation(Vector3.up, _lihatDepan * Vector3.back);
        }

        // suasana pagi: ambient terang, tanpa kabut
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.47f);
        RenderSettings.fog = false;

        var g = new GameObject("Kamera_Mimpi"); g.transform.SetParent(transform, false);
        _kamera = g.AddComponent<Camera>();
        _kamera.nearClipPlane = 0.05f; _kamera.fieldOfView = 70f; _kamera.depth = 100f;
        g.transform.position = _posMata; g.transform.rotation = _lihatAtas;
        g.AddComponent<AudioListener>();

        // bunyi monitor: "Heart Monitor Beep" - Universfield (Pixabay), file apa adanya di Assets/Resources/SuaraAsli/
        _beep = g.AddComponent<AudioSource>();
        _beep.ignoreListenerPause = true; _beep.loop = true; _beep.volume = 0.45f; _beep.spatialBlend = 0f;
        _beep.clip = Resources.Load<AudioClip>("SuaraAsli/universfield-heart-monitor-beep-153306");
        if (!_beep.clip) _beep.clip = Resources.Load<AudioClip>("SuaraAsli/Monitor_EKG");
        if (_beep.clip) _beep.Play();
        else Debug.LogWarning("[Ending] Suara monitor belum ada: letakkan universfield-heart-monitor-beep-153306.mp3 di Assets/Resources/SuaraAsli/");
    }

    static bool BatasRenderer(Transform t, out Bounds b)
    {
        b = new Bounds(); bool ada = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            if (!ada) { b = r.bounds; ada = true; } else b.Encapsulate(r.bounds);
        }
        return ada;
    }

    // ------------------------------------------------------------------ tampilan
    void OnGUI()
    {
        GUI.depth = -1000;
        float W = Screen.width, H = Screen.height;
        if (_gJudul == null)
        {
            _gJudul = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _gSub = new GUIStyle(_gJudul) { fontStyle = FontStyle.Italic };
            _gDialog = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true, fontStyle = FontStyle.Italic };
            _gNama = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Bold };
            _gPetunjuk = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        }
        _gJudul.fontSize = Mathf.RoundToInt(H / 9f); _gSub.fontSize = Mathf.RoundToInt(H / 30f);
        _gDialog.fontSize = Mathf.RoundToInt(H / 34f); _gNama.fontSize = Mathf.RoundToInt(H / 40f); _gPetunjuk.fontSize = Mathf.RoundToInt(H / 42f);

        if (_tahap == Tahap.Menunggu)
        {
            if (Time.unscaledTime - _mulai < 1.2f) return;
            float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f);
            _gPetunjuk.normal.textColor = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(0, H * 0.9f, W, H * 0.06f), "Tekan SPASI untuk melanjutkan...", _gPetunjuk);
            return;
        }

        // kelopak mata (hitam dari atas & bawah)
        if (_tahap >= Tahap.Bangun && _kelopak < 0.999f)
        {
            float tutup = (1f - _kelopak) * 0.5f * H;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, W, tutup), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, H - tutup, W, tutup), Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0f, 0f, (1f - _kelopak) * 0.6f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
        }
        if (_gelap > 0.001f) { GUI.color = new Color(0f, 0f, 0f, _gelap); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); }
        GUI.color = Color.white;

        // dialog
        if (_tahap == Tahap.Dialog && _baris >= 0 && _baris < DIALOG.Length)
        {
            var b = DIALOG[_baris];
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(W * 0.15f, H * 0.78f, W * 0.7f, H * 0.16f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (!string.IsNullOrEmpty(b.nama))
            {
                _gNama.normal.textColor = b.nama == "Kamu" ? new Color(1f, 0.85f, 0.5f) : new Color(0.6f, 0.85f, 1f);
                GUI.Label(new Rect(0, H * 0.74f, W, H * 0.045f), b.nama, _gNama);
            }
            _gDialog.normal.textColor = Color.white;
            GUI.Label(new Rect(W * 0.18f, H * 0.8f, W * 0.64f, H * 0.13f), _teksTampil, _gDialog);
            _gPetunjuk.normal.textColor = new Color(1f, 1f, 1f, 0.45f);
            GUI.Label(new Rect(0, H * 0.95f, W, H * 0.04f), "SPASI = lanjut", _gPetunjuk);
        }

        // ENDING PLOT TWIST
        if (_tahap >= Tahap.Ending)
        {
            _gJudul.normal.textColor = new Color(0.92f, 0.18f, 0.14f);
            GUI.Label(new Rect(0, H * 0.28f, W, H * 0.16f), "ENDING PLOT TWIST", _gJudul);
            _gSub.normal.textColor = new Color(0.9f, 0.9f, 0.92f);
            GUI.Label(new Rect(W * 0.1f, H * 0.46f, W * 0.8f, H * 0.12f),
                "Satpam, monster, dan malam panjang di kampus ITK...\nsemua itu ternyata hanya mimpi buruk.", _gSub);
            if (_tahap == Tahap.Selesai)
            {
                _gPetunjuk.normal.textColor = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f));
                GUI.Label(new Rect(0, H * 0.82f, W, H * 0.06f), "Tekan SPASI untuk kembali ke Menu Utama", _gPetunjuk);
            }
        }
    }
}
