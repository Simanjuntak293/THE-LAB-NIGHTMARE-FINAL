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

/// Item cerita yang bisa diambil (laptop, keycard, kunci motor). "item didapat" ikut bertambah.
public class ItemCerita : MonoBehaviour, IInteractable
{
    public string id = "Laptop";
    public string namaItem = "Laptop";
    [TextArea(1, 3)] public string[] dialogDidapat;
    [Tooltip("Tugas berikutnya yang tampil di atas layar setelah item diambil")]
    public string tugasBerikutnya = "";
    [Tooltip("Dipakai sebagai pengganti tugasBerikutnya kalau motor sudah kehabisan bensin (kosong = tidak dipakai)")]
    public string tugasJikaBensinHabis = "";
    [Header("Kondisi khusus (opsional)")]
    [Tooltip("Dialog pengganti kalau motor sudah kehabisan bensin dan pemain belum mencoba pintu yang butuh item ini")]
    [TextArea(1, 3)] public string[] dialogJikaBensinHabis;
    [Tooltip("Dialog pengganti kalau pemain SUDAH mencoba pintu kaca yang butuh item ini (mis. sudah ke Lab Terpadu 2 duluan)")]
    [TextArea(1, 3)] public string[] dialogJikaPintuDitolak;
    public string tugasJikaPintuDitolak = "";
    public bool hitungItemDidapat = true;

    // Teks bawaan Keycard Lab Terpadu 2 (dipakai kalau kolom di Inspector masih kosong)
    static readonly string[] KARTU_LAB_DITOLAK =
    {
        "Ini dia! Keycard Lab Terpadu 2... ternyata tertinggal di meja dosen lantai 2.",
        "Sekarang pintu kaca lobi Lab Terpadu 2 bisa kubuka. Ayo kembali ke sana!",
    };
    static readonly string[] KARTU_LAB_BENSIN =
    {
        "Keycard Lab Terpadu 2? Kenapa ada di meja dosen sini...",
        "Kebetulan, aku memang harus ke Lab Terpadu 2 cari bensin. Pasti keycard ini berguna.",
    };
    const string TUGAS_KARTU_LAB = "Kembali ke Lab Terpadu 2 dan buka pintu kaca lobinya dengan keycard.";

    static readonly HashSet<string> _dimiliki = new HashSet<string>();
    public static bool Punya(string id) { return !string.IsNullOrEmpty(id) && _dimiliki.Contains(id); }
    public static void Tambah(string id) { if (!string.IsNullOrEmpty(id)) _dimiliki.Add(id); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatisCerita()
    {
        _dimiliki.Clear();
        SceneManager.sceneLoaded -= SaatSceneDimuat;
        SceneManager.sceneLoaded += SaatSceneDimuat;
    }
    static void SaatSceneDimuat(Scene s, LoadSceneMode m) { if (m == LoadSceneMode.Single) _dimiliki.Clear(); }

    public string GetInteractPrompt() { return "Tekan E untuk mengambil " + namaItem; }

    public void Interact()
    {
        Tambah(id);
        if (hitungItemDidapat && GameManager.Instance != null) GameManager.Instance.AddSpidol();
        PesanLayar.Tampilkan(namaItem + " didapat!", 2.5f, new Color(1f, 0.9f, 0.5f));
        bool kartuLab = id == "KartuLab";
        string[] dialog = dialogDidapat;
        string tugas = MotorCerita.BensinHabis && !string.IsNullOrEmpty(tugasJikaBensinHabis) ? tugasJikaBensinHabis : tugasBerikutnya;
        if (PintuKacaKartu.PernahDitolak(id))
        {
            // kondisi 2: pemain sudah ke pintu kaca (mis. Lab Terpadu 2) lebih dulu, baru menemukan keycard-nya
            dialog = Ada(dialogJikaPintuDitolak) ? dialogJikaPintuDitolak : (kartuLab ? KARTU_LAB_DITOLAK : dialog);
            if (!string.IsNullOrEmpty(tugasJikaPintuDitolak)) tugas = tugasJikaPintuDitolak;
            else if (kartuLab) tugas = TUGAS_KARTU_LAB;
        }
        else if (MotorCerita.BensinHabis)
        {
            dialog = Ada(dialogJikaBensinHabis) ? dialogJikaBensinHabis : (kartuLab ? KARTU_LAB_BENSIN : dialog);
            if (kartuLab && string.IsNullOrEmpty(tugas)) tugas = TUGAS_KARTU_LAB;
        }
        if (Ada(dialog)) DialogPemain.Tampilkan(dialog);
        if (!string.IsNullOrEmpty(tugas)) TugasHUD.Atur(tugas);
        Destroy(gameObject);
    }

    static bool Ada(string[] a) { return a != null && a.Length > 0; }
}
