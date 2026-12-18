using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;
using GedungE;

/// Video di proyektor kelas Gedung E & F.
/// Kelas diurutkan (E101, E102, ... E307, lalu F101 ... F307) dan video dibagikan berurutan:
/// 1 proyektor = 1 video (tidak ada video kembar). Urutan video diacak SEKALI dengan angka seed tetap,
/// jadi pembagiannya SELALU SAMA setiap kali game dimainkan. 19 video -> 19 kelas Gedung E;
/// setelah video habis, proyektor sisanya (Gedung F) tetap seperti semula (slide "Selamat Datang di Gedung F").
/// - Semua proyektor MATI saat game dimulai. Pemain yang menyalakan proyektor dengan E (layar / badan proyektor);
///   tekan E lagi untuk mematikan (video dijeda).
/// - Video berputar berulang (loop) dan BERSUARA. Suara memakai keluaran langsung (Direct) yang volumenya
///   dihitung sendiri dari jarak pemain ke layar (makin jauh makin pelan, beda lantai = senyap) dan ikut
///   pengaturan Volume game (AudioListener.volume).
/// - Supaya ringan, video baru disiapkan saat proyektor dinyalakan, dan hanya diputar saat pemain dekat.
public class ProyektorVideoAcak : MonoBehaviour
{
    [Tooltip("Video yang dibagikan acak ke proyektor kelas (Assets/Videos/Proyektor)")]
    public VideoClip[] video;

    [Header("Pembagian")]
    [Tooltip("Angka acak tetap: pembagian video ke kelas selalu sama. Ganti angkanya untuk susunan lain.")]
    public int seed = 214;
    [Tooltip("Centang kalau ingin pembagian video berbeda setiap kali Play")]
    public bool acakSetiapMain = false;

    [Header("Pemutaran")]
    [Tooltip("Video diputar jika kamera pemain sejauh ini (meter) dari layar dan di lantai yang sama")]
    public float jarakPutar = 16f;
    [Range(0f, 1f)] public float volume = 0.85f;
    [Tooltip("Jarak suara mulai mengecil / hilang (meter)")]
    public float suaraMin = 2f, suaraMaks = 14f;
    [Tooltip("Resolusi gambar video di layar")]
    public int lebarRT = 768, tinggiRT = 480;
    [Tooltip("Kecerahan video di layar (emission) supaya terlihat di kelas yang gelap")]
    [Range(0f, 2f)] public float kecerahan = 1f;

    class Slot
    {
        public ItemInteraktif proyektor;
        public VideoPlayer pemutar;
        public AudioSource suara;      // tidak dipakai lagi (suara langsung), disimpan agar kompatibel
        public bool disiapkan;
        public Renderer layar;
        public RenderTexture rt;
    }

    readonly List<Slot> _slot = new List<Slot>();

    void Start()
    {
        if (video == null || video.Length == 0) return;

        // semua proyektor kelas (bukan layar anaknya) yang punya layar
#if UNITY_6000_6_OR_NEWER
        var semua = FindObjectsByType<ItemInteraktif>(FindObjectsInactive.Exclude);
#else
        var semua = FindObjectsByType<ItemInteraktif>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
        var proyektor = new List<ItemInteraktif>();
        foreach (var it in semua)
            if (it && it.jenis == ItemInteraktif.Jenis.Proyektor && it.induk == null && it.layar != null) proyektor.Add(it);

        // kelas diurutkan menurut nama ruang (E101..E307, F101..F307); video diurutkan lalu diacak dengan seed tetap
        proyektor.Sort((a, b) => string.CompareOrdinal(Ruang(a), Ruang(b)));
        var klip = new List<VideoClip>();
        foreach (var v in video) if (v) klip.Add(v);
        klip.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        var rng = new System.Random(acakSetiapMain ? System.Environment.TickCount : seed);
        Acak(klip, rng);
        if (acakSetiapMain) Acak(proyektor, rng);

        int n = Mathf.Min(klip.Count, proyektor.Count);
        var log = new System.Text.StringBuilder();
        for (int i = 0; i < n; i++)
        {
            _slot.Add(Siapkan(proyektor[i], klip[i]));
            log.Append("\n  ").Append(Ruang(proyektor[i])).Append(" : ").Append(klip[i].name);
        }
        Debug.Log("[Proyektor Video] " + n + " video dipasang di proyektor kelas:" + log);
    }

    // "Proyektor_E_L1_E101" -> "E101"
    static string Ruang(ItemInteraktif it)
    {
        string n = it.name;
        int i = n.LastIndexOf('_');
        return i >= 0 ? n.Substring(i + 1) : n;
    }

    static void Acak<T>(List<T> l, System.Random rng)
    {
        for (int i = l.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            T t = l[i]; l[i] = l[j]; l[j] = t;
        }
    }

    Slot Siapkan(ItemInteraktif it, VideoClip klip)
    {
        var s = new Slot { proyektor = it, layar = it.layar };

        s.rt = new RenderTexture(lebarRT, tinggiRT, 0) { name = "RT_" + it.name };
        s.rt.Create();
        var aktif = RenderTexture.active; RenderTexture.active = s.rt; GL.Clear(true, true, Color.black); RenderTexture.active = aktif;

        // material layar = salinan material slide, teksturnya diganti gambar video
        var dasar = it.materialNyala ? it.materialNyala : it.layar.sharedMaterial;
        var mat = new Material(dasar) { name = "Layar_Video_" + it.name };
        if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", s.rt); mat.SetColor("_BaseColor", Color.white); }
        if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", s.rt); if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white); }
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", s.rt);
            mat.SetColor("_EmissionColor", Color.white * kecerahan);
        }
        it.materialNyala = mat;            // proyektor nyala -> menampilkan video

        var go = new GameObject("Video_" + klip.name);
        go.transform.SetParent(it.layar.transform, false);

        s.pemutar = go.AddComponent<VideoPlayer>();
        s.pemutar.playOnAwake = false;
        s.pemutar.waitForFirstFrame = true;
        s.pemutar.source = VideoSource.VideoClip;
        s.pemutar.clip = klip;
        s.pemutar.isLooping = true;
        s.pemutar.renderMode = VideoRenderMode.RenderTexture;
        s.pemutar.targetTexture = s.rt;
        s.pemutar.aspectRatio = VideoAspectRatio.FitInside;      // video vertikal tidak gepeng (ada bingkai hitam)
        s.pemutar.skipOnDrop = true;
        // suara: keluaran langsung (paling andal), volume diatur per frame sesuai jarak pemain
        s.pemutar.audioOutputMode = VideoAudioOutputMode.Direct;
        ushort jalur = klip.audioTrackCount;
        s.pemutar.controlledAudioTrackCount = (ushort)Mathf.Max(1, (int)jalur);
        for (ushort k = 0; k < s.pemutar.controlledAudioTrackCount; k++) { s.pemutar.EnableAudioTrack(k, true); s.pemutar.SetDirectAudioVolume(k, 0f); }
        if (jalur == 0) Debug.LogWarning("[Proyektor Video] Video '" + klip.name + "' tidak punya jalur suara (cek Import Audio di Inspector video).");
        s.pemutar.errorReceived += (vp, pesan) => Debug.LogWarning("[Proyektor Video] " + klip.name + ": " + pesan);

        it.Atur(false);                    // proyektor mati di awal: pemain yang menyalakan dengan E
        return s;
    }

    void Update()
    {
        var cam = Camera.main;
        Vector3 posCam = cam ? cam.transform.position : Vector3.zero;
        bool bolehMain = Time.timeScale > 0f && !GameManager.SudahBerakhir;
        float volGlobal = AudioListener.pause ? 0f : AudioListener.volume;

        foreach (var s in _slot)
        {
            if (s.pemutar == null || s.layar == null) continue;
            bool nyala = s.proyektor.aktif;
            // video baru disiapkan saat proyektor pertama kali dinyalakan pemain
            if (nyala && !s.disiapkan) { s.disiapkan = true; s.pemutar.Prepare(); }

            Vector3 p = s.layar.bounds.center;
            Vector3 d = p - posCam;
            bool selantai = cam && Mathf.Abs(d.y) < 3f;
            bool dekat = selantai && d.sqrMagnitude < jarakPutar * jarakPutar;
            bool putar = bolehMain && nyala && dekat;

            if (putar && !s.pemutar.isPlaying) s.pemutar.Play();
            else if (!putar && s.pemutar.isPlaying) s.pemutar.Pause();

            // volume suara menurut jarak (linear antara suaraMin dan suaraMaks)
            float jarak = d.magnitude;
            float v = putar ? volume * Mathf.Clamp01(1f - (jarak - suaraMin) / Mathf.Max(0.01f, suaraMaks - suaraMin)) * volGlobal : 0f;
            for (ushort k = 0; k < s.pemutar.controlledAudioTrackCount; k++) s.pemutar.SetDirectAudioVolume(k, v);

            // sorot cahaya proyektor hanya dinyalakan kalau dekat (hemat lampu)
            if (s.proyektor.sorot) s.proyektor.sorot.enabled = nyala && dekat;
        }
    }

    void OnDestroy()
    {
        foreach (var s in _slot)
            if (s.rt != null) { s.rt.Release(); Destroy(s.rt); }
    }
}
