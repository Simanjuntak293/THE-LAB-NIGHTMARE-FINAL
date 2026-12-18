using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Pertarungan di Lab Terpadu 2:
///  1. Pemain mengambil jeriken bensin di lobi -> monster muncul sambil mengaum, dialog pemain, tugas "kalahkan monster
///     dengan APAR", dinding tak terlihat di pintu kaca lobi (satu-satunya jalan keluar) aktif -> pemain tidak bisa kabur.
///  2. Semua monster tumbang -> dinding tak terlihat nonaktif, tugas kembali ke motor untuk mengisi bensin.
///  3. Isi bensin di motor -> ending victory (MotorCerita) dengan teks keberhasilan.
/// Dipasang oleh "Tools > The Lab Nightmare > Pasang Pertarungan Monster (jeriken)".
public class PertarunganMonster : MonoBehaviour
{
    public string idPemicu = "Bensin";
    public GameObject[] monster;
    public GameObject dindingTakTerlihat;
    [Tooltip("Area di dalam dinding tak terlihat (untuk pesan saat pemain mencoba kabur)")]
    public Bounds area;

    [TextArea(1, 3)] public string dialogJeriken = "Jeriken bensin! Masih ada isinya...";
    [TextArea(1, 3)] public string[] dialogMuncul =
    {
        "...Suara apa itu?",
        "Makhluk apa itu?! Dia keluar dari kegelapan dan menuju ke arahku!",
        "APAR di dinding lobi! Isi dengan cairan dari erlenmeyer, lalu semprotkan ke makhluk itu - tahan KLIK KIRI!",
    };
    public string tugasLawan = "Kalahkan monster dengan APAR! (isi APAR dengan erlenmeyer, tahan Klik Kiri)";
    [TextArea(1, 3)] public string[] dialogMenang =
    {
        "Makhluk itu... lenyap jadi asap.",
        "Cepat kembali ke motor dan isi bensinnya!",
    };
    public string tugasSetelah = "Kembali ke motormu di parkiran dan isi bensinnya.";
    [Tooltip("Tampilkan kalimat pemain saat mendekati dinding tak terlihat (bawaan: mati)")]
    public bool tampilkanPeringatan = false;
    [TextArea(1, 2)] public string pesanTertahan = "Aku tidak bisa kabur sebelum makhluk itu dikalahkan!";

    public enum Tahap { Menunggu, Bertarung, Selesai }
    public Tahap tahap = Tahap.Menunggu;
    public static bool MonsterKalah { get; private set; }

    Transform _pemain; float _pesanLagi, _cekLagi;
    readonly HashSet<MonsterNyawa> _hidup = new HashSet<MonsterNyawa>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatis() { MonsterKalah = false; }

    void Awake()
    {
        MonsterKalah = false;
        foreach (var m in monster) if (m) m.SetActive(false);
        if (dindingTakTerlihat) dindingTakTerlihat.SetActive(false);
    }

    void Start()
    {
        // dialog jeriken: hanya kalimat pertama (sisanya diganti dialog kemunculan monster)
        foreach (var ic in FindObjectsByType<ItemCerita>(FindObjectsSortMode.None))
            if (ic.id == idPemicu) { ic.dialogDidapat = new[] { dialogJeriken }; ic.tugasBerikutnya = ""; }
        MonsterNyawa.SaatMati += SaatMonsterMati;
    }

    void OnDestroy() { MonsterNyawa.SaatMati -= SaatMonsterMati; }

    void Update()
    {
        if (tahap == Tahap.Menunggu && ItemCerita.Punya(idPemicu)) Mulai();
        if (tahap == Tahap.Bertarung && tampilkanPeringatan) PeringatanKabur();
    }

    void Mulai()
    {
        tahap = Tahap.Bertarung;
        var p = GameObject.FindWithTag("Player"); if (p) _pemain = p.transform;
        if (dindingTakTerlihat) dindingTakTerlihat.SetActive(true);
        _hidup.Clear();
        foreach (var m in monster)
        {
            if (!m) continue;
            m.SetActive(true);
            var n = m.GetComponent<MonsterNyawa>() ?? m.AddComponent<MonsterNyawa>();
            n.tampilBar = true;
            _hidup.Add(n);
            var ai = m.GetComponent<SatpamAI>();
            if (ai)
            {
                ai.bisaMengaum = true;
                if (_pemain) ai.Curiga(_pemain.position);         // langsung bergerak ke arah pemain (sambil mengaum)
                ai.Mengaum(1f, false);                            // pastikan auman terdengar saat muncul (tidak dobel: ada jeda)
            }
        }
        DialogPemain.Tampilkan(dialogMuncul);
        TugasHUD.Atur(tugasLawan);
        if (_hidup.Count == 0) Selesai();
    }

    void SaatMonsterMati(MonsterNyawa n)
    {
        if (tahap != Tahap.Bertarung) return;
        _hidup.Remove(n);
        if (_hidup.All(x => !x || x.Mati)) Selesai();
    }

    void Selesai()
    {
        tahap = Tahap.Selesai;
        MonsterKalah = true;
        if (dindingTakTerlihat) dindingTakTerlihat.SetActive(false);
        DialogPemain.Tampilkan(dialogMenang);
        TugasHUD.Atur(tugasSetelah);
    }

    Collider[] _kolDinding;
    void PeringatanKabur()
    {
        if (!_pemain || Time.time < _cekLagi || !dindingTakTerlihat) return;
        _cekLagi = Time.time + 0.4f;
        if (_kolDinding == null) _kolDinding = dindingTakTerlihat.GetComponentsInChildren<Collider>(true);
        Vector3 q = _pemain.position + Vector3.up;
        float dekat = float.MaxValue;
        foreach (var c in _kolDinding) if (c && c.enabled) dekat = Mathf.Min(dekat, Vector3.Distance(c.ClosestPoint(q), q));
        if (dekat < 1.6f && Time.time >= _pesanLagi)
        {
            _pesanLagi = Time.time + 7f;
            DialogPemain.Tampilkan(new[] { pesanTertahan });
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.6f);
        Gizmos.DrawWireCube(area.center, area.size);
    }
}

/// Teks keberhasilan di layar Victory (mengisi teks VictoryPanel milik GameManager, atau layar sendiri bila tidak ada).
public static class TeksKemenangan
{
    public static void Tampilkan(string judul, string isi)
    {
        var gm = GameManager.Instance;
        var panel = gm ? gm.victoryPanel : null;
        if (panel)
        {
            var teks = panel.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)
                            .Where(t => t.GetComponentInParent<UnityEngine.UI.Button>(true) == null).ToList();
            if (teks.Count >= 2) { teks[0].text = judul; teks[1].text = isi; return; }
            if (teks.Count == 1) { teks[0].text = judul + "\n\n<size=55%>" + isi + "</size>"; return; }
        }
        var go = new GameObject("LayarKemenangan");
        var l = go.AddComponent<LayarKemenangan>(); l.judul = judul; l.isi = isi;
    }
}

public class LayarKemenangan : MonoBehaviour
{
    public string judul, isi;
    GUIStyle _j, _i, _b;
    void OnGUI()
    {
        if (_j == null)
        {
            _j = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            _i = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true };
            _b = new GUIStyle(GUI.skin.button);
        }
        int fs = Mathf.Max(14, Screen.height / 34);
        _j.fontSize = fs * 2; _i.fontSize = fs; _b.fontSize = fs;
        _j.normal.textColor = new Color(1f, 0.86f, 0.35f); _i.normal.textColor = Color.white;
        GUI.color = new Color(0f, 0f, 0f, 0.82f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        float w = Screen.width * 0.7f, x = (Screen.width - w) / 2f;
        GUI.Label(new Rect(x, Screen.height * 0.18f, w, fs * 5f), judul, _j);
        GUI.Label(new Rect(x, Screen.height * 0.38f, w, Screen.height * 0.3f), isi, _i);
        float bw = fs * 9f, bh = fs * 2.2f, y = Screen.height * 0.74f;
        if (GUI.Button(new Rect(Screen.width / 2f - bw - 10f, y, bw, bh), "Main Lagi", _b)) { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
        if (GUI.Button(new Rect(Screen.width / 2f + 10f, y, bw, bh), "Menu Utama", _b))
        { Time.timeScale = 1f; SceneManager.LoadScene(GameManager.Instance ? GameManager.Instance.namaSceneMenu : "menu"); }
    }
}
