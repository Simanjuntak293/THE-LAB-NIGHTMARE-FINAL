using UnityEngine;

/// Keycard yang bisa diambil pemain (tekan E). Setelah diambil, pemain bisa membuka pintu kelas lewat keypad.
/// Model: "low-poly keycard two cards" by aqilmyrson (CGTrader, gratis) - dipakai apa adanya.
public class KeycardItem : MonoBehaviour, IInteractable
{
    public static bool PunyaKeycard { get; private set; }
    /// Keycard KHUSUS: membuka pintu kaca depan (pintu keluar/masuk) Gedung E & F.
    public static bool PunyaKeycardKhusus { get; private set; }

    [SerializeField] private string namaItem = "Keycard";
    [Tooltip("Centang untuk keycard KHUSUS (pintu kaca depan Gedung E & F). Tidak dicentang = keycard pintu kelas.")]
    public bool keycardKhusus = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatis() { PunyaKeycard = false; PunyaKeycardKhusus = false; }   // aman walau Domain Reload dimatikan

    private void Awake()                                          // scene dimuat ulang -> keycard belum dimiliki
    {
        if (keycardKhusus) PunyaKeycardKhusus = false; else PunyaKeycard = false;
    }

    public string GetInteractPrompt()
    {
        return "Tekan E untuk mengambil " + namaItem;
    }

    public void Interact()
    {
        if (keycardKhusus)
        {
            PunyaKeycardKhusus = true;
            PesanLayar.Tampilkan(namaItem + " didapat! Pintu kaca depan Gedung E & F sekarang bisa dibuka.", 4.5f, new Color(1f, 0.9f, 0.4f));
        }
        else
        {
            PunyaKeycard = true;
            PesanLayar.Tampilkan(namaItem + " didapat! Sekarang semua keypad pintu kelas bisa dibuka (tekan K di keypad).", 4f);
        }
        gameObject.SetActive(false);
    }
}

/// Pesan singkat di layar (dipakai keycard & keypad).
public class PesanLayar : MonoBehaviour
{
    static PesanLayar _ini;
    string _teks; float _hingga; Color _warna = Color.white;
    GUIStyle _gaya, _bayangan;

    public static void Tampilkan(string teks, float detik, Color? warna = null)
    {
        // pesan ikut antrean dialog (satu tempat, tidak saling menimpa) kalau DialogManager ada di scene
        var dm = DialogManager.Instance;
        if (dm != null && dm.teksDialogUI != null && !string.IsNullOrEmpty(teks))
        {
            string isi = warna.HasValue ? "<color=#" + ColorUtility.ToHtmlStringRGB(warna.Value) + ">" + teks + "</color>" : teks;
            dm.Antre(isi, detik);
            return;
        }
        if (_ini == null)
        {
            var go = new GameObject("PesanLayar");
            _ini = go.AddComponent<PesanLayar>();
        }
        _ini._teks = teks; _ini._hingga = Time.unscaledTime + detik; _ini._warna = warna ?? Color.white;
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(_teks) || Time.unscaledTime > _hingga) return;
        if (_gaya == null)
        {
            _gaya = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _bayangan = new GUIStyle(_gaya);
        }
        int ukuran = Mathf.Max(16, Screen.height / 38);
        _gaya.fontSize = _bayangan.fontSize = ukuran;
        float a = Mathf.Clamp01((_hingga - Time.unscaledTime) / 0.5f);
        var r = new Rect(0f, Screen.height * 0.68f, Screen.width, ukuran * 2f);
        _bayangan.normal.textColor = new Color(0f, 0f, 0f, 0.8f * a);
        _gaya.normal.textColor = new Color(_warna.r, _warna.g, _warna.b, a);
        GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), _teks, _bayangan);
        GUI.Label(r, _teks, _gaya);
    }
}
