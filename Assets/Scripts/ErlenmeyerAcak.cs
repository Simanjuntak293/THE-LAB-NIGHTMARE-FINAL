using System.Collections.Generic;
using UnityEngine;

/// Mengacak erlenmeyer yang muncul setiap kali game dimulai: semua titik bertanda "Lobi" selalu muncul
/// (supaya APAR bisa diisi saat terkurung melawan monster di lobi), lalu 'jumlahAcak' titik lain dipilih acak.
public class ErlenmeyerAcak : MonoBehaviour
{
    [Tooltip("Banyak erlenmeyer acak (selain yang wajib di lobi)")]
    public int jumlahAcak = 6;

    void Awake()
    {
        var wajib = new List<ErlenmeyerItem>();
        var lain = new List<ErlenmeyerItem>();
        foreach (var e in GetComponentsInChildren<ErlenmeyerItem>(true))
            (e.name.Contains("Lobi") ? wajib : lain).Add(e);
        var acak = new System.Random(System.Environment.TickCount);
        for (int i = lain.Count - 1; i > 0; i--) { int j = acak.Next(i + 1); var t = lain[i]; lain[i] = lain[j]; lain[j] = t; }
        foreach (var e in wajib) e.gameObject.SetActive(true);
        for (int i = 0; i < lain.Count; i++) lain[i].gameObject.SetActive(i < jumlahAcak);
    }
}
