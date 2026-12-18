using UnityEngine;
using UnityEngine.SceneManagement;

/// EDISI PREMIUM (versi berbayar di itch.io).
/// Build premium dibuat lewat "Tools > The Lab Nightmare > Build Premium (itch.io)" yang menambahkan simbol
/// EDISI_PREMIUM. Build gratis tidak punya simbol itu, jadi fitur premium tidak bisa diaktifkan di versi gratis.
/// Di Editor bisa diuji lewat menu "Tools > The Lab Nightmare > Uji Edisi Premium di Editor".
///
/// Fitur premium:
///  - Kebal jatuh: jatuh dari lantai 3 pun tidak terluka.
///  - Kebal satpam: ditangkap satpam tidak mengurangi darah (monster tetap berbahaya).
///  - Bebas membawa lebih banyak item: mulai permainan sudah membawa 4 erlenmeyer (bonus)
///    dan kapasitas APAR 2x (bisa menampung 4 erlenmeyer).
///  - Lencana "EDISI PREMIUM" di menu utama & di layar game.
public static class EdisiPremium
{
    public static bool Aktif
    {
        get
        {
#if EDISI_PREMIUM
            return true;
#elif UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(KUNCI_UJI, false);
#else
            return false;
#endif
        }
    }
    public const string KUNCI_UJI = "TheLabNightmare_UjiPremium";

    public static bool KebalJatuh { get { return Aktif; } }
    public static bool KebalSatpam { get { return Aktif; } }
    public static float PengaliKapasitas { get { return Aktif ? 2f : 1f; } }
    public const int BONUS_ERLENMEYER = 4;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Daftar() { SceneManager.sceneLoaded -= SaatDimuat; SceneManager.sceneLoaded += SaatDimuat; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Mulai()
    {
        if (!Aktif) return;
        if (Object.FindAnyObjectByType<LencanaPremium>() != null) return;
        var g = new GameObject("Lencana_Premium");
        Object.DontDestroyOnLoad(g);
        g.AddComponent<LencanaPremium>();
    }

    // bonus item tiap kali scene game dimulai (termasuk Main Lagi)
    static void SaatDimuat(Scene s, LoadSceneMode m)
    {
        if (!Aktif || m != LoadSceneMode.Single || GameObject.FindWithTag("Player") == null) return;
        new GameObject("Bonus_Premium").AddComponent<BonusPremium>();
    }
}
