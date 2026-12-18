using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class MainMenu : MonoBehaviour
{
    [Header("Pengaturan Scene")]
    public string gameScene = "game";

    [Header("FR-1.1: Panel UI Tambahan")]
    public GameObject settingsPanel; 
    public GameObject creditsPanel;  

    [Header("Pengaturan Audio & Sensitivitas")]
    public Slider volumeSlider;
    public Slider sensitivitySlider;

    [Header("Efek Kamera Teleport")]
    public Transform mainCamera;      // Masukkan kamera utama (Menu) ke sini
    public Transform mainMenuPos;     // Titik posisi kamera untuk Menu Utama
    public Transform settingsMenuPos; // Titik posisi kamera untuk Menu Settings
    public Transform creditsMenuPos;  // Titik posisi kamera untuk Menu Credits

    void Start()
    {
        Time.timeScale = 1.0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Memastikan panel pengaturan dan kredit disembunyikan saat menu awal dimuat
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);

        // Memastikan kamera berada di posisi awal menu saat game baru mulai
        if (mainCamera != null && mainMenuPos != null)
        {
            mainCamera.position = mainMenuPos.position;
            mainCamera.rotation = mainMenuPos.rotation;
        }

        // Muat pengaturan tersimpan (default Volume = 1, Sensitivity = 2)
        float savedVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        float savedSens = PlayerPrefs.GetFloat("MouseSensitivity", 2f);

        AudioListener.volume = savedVolume;

        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.value = savedVolume;
            volumeSlider.onValueChanged.AddListener(UbahVolume);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.5f;
            sensitivitySlider.maxValue = 10f;
            sensitivitySlider.value = savedSens;
            sensitivitySlider.onValueChanged.AddListener(UbahSensitivitas);
        }
    }

    void Update()
    {
        // Hanya aktif jika sedang berada di dalam Settings atau Credits
        bool sedangDiSubMenu = (settingsPanel != null && settingsPanel.activeInHierarchy) ||
                               (creditsPanel != null && creditsPanel.activeInHierarchy);

        if (sedangDiSubMenu && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (settingsPanel != null && settingsPanel.activeInHierarchy)
            {
                CloseSettings();
            }
            else if (creditsPanel != null && creditsPanel.activeInHierarchy)
            {
                CloseCredits();
            }
        }
    }

    // ================= FUNGSI UTAMA =================
    public void StartGame()
    {
        SceneManager.LoadScene(gameScene);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit(); 
#endif
    }

    // ================= FUNGSI PENGATURAN =================
    public void OpenSettings()
    {
        if (creditsPanel != null) creditsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
        LepasFokusUI();

        // Memindahkan kamera ke posisi Settings
        if (mainCamera != null && settingsMenuPos != null)
        {
            mainCamera.position = settingsMenuPos.position;
            mainCamera.rotation = settingsMenuPos.rotation;
        }
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        LepasFokusUI();

        // Mengembalikan kamera ke posisi Menu Utama
        if (mainCamera != null && mainMenuPos != null)
        {
            mainCamera.position = mainMenuPos.position;
            mainCamera.rotation = mainMenuPos.rotation;
        }
    }

    public void UbahVolume(float nilai)
    {
        AudioListener.volume = nilai;
        PlayerPrefs.SetFloat("MasterVolume", nilai);
        PlayerPrefs.Save();
    }

    public void UbahSensitivitas(float nilai)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", nilai);
        PlayerPrefs.Save();
    }

    // ================= FUNGSI KREDIT =================
    public void OpenCredits()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(true);
        LepasFokusUI();

        // Memindahkan kamera ke posisi Credits
        if (mainCamera != null && creditsMenuPos != null)
        {
            mainCamera.position = creditsMenuPos.position;
            mainCamera.rotation = creditsMenuPos.rotation;
        }
    }

    public void CloseCredits()
    {
        if (creditsPanel != null) creditsPanel.SetActive(false);
        LepasFokusUI();

        // Mengembalikan kamera ke posisi Menu Utama
        if (mainCamera != null && mainMenuPos != null)
        {
            mainCamera.position = mainMenuPos.position;
            mainCamera.rotation = mainMenuPos.rotation;
        }
    }

    private void LepasFokusUI()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
}