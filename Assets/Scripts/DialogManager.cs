using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// Satu-satunya tempat kalimat dialog tampil (teks miring di bawah layar).
/// Semua kalimat MENGANTRE: kalimat baru tidak menimpa kalimat yang sedang tampil, tapi menunggu gilirannya.
/// Pesan singkat lain (item didapat, tugas baru, pintu terkunci) juga ikut antrean ini lewat PesanLayar,
/// jadi tidak ada dua teks yang saling bertumpuk.
public class DialogManager : MonoBehaviour
{
    public static DialogManager Instance { get; private set; }

    [Header("Referensi UI")]
    public TextMeshProUGUI teksDialogUI;

    [Header("Pengaturan Default Ketikan")]
    public float kecepatanKetik = 0.035f;
    public float durasiTampil = 3.5f;

    [Header("Antrean")]
    [Tooltip("Kalau antrean menumpuk lebih dari ini, kalimat berikutnya ditampilkan lebih singkat supaya tidak tertinggal")]
    public int batasAntreanPanjang = 3;

    struct Baris { public string teks; public float durasi; public float jedaAwal; }

    readonly Queue<Baris> _antrean = new Queue<Baris>();
    Coroutine _rutinDialogAktif;
    string _sedangTampil = "";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (teksDialogUI != null)
        {
            teksDialogUI.text = "";
            teksDialogUI.richText = true;
            teksDialogUI.gameObject.SetActive(false);
        }
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    /// true selama masih ada kalimat yang tampil / mengantre
    public bool SedangBerjalan { get { return _rutinDialogAktif != null; } }

    public void TampilkanSatuKalimat(string kalimat, float durasiKustom = -1f)
    {
        TampilkanDialog(new string[] { kalimat }, 0f, durasiKustom);
    }

    /// Menambahkan kalimat-kalimat ke antrean (tidak memotong kalimat yang sedang tampil).
    public void TampilkanDialog(string[] daftarKalimat, float jedaAwal = 0f, float durasiKustom = -1f)
    {
        if (teksDialogUI == null || daftarKalimat == null || daftarKalimat.Length == 0) return;
        float lamaTampil = durasiKustom > 0f ? durasiKustom : durasiTampil;
        bool pertama = true;
        foreach (var k in daftarKalimat)
        {
            if (string.IsNullOrEmpty(k)) continue;
            Antre(k, lamaTampil, pertama ? jedaAwal : 0f);
            pertama = false;
        }
    }

    /// Satu kalimat masuk antrean. Kalimat yang sama persis dengan yang sedang tampil / sudah mengantre diabaikan.
    public void Antre(string teks, float durasi, float jedaAwal = 0f)
    {
        if (teksDialogUI == null || string.IsNullOrEmpty(teks)) return;
        if (teks == _sedangTampil) return;
        foreach (var b in _antrean) if (b.teks == teks) return;
        _antrean.Enqueue(new Baris { teks = teks, durasi = durasi > 0f ? durasi : durasiTampil, jedaAwal = jedaAwal });
        if (_rutinDialogAktif == null) _rutinDialogAktif = StartCoroutine(ProsesAntrean());
    }

    /// Mengosongkan antrean dan menyembunyikan teks (dipakai saat game berakhir).
    public void Bersihkan()
    {
        _antrean.Clear();
        if (_rutinDialogAktif != null) { StopCoroutine(_rutinDialogAktif); _rutinDialogAktif = null; }
        _sedangTampil = "";
        if (teksDialogUI != null) { teksDialogUI.text = ""; teksDialogUI.gameObject.SetActive(false); }
    }

    // teks disembunyikan sementara saat intro / catatan / keypad tampil, supaya tidak tertimpa UI lain
    static bool HarusDisembunyikan()
    {
        return NoteInteractable.SedangMembaca || KeypadHUD.SedangTerbuka || IntroTertidur.SedangBerjalan;
    }

    IEnumerator ProsesAntrean()
    {
        while (_antrean.Count > 0)
        {
            if (GameManager.SudahBerakhir) { Bersihkan(); yield break; }

            var b = _antrean.Dequeue();
            if (b.jedaAwal > 0f) yield return new WaitForSeconds(b.jedaAwal);
            while (HarusDisembunyikan()) { teksDialogUI.gameObject.SetActive(false); yield return null; }

            _sedangTampil = b.teks;
            teksDialogUI.gameObject.SetActive(true);
            teksDialogUI.text = b.teks;
            teksDialogUI.ForceMeshUpdate();
            int total = teksDialogUI.textInfo.characterCount;   // huruf saja, tag warna tidak dihitung

            // efek mengetik huruf demi huruf
            for (int i = 0; i <= total; i++)
            {
                teksDialogUI.maxVisibleCharacters = i;
                yield return new WaitForSeconds(kecepatanKetik);
                while (HarusDisembunyikan()) { teksDialogUI.gameObject.SetActive(false); yield return null; }
                teksDialogUI.gameObject.SetActive(true);
            }
            teksDialogUI.maxVisibleCharacters = 99999;

            float lama = _antrean.Count >= batasAntreanPanjang ? Mathf.Min(b.durasi, 1.6f) : b.durasi;
            float t = 0f;
            while (t < lama)
            {
                if (GameManager.SudahBerakhir) { Bersihkan(); yield break; }
                if (HarusDisembunyikan()) teksDialogUI.gameObject.SetActive(false);
                else { teksDialogUI.gameObject.SetActive(true); t += Time.deltaTime; }
                yield return null;
            }
            _sedangTampil = "";
        }

        teksDialogUI.text = "";
        teksDialogUI.gameObject.SetActive(false);
        _rutinDialogAktif = null;
    }
}
