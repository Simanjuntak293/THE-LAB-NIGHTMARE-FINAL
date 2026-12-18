using UnityEngine;

public class StaminaDetakJantung : MonoBehaviour
{
    [Header("Pengaturan Stamina")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float kurasStaminaPerDetik = 25f;
    public float pulihStaminaPerDetik = 15f;
    public float batasPulihLelah = 30f; // Stamina minimal agar bisa lari lagi setelah habis

    [Header("Pengaturan Kecepatan Lelah")]
    public float kecepatanLelah = 2f;   // Kecepatan saat napas habis (jalan/lari memakai nilai di playerMovement)

    [Header("Audio Detak Jantung")]
    public AudioSource audioDetakJantung;
    public Transform posisiSatpam;
    public float jarakBahayaSatpam = 12f;

    private bool sedangLelah = false;
    private float waktuMulaiSembunyi = 0f;

    public bool SedangLelah => sedangLelah;
    public bool SedangBerlari { get; private set; }

    void Start()
    {
        currentStamina = maxStamina;

        // Otomatis mencari objek SatpamAI di scene
        if (posisiSatpam == null)
        {
            SatpamAI satpam = FindAnyObjectByType<SatpamAI>();
            if (satpam != null)
                posisiSatpam = satpam.transform;
        }

        SiapkanAudio();
    }

    // Otomatis memulihkan stamina saat bersembunyi di HidingLocker
    void OnDisable()
    {
        waktuMulaiSembunyi = Time.time;
    }

    void OnEnable()
    {
        if (waktuMulaiSembunyi > 0f)
        {
            float durasiSembunyi = Time.time - waktuMulaiSembunyi;
            currentStamina += durasiSembunyi * pulihStaminaPerDetik * 1.5f;
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);

            if (currentStamina >= batasPulihLelah)
                sedangLelah = false;
        }

        SiapkanAudio();
    }

    void SiapkanAudio()
    {
        if (audioDetakJantung != null)
        {
            audioDetakJantung.loop = true;
            audioDetakJantung.volume = 0f;
            if (!audioDetakJantung.isPlaying)
                audioDetakJantung.Play();
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f)
        {
            if (audioDetakJantung != null && audioDetakJantung.isPlaying)
                audioDetakJantung.Pause();
            return;
        }
        else if (audioDetakJantung != null && !audioDetakJantung.isPlaying)
        {
            audioDetakJantung.UnPause();
        }

        UpdateAudioDetakJantung();
    }

    // Dipanggil oleh playerMovement berdasarkan input Sprint & Move dari Input System
    public bool ProsesStaminaDariMovement(bool mauLari)
    {
        if (mauLari && !sedangLelah && currentStamina > 0f)
        {
            currentStamina -= kurasStaminaPerDetik * Time.deltaTime;
            SedangBerlari = true;

            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                sedangLelah = true;
                SedangBerlari = false;
            }

            return SedangBerlari;
        }
        else
        {
            SedangBerlari = false;
            currentStamina += pulihStaminaPerDetik * Time.deltaTime;
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);

            if (sedangLelah && currentStamina >= batasPulihLelah)
            {
                sedangLelah = false;
            }

            return false;
        }
    }

    void UpdateAudioDetakJantung()
    {
        if (audioDetakJantung == null) return;

        float faktorLelah = 1f - (currentStamina / maxStamina);
        float faktorSatpam = 0f;

        if (posisiSatpam != null)
        {
            float jarak = Vector3.Distance(transform.position, posisiSatpam.position);
            faktorSatpam = Mathf.Clamp01(1f - (jarak / jarakBahayaSatpam));
        }

        float intensitasTotal = Mathf.Max(faktorLelah, faktorSatpam);
        audioDetakJantung.volume = Mathf.Lerp(audioDetakJantung.volume, intensitasTotal, Time.deltaTime * 5f);
        audioDetakJantung.pitch = Mathf.Lerp(0.85f, 1.6f, intensitasTotal);
    }
}