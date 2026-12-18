using System.Collections.Generic;
using UnityEngine;

/// Suara langkah kaki dari rekaman asli "Footsteps Male" - u_xg7ssi08yr (Pixabay).
/// File mp3 di Assets/Resources/SuaraAsli/ dipakai apa adanya; saat game berjalan rekaman berisi 8 langkah itu
/// dipisah (di memori) menjadi 8 potongan, lalu tiap langkah memutar satu potongan acak.
public static class SuaraLangkahAsli
{
    const string BERKAS = "SuaraAsli/u_xg7ssi08yr-footsteps-male-362053";
    // awal tiap langkah di dalam rekaman (detik)
    static readonly float[] AWAL = { 0.32f, 0.87f, 1.36f, 1.87f, 2.36f, 2.91f, 3.38f, 3.90f };
    const float SEBELUM = 0.03f, PANJANG = 0.40f;

    static AudioClip[] _potong;
    static bool _dicoba;
    static int _terakhir = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatis() { _potong = null; _dicoba = false; _terakhir = -1; }

    public static bool Ada { get { Siapkan(); return _potong != null && _potong.Length > 0; } }

    /// Satu potongan langkah acak (tidak sama dengan sebelumnya). null kalau file tidak ada.
    public static AudioClip Acak()
    {
        Siapkan();
        if (_potong == null || _potong.Length == 0) return null;
        int i = Random.Range(0, _potong.Length);
        if (_potong.Length > 1 && i == _terakhir) i = (i + 1) % _potong.Length;
        _terakhir = i;
        return _potong[i];
    }

    static void Siapkan()
    {
        if (_dicoba) return;
        _dicoba = true;
        var c = Resources.Load<AudioClip>(BERKAS);
        if (!c) { Debug.LogWarning("[Langkah] File " + BERKAS + " tidak ditemukan di Resources."); return; }
        if (c.loadState != AudioDataLoadState.Loaded) c.LoadAudioData();
        int ch = c.channels, hz = c.frequency;
        var data = new float[c.samples * ch];
        if (!c.GetData(data, 0)) { Debug.LogWarning("[Langkah] Rekaman langkah tidak bisa dibaca (atur Load Type = Decompress On Load)."); return; }
        var hasil = new List<AudioClip>();
        for (int k = 0; k < AWAL.Length; k++)
        {
            int s0 = Mathf.Max(0, Mathf.RoundToInt((AWAL[k] - SEBELUM) * hz));
            int s1 = Mathf.Min(c.samples, Mathf.RoundToInt((AWAL[k] + PANJANG) * hz));
            int n = s1 - s0; if (n <= 0) continue;
            var p = new float[n * ch];
            System.Array.Copy(data, s0 * ch, p, 0, n * ch);
            int pudar = Mathf.Min(n, Mathf.RoundToInt(0.06f * hz));        // ujung dipudarkan supaya tidak "klik"
            for (int i = 0; i < pudar; i++)
            {
                float g = (float)i / pudar;
                for (int j = 0; j < ch; j++) p[(n - 1 - i) * ch + j] *= g;
            }
            var klip = AudioClip.Create("Langkah_" + (k + 1), n, ch, hz, false);
            klip.SetData(p, 0);
            hasil.Add(klip);
        }
        _potong = hasil.ToArray();
    }
}
