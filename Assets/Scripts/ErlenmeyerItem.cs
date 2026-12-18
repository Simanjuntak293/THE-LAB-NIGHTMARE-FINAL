using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;

/// Erlenmeyer berisi cairan pemadam di sekitar Lab Terpadu 2. Tekan E untuk mengambil.
/// APAR hanya bisa diisi dengan cairan dari erlenmeyer (lihat AparPemain): satu erlenmeyer = 'isiDetik' detik semprotan.
/// Kalau belum membawa APAR, erlenmeyer disimpan dan otomatis dituang saat APAR diambil.
/// Selain lewat Interactor (raycast), erlenmeyer juga bisa diambil cukup dengan MEMBIDIKNYA dari dekat:
/// botolnya kecil dan sering terhalang rak kaca / collider lain, jadi raycast biasa kadang meleset.
/// Dipasang otomatis oleh "Tools > The Lab Nightmare > Pasang Lab Terpadu 2" (model: tall potion.obj).
public class ErlenmeyerItem : MonoBehaviour, IInteractable
{
    [Tooltip("Lama semprotan APAR (detik) dari satu erlenmeyer")]
    public float isiDetik = 4f;
    [Tooltip("Ikut menambah hitungan 'item didapat' (1 per erlenmeyer)")]
    public bool hitungItemDidapat = true;
    [Tooltip("Jarak maksimal (m) untuk mengambil dengan membidik")]
    public float jarakAmbil = 2.6f;
    [Tooltip("Sudut bidik maksimal (derajat) dari tengah layar")]
    public float sudutBidik = 9f;

    const string PROMPT = "Tekan E untuk mengambil Erlenmeyer (cairan pemadam)";
    static readonly List<ErlenmeyerItem> _aktif = new List<ErlenmeyerItem>();
    static ErlenmeyerItem _dibidik;
    static int _frameCek = -1, _frameAmbil = -1;
    static TMP_Text _prompt; static bool _promptDicari, _promptDariSaya;

    public string GetInteractPrompt() { return PROMPT; }

    public void Interact()
    {
        if (_frameAmbil == Time.frameCount || !gameObject.activeInHierarchy) return;     // cegah terambil dua kali
        _frameAmbil = Time.frameCount;
        AparPemain.TambahErlenmeyer(isiDetik);
        if (hitungItemDidapat && GameManager.Instance != null) GameManager.Instance.AddSpidol();   // 1 erlenmeyer = +1 item didapat
        if (_dibidik == this) _dibidik = null;
        SembunyikanPrompt();
        gameObject.SetActive(false);
    }

    void OnEnable() { if (!_aktif.Contains(this)) _aktif.Add(this); }
    void OnDisable() { _aktif.Remove(this); if (_dibidik == this) { _dibidik = null; SembunyikanPrompt(); } }

    void Update()
    {
        if (_frameCek == Time.frameCount) return;            // cukup satu erlenmeyer yang menghitung per frame
        _frameCek = Time.frameCount;
        _dibidik = CariDibidik();
        if (_dibidik != null)
        {
            TampilkanPrompt();
            if (TombolE()) _dibidik.Interact();
        }
        else SembunyikanPrompt();
    }

    // ---------------------------------------------------------------- prompt (teks "Tekan E" milik Interactor)
    static TMP_Text Prompt()
    {
        if (_prompt || _promptDicari) return _prompt;
        _promptDicari = true;
        var it = Object.FindAnyObjectByType<Interactor>();
        var f = typeof(Interactor).GetField("promptText", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (it && f != null) _prompt = f.GetValue(it) as TMP_Text;
        return _prompt;
    }

    static void TampilkanPrompt()
    {
        var p = Prompt(); if (!p) return;
        if (p.gameObject.activeSelf && p.text != PROMPT) return;   // sedang dipakai item lain
        p.text = PROMPT; p.gameObject.SetActive(true); _promptDariSaya = true;
    }

    static void SembunyikanPrompt()
    {
        if (!_promptDariSaya) return;
        _promptDariSaya = false;
        var p = Prompt();
        if (p && p.text == PROMPT) p.gameObject.SetActive(false);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatis() { _aktif.Clear(); _dibidik = null; _prompt = null; _promptDicari = false; _promptDariSaya = false; }

    // ---------------------------------------------------------------- bidikan
    static bool BolehAmbil()
    {
        if (Time.timeScale <= 0f || GameManager.SudahBerakhir) return false;
        if (NoteInteractable.SedangMembaca || KeypadHUD.SedangTerbuka) return false;
        var p = GameObject.FindWithTag("Player");
        return p != null && p.activeInHierarchy;
    }

    static ErlenmeyerItem CariDibidik()
    {
        var cam = Camera.main;
        if (cam == null || !BolehAmbil()) return null;
        if (_prompt == null) _promptDicari = false;           // scene baru -> cari teks prompt lagi
        Vector3 o = cam.transform.position, f = cam.transform.forward;
        ErlenmeyerItem terbaik = null; float sudutTerbaik = float.MaxValue;
        foreach (var e in _aktif)
        {
            if (!e) continue;
            Vector3 pusat = e.Pusat();
            Vector3 d = pusat - o; float jarak = d.magnitude;
            if (jarak > e.jarakAmbil || jarak < 0.05f) continue;
            float sudut = Vector3.Angle(f, d);
            if (sudut > e.sudutBidik || sudut >= sudutTerbaik) continue;
            if (!e.Terlihat(o, d, jarak)) continue;
            terbaik = e; sudutTerbaik = sudut;
        }
        return terbaik;
    }

    Vector3 Pusat()
    {
        var c = GetComponent<Collider>();
        return c ? c.bounds.center : transform.position;
    }

    /// Tidak terhalang dinding/meja padat. Kaca, pemicu (trigger), pemain, dan erlenmeyer ini sendiri diabaikan.
    bool Terlihat(Vector3 o, Vector3 d, float jarak)
    {
        Vector3 pusat = Pusat();
        var hits = Physics.RaycastAll(o, d / jarak, jarak - 0.05f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var h in hits)
        {
            var t = h.collider.transform;
            if (t == transform || t.IsChildOf(transform)) continue;
            if (h.collider.CompareTag("Player") || h.collider.GetComponentInParent<CharacterController>() != null) continue;
            string n = t.name.ToLowerInvariant();
            if (n.Contains("kaca") || n.Contains("glass")) continue;
            if ((h.point - pusat).sqrMagnitude < 0.3f * 0.3f) continue;     // benda tepat di sekitar botol (meja, alat lab)
            return false;
        }
        return true;
    }

    static bool TombolE()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        return k != null && k.eKey.wasPressedThisFrame;
    }
}
