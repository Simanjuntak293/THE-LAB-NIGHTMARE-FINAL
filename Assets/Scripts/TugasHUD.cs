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

/// Dialog/perkataan pemain. Memakai DialogManager milik game (teks diketik) kalau ada di scene.
public static class DialogPemain
{
    public static void Tampilkan(string[] baris)
    {
        if (baris == null || baris.Length == 0) return;
        if (DialogManager.Instance != null) { DialogManager.Instance.TampilkanDialog(baris); return; }
        TugasHUD.Pastikan().StartCoroutine(Urutan(baris));                 // cadangan: pesan di layar satu per satu
    }

    static int _cadanganAktif;

    /// true selama dialog pemain masih tampil / mengantre
    public static bool SedangBerjalan
    {
        get { return DialogManager.Instance != null ? DialogManager.Instance.SedangBerjalan : _cadanganAktif > 0; }
    }

    static IEnumerator Urutan(string[] baris)
    {
        _cadanganAktif++;
        try
        {
            foreach (var b in baris)
            {
                PesanLayar.Tampilkan(b, 3.2f);
                yield return new WaitForSecondsRealtime(3.4f);
            }
        }
        finally { _cadanganAktif--; }
    }
}

/// Tugas (objektif) yang sedang aktif, tampil kecil di atas tengah layar.
public class TugasHUD : MonoBehaviour
{
    static TugasHUD _ini;
    string _tugas = "";
    float _sorotHingga;
    GUIStyle _gaya;

    public static string Sekarang { get { return _ini != null ? _ini._tugas : ""; } }

    public static TugasHUD Pastikan()
    {
        if (_ini == null) _ini = new GameObject("TugasHUD").AddComponent<TugasHUD>();   // ikut scene: hilang saat restart
        return _ini;
    }

    public static void Atur(string tugas)
    {
        var t = Pastikan();
        if (t._tugas == tugas) return;
        t._tugas = tugas;
        t._sorotHingga = Time.unscaledTime + 2.5f;
        PesanLayar.Tampilkan("TUGAS BARU: " + tugas, 3.5f, new Color(1f, 0.9f, 0.5f));
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(_tugas)) return;
        if (GameManager.SudahBerakhir || NoteInteractable.SedangMembaca || KeypadHUD.SedangTerbuka || Time.timeScale == 0f) return;
        if (_gaya == null) _gaya = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        int uk = Mathf.Max(13, Screen.height / 52);
        _gaya.fontSize = uk;
        bool sorot = Time.unscaledTime < _sorotHingga && Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.6f;
        _gaya.normal.textColor = sorot ? new Color(1f, 0.85f, 0.3f) : Color.white;
        string isi = "TUGAS:  " + _tugas;
        float lebar = Mathf.Min(Screen.width * 0.6f, _gaya.CalcSize(new GUIContent(isi)).x + 30f);
        float tinggi = _gaya.CalcHeight(new GUIContent(isi), lebar) + 8f;
        GUI.Box(new Rect((Screen.width - lebar) * 0.5f, Screen.height * 0.02f, lebar, tinggi), isi, _gaya);
    }
}
