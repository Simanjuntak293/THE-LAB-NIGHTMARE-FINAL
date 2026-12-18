using UnityEngine;

/// Pandangan dari DALAM loker saat bersembunyi: layar hitam dengan celah-celah ventilasi pintu loker
/// (garis-garis terang) tempat pemain mengintip keluar. Mouse bisa menoleh sedikit.
/// Kamera sementara dibuat di dalam loker, menghadap ke pintu (arah titik keluar); pintu loker sendiri
/// tidak ikut digambar (near clip) supaya yang terlihat dari celah adalah ruangan di luar.
/// Dipanggil oleh HidingLocker (Mulai saat masuk, Selesai saat keluar).
public class PandanganLoker : MonoBehaviour
{
    public int jumlahCelah = 7;
    [Range(0.005f, 0.06f)] public float tinggiCelah = 0.022f;   // tinggi satu celah (bagian dari tinggi layar)
    [Range(0.01f, 0.08f)] public float jarakCelah = 0.05f;
    public float batasToleh = 28f, batasAngguk = 14f;

    static PandanganLoker _ini;
    Camera _kamera;
    Quaternion _arahDasar; float _yaw, _pitch;
    GUIStyle _gaya;

    public static bool Aktif { get { return _ini != null; } }

    public static void Mulai(Transform loker, Transform titikKeluar)
    {
        Selesai();
        _ini = new GameObject("Pandangan_Loker").AddComponent<PandanganLoker>();
        _ini.Siapkan(loker, titikKeluar);
    }

    public static void Selesai()
    {
        if (_ini) Destroy(_ini.gameObject);
        _ini = null;
    }

    void Siapkan(Transform loker, Transform titikKeluar)
    {
        // batas loker dari renderer-nya
        Bounds b = new Bounds(loker.position, Vector3.one * 0.5f); bool ada = false;
        foreach (var r in loker.GetComponentsInChildren<Renderer>())
        { if (!ada) { b = r.bounds; ada = true; } else b.Encapsulate(r.bounds); }

        Vector3 keluar = titikKeluar ? titikKeluar.position - b.center : -loker.forward;
        keluar.y = 0f;
        if (keluar.sqrMagnitude < 1e-4f) keluar = loker.forward;
        keluar.Normalize();

        float tinggiMata = Mathf.Min(b.min.y + 1.55f, b.max.y - 0.15f);
        transform.position = new Vector3(b.center.x, tinggiMata, b.center.z);
        _arahDasar = Quaternion.LookRotation(keluar, Vector3.up);
        transform.rotation = _arahDasar;

        _kamera = gameObject.AddComponent<Camera>();
        _kamera.depth = 50f;
        _kamera.fieldOfView = 62f;
        // jarak dari tengah loker ke pintu (setengah kedalaman loker searah 'keluar') + sedikit: pintu tidak digambar
        float tebal = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(keluar.x), 0f, Mathf.Abs(keluar.z))));
        _kamera.nearClipPlane = Mathf.Clamp(tebal + 0.06f, 0.05f, 0.6f);
        if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();   // tetap mendengar langkah satpam
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        var m = UnityEngine.InputSystem.Mouse.current;
        if (m != null)
        {
            Vector2 d = m.delta.ReadValue() * 0.08f;
            _yaw = Mathf.Clamp(_yaw + d.x, -batasToleh, batasToleh);
            _pitch = Mathf.Clamp(_pitch - d.y, -batasAngguk, batasAngguk);
        }
        // napas: kamera sedikit naik-turun
        float napas = Mathf.Sin(Time.time * 1.6f) * 0.25f;
        transform.rotation = _arahDasar * Quaternion.Euler(_pitch + napas, _yaw, 0f);
    }

    void OnGUI()
    {
        if (GameManager.SudahBerakhir) return;
        GUI.depth = -500;
        float W = Screen.width, H = Screen.height;
        var hitam = Texture2D.whiteTexture;

        // celah-celah ventilasi di tengah layar; selain itu hitam
        float hCelah = H * tinggiCelah, jarak = H * jarakCelah;
        float total = jumlahCelah * hCelah + (jumlahCelah - 1) * (jarak - hCelah);
        float y0 = H * 0.44f - total * 0.5f;
        float x0 = W * 0.26f, x1 = W * 0.74f;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, W, y0), hitam);                                   // atas
        float y = y0;
        for (int i = 0; i < jumlahCelah; i++)
        {
            float bawah = y + hCelah;
            GUI.DrawTexture(new Rect(0, y, x0, hCelah), hitam);                         // kiri celah
            GUI.DrawTexture(new Rect(x1, y, W - x1, hCelah), hitam);                    // kanan celah
            float berikut = i < jumlahCelah - 1 ? y + jarak : H;
            GUI.DrawTexture(new Rect(0, bawah, W, berikut - bawah), hitam);             // bilah pintu di antara celah
            y = berikut;
        }
        // bayangan halus di tepi celah
        GUI.color = new Color(0f, 0f, 0f, 0.35f);
        y = y0;
        for (int i = 0; i < jumlahCelah; i++) { GUI.DrawTexture(new Rect(x0, y, x1 - x0, hCelah * 0.3f), hitam); y += jarak; }
        GUI.color = Color.white;

        if (_gaya == null) _gaya = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
        _gaya.fontSize = Mathf.Max(12, (int)(H / 48f));
        _gaya.normal.textColor = new Color(0.75f, 0.75f, 0.78f, 0.8f);
        GUI.Label(new Rect(0, H * 0.86f, W, H * 0.05f), "Bersembunyi di loker  ·  Gerakkan mouse untuk mengintip  ·  Tekan E untuk keluar", _gaya);
    }
}
