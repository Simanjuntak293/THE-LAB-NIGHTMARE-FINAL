using UnityEngine;
using GedungE;

/// Pintu kaca depan (pintu keluar/masuk) Gedung E / F yang terkunci.
/// Pemain tidak bisa keluar/masuk gedung sebelum menemukan KEYCARD KHUSUS.
/// Saat pemain mendekat: tanpa keycard khusus -> pesan "terkunci"; dengan keycard khusus -> kunci terbuka otomatis.
/// Satpam tetap bisa lewat (pintu kaca membuka untuk satpam). Dipasang otomatis oleh Pasang Kunci Kelas.
public class KunciPintuGedung : MonoBehaviour
{
    public string namaGedung = "E";
    public PintuInteraktif[] pintu;
    [Tooltip("Jarak (meter) pemain dari pintu untuk memunculkan pesan / membuka kunci")]
    public float jarak = 2.6f;

    float _jedaPesan;

    void Start()
    {
        PintuInteraktif.SaatDitolak -= Ditolak;
        PintuInteraktif.SaatDitolak += Ditolak;
    }

    void OnDestroy() { PintuInteraktif.SaatDitolak -= Ditolak; }

    bool Terkunci()
    {
        if (pintu == null) return false;
        foreach (var p in pintu) if (p && p.Terkunci) return true;
        return false;
    }

    void Update()
    {
        if (!Terkunci() || GameManager.SudahBerakhir) return;
        var cam = Camera.main;
        if (cam == null || pintu == null || pintu.Length == 0 || pintu[0] == null) return;

        Vector3 pusat = Vector3.zero; int n = 0;
        foreach (var p in pintu) if (p) { pusat += p.PusatDaun; n++; }
        pusat /= Mathf.Max(1, n);
        Vector3 d = cam.transform.position - pusat; 
        if (Mathf.Abs(d.y) > 2.5f) return;
        d.y = 0f;
        if (d.sqrMagnitude > jarak * jarak) return;

        if (KeycardItem.PunyaKeycardKhusus)
        {
            foreach (var p in pintu) if (p) p.BukaKunci();
            PesanLayar.Tampilkan("KEYCARD KHUSUS DITERIMA - pintu depan Gedung " + namaGedung + " terbuka", 2.5f, new Color(0.4f, 1f, 0.45f));
        }
        else Pesan();
    }

    void Ditolak(PintuInteraktif p)
    {
        if (pintu == null || System.Array.IndexOf(pintu, p) < 0) return;
        _jedaPesan = 0f;
        Pesan();
    }

    void Pesan()
    {
        if (Time.unscaledTime < _jedaPesan) return;
        _jedaPesan = Time.unscaledTime + 4f;
        PesanLayar.Tampilkan("Pintu depan Gedung " + namaGedung + " TERKUNCI - butuh Keycard Khusus", 2.8f, new Color(1f, 0.55f, 0.35f));
    }
}
