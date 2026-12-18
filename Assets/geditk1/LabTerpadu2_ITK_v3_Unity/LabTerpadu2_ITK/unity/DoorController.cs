using UnityEngine;

/// <summary>
/// Animasi pintu berputar pada engsel (pivot = origin objek daun pintu).
/// Pasang script ini pada GameObject daun pintu.
///
/// Format OBJ TIDAK bisa menyimpan animasi, jadi gerakan pintu dijalankan
/// di sini secara prosedural. Hasilnya halus dan bisa diatur sudut/kecepatannya.
///
/// Gedung Laboratorium Terpadu 2 - Institut Teknologi Kalimantan.
/// </summary>
[AddComponentMenu("ITK/Door Controller")]
public class DoorController : MonoBehaviour
{
    public enum Pemicu
    {
        Otomatis,       // membuka sendiri saat pemain mendekat
        TekanTombol,    // mendekat lalu tekan tombol
        Keduanya
    }

    [Header("Pengaturan Buka/Tutup")]
    [Tooltip("Sudut buka pintu dalam derajat. Negatif = membuka ke arah sebaliknya.")]
    public float sudutBuka = 95f;

    [Tooltip("Lama animasi buka/tutup dalam detik.")]
    public float durasi = 0.9f;

    [Tooltip("Kurva gerak. Default ease-in-out supaya terasa natural.")]
    public AnimationCurve kurva = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Pemicu")]
    public Pemicu pemicu = Pemicu.Otomatis;

    [Tooltip("Jarak deteksi pemain (meter).")]
    public float jarakDeteksi = 2.5f;

    public KeyCode tombol = KeyCode.E;

    [Tooltip("Tag GameObject pemain. Kosongkan untuk memakai Camera.main.")]
    public string tagPemain = "Player";

    [Tooltip("Tutup otomatis setelah pemain menjauh.")]
    public bool tutupOtomatis = true;

    [Header("Suara (opsional)")]
    public AudioClip suaraBuka;
    public AudioClip suaraTutup;

    [Header("Status")]
    [SerializeField] private bool terbuka = false;

    private Quaternion rotTutup;
    private Quaternion rotBuka;
    private float t;                 // 0 = tertutup, 1 = terbuka
    private Transform pemain;
    private AudioSource audioSrc;

    public bool Terbuka => terbuka;

    void Awake()
    {
        // Rotasi tertutup diambil dari rotasi awal di scene,
        // jadi pintu boleh dipasang menghadap ke arah mana pun.
        rotTutup = transform.localRotation;
        rotBuka = rotTutup * Quaternion.Euler(0f, sudutBuka, 0f);
        t = terbuka ? 1f : 0f;
        audioSrc = GetComponent<AudioSource>();
    }

    void Start()
    {
        if (!string.IsNullOrEmpty(tagPemain))
        {
            var go = GameObject.FindGameObjectWithTag(tagPemain);
            if (go != null) pemain = go.transform;
        }
        if (pemain == null && Camera.main != null) pemain = Camera.main.transform;
    }

    void Update()
    {
        // --- tentukan apakah pintu harus terbuka ---
        bool dekat = pemain != null &&
                     Vector3.Distance(pemain.position, transform.position) <= jarakDeteksi;

        switch (pemicu)
        {
            case Pemicu.Otomatis:
                if (dekat) Buka();
                else if (tutupOtomatis) Tutup();
                break;

            case Pemicu.TekanTombol:
                if (dekat && Input.GetKeyDown(tombol)) Alih();
                break;

            case Pemicu.Keduanya:
                if (dekat && Input.GetKeyDown(tombol)) Alih();
                else if (!dekat && tutupOtomatis) Tutup();
                break;
        }

        // --- animasikan ---
        float target = terbuka ? 1f : 0f;
        if (!Mathf.Approximately(t, target))
        {
            float langkah = Time.deltaTime / Mathf.Max(0.01f, durasi);
            t = Mathf.MoveTowards(t, target, langkah);
            transform.localRotation = Quaternion.Slerp(rotTutup, rotBuka, kurva.Evaluate(t));
        }
    }

    public void Buka()
    {
        if (terbuka) return;
        terbuka = true;
        Bunyi(suaraBuka);
    }

    public void Tutup()
    {
        if (!terbuka) return;
        terbuka = false;
        Bunyi(suaraTutup);
    }

    public void Alih()
    {
        if (terbuka) Tutup(); else Buka();
    }

    void Bunyi(AudioClip clip)
    {
        if (clip == null) return;
        if (audioSrc == null) audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 1f;
        audioSrc.PlayOneShot(clip);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, jarakDeteksi);
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(transform.position, 0.06f);   // titik engsel
    }
}
