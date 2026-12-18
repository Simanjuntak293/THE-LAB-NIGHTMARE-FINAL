using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

public class ItemSenjataEnding : MonoBehaviour
{
    [Header("Pengaturan Interaksi Senjata")]
    public string teksPrompt = "[E] Ambil & Gunakan Senjata";
    public float jarakInteraksi = 3f;
    public TextMeshProUGUI teksPromptUI;

    [Header("Panel UI Ending")]
    public GameObject panelEnding;
    public TextMeshProUGUI teksJudulEnding;
    public TextMeshProUGUI teksCeritaEnding;

    [Header("Teks Dark Ending (Pelaku / Buronan)")]
    public string judulEnding = "DARK ENDING: PELAKU & BURONAN";
    [TextArea(3, 6)]
    public string ceritaEnding = "Kamu meraih senjata itu dan membunuh semua penjaga yang berpatroli di gedung.\nNamun kenyataan sebenarnya terungkap: kamulah pelaku di balik kekacauan ini, dan kini kamu menjadi buronan yang diburu pihak berwajib.";

    [Header("Efek Audio & Jeda Dramatis (Opsional)")]
    public AudioSource audioSource;
    public AudioClip suaraTembakan;
    public float jedaSebelumPanel = 0.5f;

    [Header("Navigasi Scene")]
    public string namaSceneMenu = "menu";

    private Transform _camTransform;
    private bool _sedangDisorot = false;
    private bool _sudahDigunakan = false;

    void Start()
    {
        if (Camera.main != null)
            _camTransform = Camera.main.transform;

        if (teksPromptUI != null)
            teksPromptUI.gameObject.SetActive(false);

        if (panelEnding != null)
            panelEnding.SetActive(false);
    }

    void Update()
    {
        if (_sudahDigunakan || Time.timeScale == 0f || _camTransform == null) return;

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
                StartCoroutine(PicuEndingSenjata());
            }
        }
        else if (_sedangDisorot)
        {
            _sedangDisorot = false;
            if (teksPromptUI != null)
                teksPromptUI.gameObject.SetActive(false);
        }
    }

    private IEnumerator PicuEndingSenjata()
    {
        _sudahDigunakan = true;
        GameManager.TandaiBerakhir();   // Esc tidak bisa membatalkan ending

        if (teksPromptUI != null)
            teksPromptUI.gameObject.SetActive(false);

        if (audioSource != null && suaraTembakan != null)
            audioSource.PlayOneShot(suaraTembakan);

        // Sembunyikan model senjata dari meja/lantai seolah sudah diambil
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;

        if (jedaSebelumPanel > 0f)
            yield return new WaitForSecondsRealtime(jedaSebelumPanel);

        // Hentikan permainan & tampilkan layar ending buronan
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