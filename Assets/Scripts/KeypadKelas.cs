using UnityEngine;
using GedungE;

/// Keypad di samping pintu kelas (luar & dalam). Pintu kelas terkunci untuk pemain.
/// Tekan E di keypad -> HUD keypad muncul -> ketik kode 4 angka (ada di catatan-catatan di gedung),
/// atau tempel Keycard (kalau sudah ditemukan) -> kunci terbuka & pintu membuka. Satpam tetap bisa membuka pintu.
/// Model: "Low Poly Keypad" (Sketchfab) - dipakai apa adanya.
public class KeypadKelas : MonoBehaviour, IInteractable
{
    public string namaRuang = "E101";
    [Tooltip("Kode 4 angka untuk membuka pintu kelas ini")]
    public string kode = "0000";
    [Tooltip("Daun pintu kelas yang dikendalikan keypad ini (pintu ganda: A dan B)")]
    public PintuInteraktif[] pintu;
    public AudioClip suaraDiterima, suaraDitolak;

    AudioSource _audio;

    void Start()
    {
        if (suaraDiterima || suaraDitolak)
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f; _audio.playOnAwake = false;
        }
        PintuInteraktif.SaatDitolak -= DitolakDiPintu;
        PintuInteraktif.SaatDitolak += DitolakDiPintu;
    }

    void OnDestroy() { PintuInteraktif.SaatDitolak -= DitolakDiPintu; }

    public bool Terkunci()
    {
        if (pintu == null) return false;
        foreach (var p in pintu) if (p && p.Terkunci) return true;
        return false;
    }

    public string GetInteractPrompt()
    {
        if (!Terkunci()) return "Keypad " + namaRuang + " - tekan E untuk membuka pintu";
        return "Tekan E untuk memakai keypad (" + namaRuang + ")";
    }

    public void Interact()
    {
        if (KeypadHUD.SedangTerbuka) return;
        if (!Terkunci()) { BukaPintu(); return; }
        KeypadHUD.Buka(this);
    }

    /// Dipanggil HUD saat ENTER ditekan. true = kode benar.
    public bool CobaKode(string ketikan)
    {
        if (ketikan == kode)
        {
            BukaKunci();
            if (_audio && suaraDiterima) _audio.PlayOneShot(suaraDiterima);
            return true;
        }
        if (_audio && suaraDitolak) _audio.PlayOneShot(suaraDitolak);
        return false;
    }

    /// Dipanggil HUD saat keycard ditempel.
    public void PakaiKeycard()
    {
        if (!KeycardItem.PunyaKeycard) return;
        BukaKunci();
        if (_audio && suaraDiterima) _audio.PlayOneShot(suaraDiterima);
    }

    void BukaKunci()
    {
        foreach (var p in pintu) if (p) p.BukaKunci();
        BukaPintu();
    }

    void BukaPintu()
    {
        Vector3 posPemain = Camera.main ? Camera.main.transform.position : transform.position;
        foreach (var p in pintu) if (p && !p.Terbuka) p.Buka(posPemain);
    }

    // pemain menekan E langsung di daun pintu yang terkunci
    void DitolakDiPintu(PintuInteraktif p)
    {
        if (pintu == null || System.Array.IndexOf(pintu, p) < 0) return;
        if (Time.unscaledTime < _jedaTolak) return;
        _jedaTolak = Time.unscaledTime + 0.3f;
        PesanLayar.Tampilkan("Pintu " + namaRuang + " terkunci - gunakan keypad di samping pintu", 2f, new Color(1f, 0.75f, 0.3f));
    }
    static float _jedaTolak;
}
