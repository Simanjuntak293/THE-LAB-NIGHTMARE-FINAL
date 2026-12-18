using UnityEngine;

/// APAR (alat pemadam api ringan) yang bisa diambil pemain (tekan E) lalu disemprotkan ke satpam
/// (tahan Klik Kiri) supaya satpam lumpuh beberapa detik. Dipasang otomatis oleh
/// "Tools > The Lab Nightmare > Pasang Lab Terpadu 2" di tempat APAR koridor Lab Terpadu 2.
/// Model: fireextinguisher.fbx (dipakai apa adanya, hanya diatur lewat Transform & material).
public class AparItem : MonoBehaviour, IInteractable
{
    [Tooltip("Tidak dipakai lagi: APAR dari dinding selalu kosong dan harus diisi dengan erlenmeyer")]
    public float isiDetik = 0f;
    [Tooltip("Model APAR yang dipegang pemain (prefab FBX yang sama)")]
    public GameObject modelPegang;
    [Tooltip("Material semprotan (URP Particles/Unlit, putih)")]
    public Material materialSemprot;
    public AudioClip suaraSemprot;
    [Tooltip("Material APAR (dipakai juga untuk model yang dipegang)")]
    public Material[] materialModel;
    [Tooltip("Rotasi & skala yang membuat model FBX tegak setinggi APAR asli (diisi otomatis oleh pemasang)")]
    public Vector3 rotasiTegak;
    public float skalaTegak = 1f;
    [Tooltip("Isi APAR (detik semprotan) saat APAR ini dilepas pemain - dikembalikan waktu diambil lagi")]
    public float isiTersimpan = 0f;

    public string GetInteractPrompt()
    {
        if (AparPemain.Penuh) return "Kamu sudah membawa APAR";
        return isiTersimpan > 0.01f
            ? "Tekan E untuk mengambil APAR (isi " + Mathf.CeilToInt(100f * isiTersimpan / AparPemain.ISI_MAKS) + "%)"
            : "Tekan E untuk mengambil APAR";
    }

    public void Interact()
    {
        if (AparPemain.Penuh)
        {
            PesanLayar.Tampilkan("Kamu sudah membawa APAR. Isi dengan erlenmeyer kalau kosong.", 2.5f);
            return;
        }
        var p = AparPemain.Pastikan();
        bool adaStok = AparPemain.StokErlenmeyer > 0;
        float isi = isiTersimpan; isiTersimpan = 0f;
        p.sumber = this;
        p.Ambil(isi, modelPegang, materialSemprot, suaraSemprot, materialModel, rotasiTegak, skalaTegak);   // APAR dinding kosong; APAR yang dilepas membawa isinya sendiri
        if (isi > 0.01f || adaStok)
            PesanLayar.Tampilkan("APAR diambil lagi. APAR " + Mathf.CeilToInt(100f * Mathf.Min(AparPemain.ISI_MAKS, isi) / AparPemain.ISI_MAKS) + "%" + (adaStok ? " + cairan erlenmeyer dituang" : "") + ". Tekan G untuk melepas.", 3.5f, new Color(0.45f, 0.85f, 1f));
        else PesanLayar.Tampilkan(adaStok
            ? "APAR didapat dan langsung diisi cairan erlenmeyer! Tahan KLIK KIRI untuk menyemprot."
            : "APAR didapat, tapi KOSONG! Cari erlenmeyer berisi cairan pemadam di sekitar Lab Terpadu untuk mengisinya. (Tekan G untuk melepas APAR)", 4.5f, new Color(1f, 0.55f, 0.45f));
        gameObject.SetActive(false);
    }
}
