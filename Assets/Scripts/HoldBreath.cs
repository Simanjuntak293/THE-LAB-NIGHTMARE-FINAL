using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class HoldBreath : MonoBehaviour
{
    [Header("Referensi Objek")]
    public Transform playerTransform;
    public TextMeshProUGUI holdBreathText;  // Teks peringatan di tengah layar
    public Slider breathSlider;             // Opsional: bar sisa napas

    [Header("Pengaturan Tahan Napas")]
    public float radiusDeteksiNapas = 5.5f; // Jarak Satpam mulai bisa mendengar napas di loker
    public float maxNapas = 5f;             // Maksimal durasi tahan napas (detik)
    public float kecepatanPulihNapas = 2f;  // Kecepatan napas pulih saat Satpam menjauh
    public float batasWaktuReaksi = 1.5f;   // Toleransi waktu sebelum suara napas terengah terdengar

    [Header("Audio Napas")]
    public AudioSource audioNapas;
    public AudioClip klipTahanNapas;        // Suara tarik napas saat menekan [SPASI]
    public AudioClip klipNapasTerengah;     // Suara terengah saat napas habis / bocor

    private SatpamAI[] _daftarSatpam;
    private float _currentNapas;
    private float _timerBelumTahan = 0f;
    private bool _habisNapas = false;

    public bool IsHoldingBreath { get; private set; }
    public bool IsPosisiBocor { get; private set; }

    void Start()
    {
        _currentNapas = maxNapas;

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        _daftarSatpam = FindObjectsByType<SatpamAI>();

        SembunyikanUI();
    }

    void Update()
    {
        if (playerTransform == null || Time.timeScale == 0f)
        {
            ResetStatus();
            return;
        }

        // Cek apakah pemain sedang dalam status Hidden (di dalam HidingLocker)
        bool sedangSembunyi = !playerTransform.gameObject.activeInHierarchy;

        if (!sedangSembunyi)
        {
            ResetStatus();
            return;
        }

        // Hitung jarak Satpam terdekat ke posisi tempat persembunyian pemain
        float jarakSatpamTerdekat = CariJarakSatpamTerdekat();
        bool satpamDiDekatLoker = jarakSatpamTerdekat <= radiusDeteksiNapas;

        if (!satpamDiDekatLoker)
        {
            _currentNapas = Mathf.Min(maxNapas, _currentNapas + kecepatanPulihNapas * Time.deltaTime);
            _timerBelumTahan = 0f;
            _habisNapas = false;
            IsHoldingBreath = false;
            IsPosisiBocor = false;
            SembunyikanUI();
            return;
        }

        // Satpam melintas tepat di dekat tempat persembunyian
        bool tekanSpasi = (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);

        if (tekanSpasi && !_habisNapas && _currentNapas > 0f)
        {
            // Baru mulai menahan napas -> putar klip tarik napas
            if (!IsHoldingBreath)
            {
                PutarSuaraTahanNapas();
            }

            IsHoldingBreath = true;
            IsPosisiBocor = false;
            _timerBelumTahan = 0f;
            _currentNapas -= Time.deltaTime;

            if (_currentNapas <= 0f)
            {
                _currentNapas = 0f;
                _habisNapas = true;
                IsHoldingBreath = false;
                IsPosisiBocor = true;
                PutarSuaraTerengah();
            }
        }
        else
        {
            if (IsHoldingBreath && audioNapas != null && audioNapas.isPlaying)
            {
                audioNapas.Stop();
            }

            IsHoldingBreath = false;
            _timerBelumTahan += Time.deltaTime;

            if (_habisNapas || _timerBelumTahan >= batasWaktuReaksi)
            {
                if (!IsPosisiBocor) PutarSuaraTerengah();
                IsPosisiBocor = true;
            }
        }

        PerbaruiUI();
    }

    private float CariJarakSatpamTerdekat()
    {
        if (_daftarSatpam == null || _daftarSatpam.Length == 0)
            _daftarSatpam = FindObjectsByType<SatpamAI>();

        float jarakMin = Mathf.Infinity;
        foreach (SatpamAI satpam in _daftarSatpam)
        {
            if (satpam != null && satpam.gameObject.activeInHierarchy)
            {
                float d = Vector3.Distance(playerTransform.position, satpam.transform.position);
                if (d < jarakMin) jarakMin = d;
            }
        }
        return jarakMin;
    }

    private void PerbaruiUI()
    {
        if (holdBreathText != null)
        {
            holdBreathText.gameObject.SetActive(true);

            if (IsPosisiBocor)
            {
                holdBreathText.text = "NAPAS TERENGAH! Satpam mendengar posisimu!";
                holdBreathText.color = Color.red;
            }
            else if (IsHoldingBreath)
            {
                int persen = Mathf.CeilToInt((_currentNapas / maxNapas) * 100f);
                holdBreathText.text = $"Menahan Napas... ({persen}%)";
                holdBreathText.color = Color.cyan;
            }
            else
            {
                holdBreathText.text = "Satpam di dekatmu! Tahan [SPASI] untuk Tahan Napas!";
                holdBreathText.color = Color.yellow;
            }
        }

        if (breathSlider != null)
        {
            breathSlider.gameObject.SetActive(true);
            breathSlider.maxValue = maxNapas;
            breathSlider.value = _currentNapas;
        }
    }

    private void ResetStatus()
    {
        _currentNapas = maxNapas;
        _timerBelumTahan = 0f;
        _habisNapas = false;
        IsHoldingBreath = false;
        IsPosisiBocor = false;
        SembunyikanUI();
    }

    private void SembunyikanUI()
    {
        if (holdBreathText != null) holdBreathText.gameObject.SetActive(false);
        if (breathSlider != null) breathSlider.gameObject.SetActive(false);
    }

    private void PutarSuaraTahanNapas()
    {
        if (audioNapas != null && klipTahanNapas != null)
        {
            audioNapas.Stop();
            audioNapas.clip = klipTahanNapas;
            audioNapas.loop = false;
            audioNapas.Play();
        }
    }

    private void PutarSuaraTerengah()
    {
        if (audioNapas != null && klipNapasTerengah != null)
        {
            audioNapas.Stop();
            audioNapas.PlayOneShot(klipNapasTerengah);
        }
    }
}