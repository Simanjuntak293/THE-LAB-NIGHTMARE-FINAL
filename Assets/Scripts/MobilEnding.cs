using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class MobilEnding : MonoBehaviour
{
    [Header("Pengaturan Interaksi Mobil")]
    public string teksPrompt = "[E] Paksa Naik & Kendarai Mobil";
    public float jarakInteraksi = 5f;
    public TextMeshProUGUI teksPromptUI;

    [Header("Simulasi Mengemudi & Kecelakaan")]
    public Transform titikSopir;
    public Transform objekMobil;
    public float kecepatanMobil = 12f;
    public float durasiSebelumTabrakan = 1.6f;
    public float intensitasGuncangan = 0.08f;

    [Header("Efek Audio & Layar Crash (Opsional)")]
    public AudioSource audioSource;
    public AudioClip suaraGasDanRem;
    public AudioClip suaraTabrakan;
    public Image layarHitamCrash;

    [Header("Panel UI Ending")]
    public GameObject panelEnding;
    public TextMeshProUGUI teksJudulEnding;
    public TextMeshProUGUI teksCeritaEnding;

    [Header("Teks Bad Ending (Kecelakaan Mobil)")]
    public string judulEnding = "BAD ENDING: PANIK DI BALIK KEMUDI";
    [TextArea(3, 6)]
    public string ceritaEnding = "Karena panik ingin segera kabur dari kampus, kamu nekat menyalakan dan memaksa membawa mobil di parkiran meski tidak mahir menyetir.\nMobil hilang kendali, salah menginjak pedal gas, dan menabrak pembatas beton hingga kecelakaan fatal.";

    [Header("Navigasi Scene")]
    public string namaSceneMenu = "menu";

    private Transform _camTransform;
    private Transform _playerTransform;
    private bool _sedangDisorot = false;
    private bool _sudahNaik = false;

    void Start()
    {
        if (Camera.main != null)
            _camTransform = Camera.main.transform;
        else
            Debug.LogWarning("[MobilEnding] MainCamera tidak ditemukan! Pastikan kamera aktif memiliki Tag 'MainCamera'.");

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            _playerTransform = playerObj.transform;

        if (teksPromptUI != null)
            teksPromptUI.gameObject.SetActive(false);
        else
            Debug.LogWarning("[MobilEnding] Slot Teks Prompt UI pada mobil belum diisi!");
    }

    void Update()
    {
        if (_sudahNaik || Time.timeScale == 0f || _camTransform == null) return;

        Ray ray = new Ray(_camTransform.position, _camTransform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, jarakInteraksi, ~0, QueryTriggerInteraction.Ignore);

        bool kenaMobil = false;
        foreach (RaycastHit hit in hits)
        {
            // Abaikan collider milik player sendiri
            if (_playerTransform != null && (hit.transform == _playerTransform || hit.transform.IsChildOf(_playerTransform)))
                continue;

            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                kenaMobil = true;
                break;
            }
        }

        if (kenaMobil)
        {
            if (!_sedangDisorot)
            {
                _sedangDisorot = true;
                if (teksPromptUI != null)
                {
                    teksPromptUI.text = teksPrompt;
                    teksPromptUI.gameObject.SetActive(true);
                }
            }

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                StartCoroutine(ProsesKecelakaanMobil());
            }
        }
        else if (_sedangDisorot)
        {
            _sedangDisorot = false;
            if (teksPromptUI != null)
                teksPromptUI.gameObject.SetActive(false);
        }
    }

    private IEnumerator ProsesKecelakaanMobil()
    {
        _sudahNaik = true;
        GameManager.TandaiBerakhir();   // Esc tidak bisa membatalkan ending

        if (teksPromptUI != null)
            teksPromptUI.gameObject.SetActive(false);

        // DIPERBAIKI: di project ini ada dua kelas "PlayerMovement" dan "playerMovement" (beda huruf besar-kecil).
        // Matikan script gerak apa pun yang terpasang di Player, apa pun ejaan namanya.
        if (_playerTransform != null)
        {
            foreach (MonoBehaviour mb in _playerTransform.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name.ToLowerInvariant() == "playermovement")
                    mb.enabled = false;
            }
        }

        CharacterController cc = _playerTransform != null ? _playerTransform.GetComponent<CharacterController>() : null;
        if (cc != null) cc.enabled = false;

        if (titikSopir != null && _playerTransform != null)
        {
            _playerTransform.position = titikSopir.position;
            _playerTransform.rotation = titikSopir.rotation;
        }

        if (audioSource != null && suaraGasDanRem != null)
            audioSource.PlayOneShot(suaraGasDanRem);

        Vector3 arahLaju = titikSopir != null ? titikSopir.forward : transform.forward;
        Vector3 posisiAwalKamera = _camTransform != null ? _camTransform.localPosition : Vector3.zero;
        float waktu = 0f;

        while (waktu < durasiSebelumTabrakan)
        {
            waktu += Time.deltaTime;

            if (objekMobil != null)
            {
                objekMobil.position += arahLaju * kecepatanMobil * Time.deltaTime;
                if (_playerTransform != null)
                    _playerTransform.position += arahLaju * kecepatanMobil * Time.deltaTime;
            }
            else if (titikSopir != null && _playerTransform != null)
            {
                _playerTransform.position += arahLaju * (kecepatanMobil * 0.5f) * Time.deltaTime;
            }

            if (_camTransform != null)
                _camTransform.localPosition = posisiAwalKamera + Random.insideUnitSphere * intensitasGuncangan;

            yield return null;
        }

        if (_camTransform != null)
            _camTransform.localPosition = posisiAwalKamera;

        if (audioSource != null && suaraTabrakan != null)
            audioSource.PlayOneShot(suaraTabrakan);

        if (layarHitamCrash != null)
        {
            Color c = layarHitamCrash.color;
            c.a = 1f;
            layarHitamCrash.color = c;
            layarHitamCrash.gameObject.SetActive(true);
        }

        yield return new WaitForSecondsRealtime(0.45f);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (layarHitamCrash != null)
            layarHitamCrash.gameObject.SetActive(false);

        if (panelEnding != null)
            panelEnding.SetActive(true);

        if (teksJudulEnding != null)
            teksJudulEnding.text = judulEnding;

        if (teksCeritaEnding != null)
            teksCeritaEnding.text = ceritaEnding;
    }

    public void UlangiGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void KembaliKeMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(namaSceneMenu);
    }
}