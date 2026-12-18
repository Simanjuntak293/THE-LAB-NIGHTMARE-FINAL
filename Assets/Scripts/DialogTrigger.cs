using UnityEngine;

public class DialogTrigger : MonoBehaviour
{
    [Header("Isi Dialog / Monolog")]
    [TextArea(2, 5)]
    public string[] daftarKalimat = new string[]
    {
        "Kenapa pintu ini terkunci dari luar...?",
        "Aku harus mencari cara keluar sebelum Satpam memergokiku."
    };

    [Header("Mode Pemicu")]
    public bool mulaiSaatSpawn = false;     // Centang HANYA untuk dialog awal saat spawn
    public bool hanyaSekali = true;         // Agar tidak berulang kali muncul saat dilewati lagi
    public float jedaAwal = 0.5f;
    public float durasiPerKalimat = 3.5f;

    private bool _sudahTerpicu = false;

    void Start()
    {
        if (mulaiSaatSpawn)
        {
            PicuDialog();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!mulaiSaatSpawn && other.CompareTag("Player"))
        {
            PicuDialog();
        }
    }

    public void PicuDialog()
    {
        if (hanyaSekali && _sudahTerpicu) return;
        _sudahTerpicu = true;

        if (DialogManager.Instance != null)
        {
            DialogManager.Instance.TampilkanDialog(daftarKalimat, jedaAwal, durasiPerKalimat);
        }
    }
}