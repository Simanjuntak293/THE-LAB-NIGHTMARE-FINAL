using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class KursiEnding : MonoBehaviour
{
    [Header("Pengaturan Interaksi Kursi")]
    public string teksPrompt = "[E] Duduk di Kursi";
    public float jarakInteraksi = 3f;
    public TextMeshProUGUI teksPromptUI;

    [Header("Posisi Duduk (Opsional)")]
    public Transform titikDuduk;            // Kosongkan jika ingin langsung muncul panel ending
    public float jedaSebelumPanel = 1.0f;

    [Header("Panel UI Ending")]
    public GameObject panelEnding;
    public TextMeshProUGUI teksJudulEnding;
    public TextMeshProUGUI teksCeritaEnding;

    [Header("Teks Bad Ending (Kocak Gaming)")]
    public string judulEnding = "BAD ENDING: KOCAK GAMING";
    [TextArea(3, 6)]
    public string ceritaEnding = "Kamu malah memilih duduk santai di kursi. Kamu hanya pasrah dan terbunuh oleh satpam sehingga kau terbunuh dengan cara kocak gaming.";

    [Header("Efek Audio (Opsional)")]
    public AudioSource audioSource;
    public AudioClip suaraEnding;

    [Header("Navigasi Scene")]
    public string namaSceneMenu = "menu";

    private Transform _camTransform;
    private Transform _playerTransform;
    private bool _sedangDisorot = false;
    private bool _sudahDuduk = false;

    void Start()
    {
        if (Camera.main != null)
            _camTransform = Camera.main.transform;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            _playerTransform = playerObj.transform;

        if (teksPromptUI != null)
            teksPromptUI.gameObject.SetActive(false);
    }

    void Update()
    {
        if (_sudahDuduk || Time.timeScale == 0f || _camTransform == null) return;

        Ray ray = new Ray(_camTransform.position, _camTransform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, jarakInteraksi) &&
            (hit.transform == transform || hit.transform.IsChildOf(transform)))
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
                StartCoroutine(ProsesDudukDanEnding());
            }
        }
        else if (_sedangDisorot)
        {
            _sedangDisorot = false;
            if (teksPromptUI != null)
                teksPromptUI.gameObject.SetActive(false);
        }
    }

    private IEnumerator ProsesDudukDanEnding()
    {
        _sudahDuduk = true;
        GameManager.TandaiBerakhir();   // Esc tidak bisa membatalkan ending

        if (teksPromptUI != null)
            teksPromptUI.gameObject.SetActive(false);

        // Pindahkan kamera/player ke posisi duduk jika titikDuduk diisi
        if (titikDuduk != null && _playerTransform != null)
        {
            CharacterController cc = _playerTransform.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            _playerTransform.position = titikDuduk.position;
            _playerTransform.rotation = titikDuduk.rotation;
            Physics.SyncTransforms();

            if (cc != null) cc.enabled = true;
        }

        if (audioSource != null && suaraEnding != null)
            audioSource.PlayOneShot(suaraEnding);

        if (jedaSebelumPanel > 0f)
            yield return new WaitForSecondsRealtime(jedaSebelumPanel);

        // Hentikan permainan & tampilkan panel Bad Ending
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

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