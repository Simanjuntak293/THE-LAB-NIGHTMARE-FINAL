using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Inventory / Mission Progress")]
    public int spidolCount = 0;
    [SerializeField] private TextMeshProUGUI spidolCountText; // Untuk menampilkan jumlah spidol di UI

    [Header("FR-5: UI Panels")]
    public GameObject gameOverPanel; // Tarik UI Panel Game Over ke sini
    public GameObject victoryPanel;  // Tarik UI Panel Kemenangan ke sini

    [Header("Navigasi Scene")]
    public string namaSceneMenu = "menu"; // DIPERBAIKI: dulu "MainMenu", padahal nama scene-nya "menu"

    private bool isGameEnded = false;

    /// true setelah Game Over / Victory / ending apa pun. PauseMenu tidak bisa dibuka lagi & Player dibekukan.
    public static bool SudahBerakhir { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatis() { SudahBerakhir = false; }   // aman walau Domain Reload dimatikan

    private void Awake()
    {
        // Singleton pattern agar GameManager mudah diakses dari skrip lain
        if (Instance == null)
        {
            Instance = this;
            SudahBerakhir = false;   // scene baru / restart: mulai lagi dari awal
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Fungsi menghitung Spidol yang sudah ada
    public void AddSpidol()
    {
        spidolCount++;
        Debug.Log("Spidol berhasil dikumpulkan! Total: " + spidolCount);

        if (spidolCountText != null)
        {
            spidolCountText.text = "item : " + spidolCount;
        }
    }

    // ==========================================
    // BAGIAN BARU: SISTEM GAME OVER & KEMENANGAN
    // ==========================================

    // FR-5.1: Memunculkan layar Game Over jika ditangkap Satpam
    public void TriggerGameOver()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        TandaiBerakhir();

        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        Time.timeScale = 0f; // Menghentikan seluruh gerakan di game

        // Memunculkan kursor mouse agar bisa klik tombol restart
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // FR-5.3: Memunculkan layar Kemenangan jika gerbang terbuka
    public void TriggerVictory()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        TandaiBerakhir();

        if (victoryPanel != null) victoryPanel.SetActive(true);
        Time.timeScale = 0f; // Menghentikan game

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// Dipanggil saat ending apa pun dimulai (Game Over, Victory, Mobil, Kursi, Senjata).
    /// Menandai game selesai dan membekukan Player (gerak, lihat, interaksi) supaya diam di layar ending.
    public static void TandaiBerakhir()
    {
        if (SudahBerakhir) return;
        SudahBerakhir = true;

        SembunyikanHUD();

        var pemain = GameObject.FindWithTag("Player");
        if (pemain == null) return;
        foreach (var b in pemain.GetComponentsInChildren<Behaviour>(true))
        {
            if (b == null || !b.enabled) continue;
            var t = b.GetType();
            string ns = t.Namespace ?? "";
            bool bawaanUnity = ns.StartsWith("Unity");          // Camera, AudioSource, Light, CinemachineCamera, dll. tetap jalan
            if (bawaanUnity && !t.Name.Contains("InputAxisController")) continue;   // input mouse Cinemachine ikut dimatikan
            b.enabled = false;                                  // playerMovement, PeekLean, Interactor, HoldBreath, ...
        }
    }

    /// Saat ending: sembunyikan HUD (status player, item didapat, senter, stamina, efek panik, dll.)
    /// supaya tidak menimpa teks ending. Panel (nama berisi "Panel") tidak disentuh, jadi panel ending tetap bisa tampil.
    private static void SembunyikanHUD()
    {
#if UNITY_6000_6_OR_NEWER
        var semuaKanvas = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
#else
        var semuaKanvas = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#endif
        foreach (var kanvas in semuaKanvas)
        {
            if (kanvas == null || !kanvas.isRootCanvas) continue;
            if (kanvas.gameObject.scene.name == "DontDestroyOnLoad") continue;   // tombol Main Lagi, dll.
            if (kanvas.name.StartsWith("Kanvas")) continue;                      // kanvas buatan script (crosshair, dll.)
            foreach (Transform anak in kanvas.transform)
            {
                if (!anak.gameObject.activeSelf) continue;
                if (anak.name.ToLowerInvariant().Contains("panel")) continue;    // PanelEnding, GameOverPanel, VictoryPanel, ...
                anak.gameObject.SetActive(false);
            }
        }
    }

    // Fungsi untuk tombol UI (Restart)
    public void RestartGame()
    {
        Time.timeScale = 1f; // Kembalikan waktu berjalan normal
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Fungsi untuk tombol UI (Main Menu)
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(namaSceneMenu);
    }
}
