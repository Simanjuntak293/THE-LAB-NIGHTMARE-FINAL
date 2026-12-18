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

/// Motor milik pemain di parkiran: belum punya kunci -> dialog kunci hilang; sudah punya -> bensin habis.
public class MotorCerita : MonoBehaviour, IInteractable
{
    public string idKunci = "KunciMotor";
    [TextArea(1, 3)] public string[] dialogTanpaKunci =
    {
        "Akhirnya keluar juga... tinggal pulang naik motor.",
        "Lho? Kunci motorku mana?!",
        "Tadi siang aku kuliah di Gedung F... pasti jatuh di salah satu kelas di sana.",
        "Gedung F juga pasti dikunci. Keycard cadangannya biasanya ada di pos satpam.",
    };
    public string tugasTanpaKunci = "Ambil Keycard Gedung F di pos satpam.";
    [TextArea(1, 3)] public string[] dialogBensinHabis =
    {
        "Akhirnya... ayo pulang.",
        "...Kenapa nggak mau nyala?",
        "Sial, bensinnya habis! Jarumnya mentok di E.",
        "Di Lab Terpadu 2 ada genset... pasti ada jeriken bensin di sana. Aku harus ke Lab Terpadu 2.",
    };
    public string tugasBensinHabis = "Pergi ke Lab Terpadu 2 untuk mencari bensin.";
    public string idBensin = "Bensin";
    [TextArea(1, 3)] public string[] dialogIsiBensin =
    {
        "Bensinnya kuisi... semoga cukup sampai rumah.",
        "Motornya menyala! Akhirnya...",
        "Ayo pergi dari kampus ini sebelum satpam itu menemukanku.",
    };
    [Header("Teks keberhasilan di layar Victory")]
    public string judulMenang = "VICTORY: SELAMAT DARI KAMPUS!";
    [TextArea(2, 5)] public string teksMenang = "Kamu berhasil mengalahkan monster di Lab Terpadu 2 dengan APAR, mengisi bensin, dan melaju pulang meninggalkan kampus ITK.\nMalam yang panjang itu akhirnya berakhir... untuk sekarang.";
    [TextArea(2, 5)] public string teksMenangTanpaMonster = "Kamu berhasil mendapatkan bensin dari Lab Terpadu 2, mengisi motor, dan melaju pulang meninggalkan kampus ITK.\nMalam yang panjang itu akhirnya berakhir... untuk sekarang.";
    [Tooltip("Detik setelah dialog isi bensin sebelum layar kemenangan muncul")]
    public float jedaMenang = 9f;
    static bool _menuju;                 // dibagi semua MotorCerita di motor yang sama (akar + pemicu)
    static bool _infoBensinSiap;         // pesan "bensin habis" baru muncul setelah dialog bensin habis selesai

    public static bool BensinHabis { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatisCerita() { BensinHabis = false; _menuju = false; _infoBensinSiap = false; }
    void Awake() { BensinHabis = false; _menuju = false; _infoBensinSiap = false; }

    // ---------------------------------------------------------------- pengaman: motor pemain selalu ada
    // Kalau scene tersimpan tanpa MotorCerita (mis. motor parkir dibuat ulang setelah alur cerita dipasang),
    // saat game dimulai motor terdekat dari pintu kaca utama Gedung E otomatis dijadikan motor pemain.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void DaftarPengaman()
    {
        SceneManager.sceneLoaded -= SaatSceneDimuat;
        SceneManager.sceneLoaded += SaatSceneDimuat;
    }

    static void SaatSceneDimuat(Scene scene, LoadSceneMode mode)
    {
        if (Object.FindObjectsByType<MotorCerita>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0) return;
        Transform pintu = null; var motor = new List<Transform>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (t.name == "PintuGeser_E_Utama_A") pintu = t;
            else if (t.name.StartsWith("Motor_") && t.Find("Visual") != null && int.TryParse(t.name.Substring(6), out _)) motor.Add(t);
        }
        if (pintu == null || motor.Count == 0) return;          // bukan scene game
        Transform pilih = null; float jarak = float.MaxValue;
        foreach (var m in motor)
        {
            float d = (m.position - pintu.position).sqrMagnitude;
            if (d < jarak) { jarak = d; pilih = m; }
        }
        PasangPada(pilih);
        Debug.Log("[Alur Cerita] Motor pemain dipasang otomatis: " + pilih.name);
    }

    /// Jadikan motor ini motor pemain: script di akar motor (collider motor langsung bisa dibidik)
    /// + kotak pemicu seukuran motor supaya bagian mana pun yang dibidik memunculkan "Tekan E".
    public static MotorCerita PasangPada(Transform motor)
    {
        var mc = motor.GetComponent<MotorCerita>();
        if (!mc) mc = motor.gameObject.AddComponent<MotorCerita>();
        if (motor.Find("Interaksi_Motor_Pemain") == null)
        {
            var rs = motor.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var g = new GameObject("Interaksi_Motor_Pemain");
                g.layer = motor.gameObject.layer;
                g.transform.SetParent(motor, false);
                var bc = g.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.center = g.transform.InverseTransformPoint(b.center);
                var uk = g.transform.InverseTransformVector(b.size);
                bc.size = new Vector3(Mathf.Abs(uk.x), Mathf.Abs(uk.y), Mathf.Abs(uk.z)) + Vector3.one * 0.1f;
                g.AddComponent<MotorCerita>();
            }
        }
        return mc;
    }

    System.Collections.IEnumerator Menang()
    {
        yield return new WaitForSecondsRealtime(jedaMenang);
        if (!GameManager.SudahBerakhir && GameManager.Instance != null)
        {
            GameManager.Instance.TriggerVictory();
            TeksKemenangan.Tampilkan(judulMenang, PertarunganMonster.MonsterKalah ? teksMenang : teksMenangTanpaMonster);
        }
    }

    // tugas & keterangan "bensin habis" baru tampil setelah semua kalimat dialog bensin habis selesai
    static IEnumerator SetelahDialogBensin(string tugas)
    {
        yield return null;
        float batas = Time.unscaledTime + 40f;
        while (DialogPemain.SedangBerjalan && Time.unscaledTime < batas) yield return null;
        yield return new WaitForSecondsRealtime(0.3f);
        _infoBensinSiap = true;
        if (!string.IsNullOrEmpty(tugas)) TugasHUD.Atur(tugas);
    }

    public string GetInteractPrompt()
    {
        if (BensinHabis && ItemCerita.Punya(idBensin)) return _menuju ? "" : "Tekan E untuk mengisi bensin dan pulang";
        if (BensinHabis) return _infoBensinSiap ? "Bensin habis - cari bensin di Lab Terpadu 2" : "";
        return "Tekan E untuk naik motor";
    }

    public void Interact()
    {
        if (BensinHabis)
        {
            if (ItemCerita.Punya(idBensin))
            {
                if (_menuju) return;
                _menuju = true;
                DialogPemain.Tampilkan(dialogIsiBensin);
                TugasHUD.Atur("Pulang naik motor!");
                StartCoroutine(Menang());
                return;
            }
            if (!_infoBensinSiap) return;                         // dialog bensin habis masih berjalan
            DialogPemain.Tampilkan(new[] { "Bensinnya kosong... aku harus ke Lab Terpadu 2 dulu." });
            return;
        }
        if (!ItemCerita.Punya(idKunci))
        {
            DialogPemain.Tampilkan(dialogTanpaKunci);
            TugasHUD.Atur(tugasTanpaKunci);
        }
        else
        {
            BensinHabis = true;
            _infoBensinSiap = false;
            DialogPemain.Tampilkan(dialogBensinHabis);
            TugasHUD.Pastikan().StartCoroutine(SetelahDialogBensin(tugasBensinHabis));
        }
    }
}
