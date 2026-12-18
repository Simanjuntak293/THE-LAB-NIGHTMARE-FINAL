using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using GedungE;

// ============================================================================================
// Alur cerita The Lab Nightmare (Gedung E -> motor -> Gedung F -> motor -> Lab Terpadu 2)
//  1. Bangun di E101, ambil laptop.
//  2. Buka kelas-kelas Gedung E (kode dari catatan) -> temukan Keycard Khusus Pintu Kaca Gedung E (E307).
//  3. Keluar lewat pintu kaca E -> coba naik motor -> kunci motor hilang (dialog).
//  4. Ambil Keycard Gedung F di pos satpam -> buka pintu kaca Gedung F.
//  5. Buka kelas-kelas Gedung F -> temukan kunci motor (F306).
//  6. Naik motor -> bensin habis (dialog) -> pergi ke Lab Terpadu 2.
// Semua dipasang otomatis oleh menu "Tools > The Lab Nightmare > Pasang Alur Cerita" / tombol PASANG.
// ============================================================================================

/// Pintu kaca utama gedung yang terkunci sampai pemain membawa keycard tertentu.
/// Pemain cukup mendekat: kalau punya keycard -> kunci terbuka & pintu geser membuka sendiri.
public class PintuKacaKartu : MonoBehaviour
{
    public PintuInteraktif pintu;
    public string idKartu = "KartuKacaE";
    public string namaKartu = "Keycard Khusus Pintu Kaca Gedung E";
    public string tugasSetelahBuka = "";
    public float jarak = 2.6f;
    [Header("Pertama kali pemain mendekat tanpa keycard (opsional)")]
    [TextArea(1, 3)] public string[] dialogTerkunci;
    public string tugasTerkunci = "";
    bool _sudahDitolak;

    static float _jedaPesan;

    // keycard yang pintunya sudah pernah dicoba pemain tanpa membawa keycard
    static readonly HashSet<string> _ditolak = new HashSet<string>();
    public static bool PernahDitolak(string id) { return !string.IsNullOrEmpty(id) && _ditolak.Contains(id); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatis() { _ditolak.Clear(); }
    void Awake() { _ditolak.Remove(idKartu); }

    void Update()
    {
        if (pintu == null || !pintu.Terkunci || GameManager.SudahBerakhir) return;
        var p = GameObject.FindWithTag("Player");
        if (p == null) return;
        Vector3 d = pintu.PusatDaun - p.transform.position; d.y = 0f;
        if (d.sqrMagnitude > jarak * jarak) return;

        if (ItemCerita.Punya(idKartu))
        {
            pintu.BukaKunci();
            PesanLayar.Tampilkan(namaKartu + " diterima - pintu kaca terbuka", 2.5f, new Color(0.4f, 1f, 0.45f));
            if (!string.IsNullOrEmpty(tugasSetelahBuka)) TugasHUD.Atur(tugasSetelahBuka);
        }
        else
        {
            _ditolak.Add(idKartu);                                 // dicatat: keycard ini sudah dicari pemain
            if (!_sudahDitolak && ((dialogTerkunci != null && dialogTerkunci.Length > 0) || !string.IsNullOrEmpty(tugasTerkunci)))
            {
                _sudahDitolak = true;
                _jedaPesan = Time.unscaledTime + 3f;
                PesanLayar.Tampilkan("Pintu kaca terkunci - butuh " + namaKartu, 2.5f, new Color(1f, 0.6f, 0.35f));
                if (dialogTerkunci != null && dialogTerkunci.Length > 0) DialogPemain.Tampilkan(dialogTerkunci);
                if (!string.IsNullOrEmpty(tugasTerkunci)) TugasHUD.Atur(tugasTerkunci);
            }
            else if (Time.unscaledTime > _jedaPesan)
            {
                _jedaPesan = Time.unscaledTime + 3f;
                PesanLayar.Tampilkan("Pintu kaca terkunci - butuh " + namaKartu, 2.5f, new Color(1f, 0.6f, 0.35f));
            }
        }
    }
}
