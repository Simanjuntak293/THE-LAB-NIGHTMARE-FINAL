using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("UI Panel Pause")]
    public GameObject pauseMenuUI; // Tarik Panel Pause ke sini

    private bool isPaused = false;

    void Update()
    {
        // FR-6.2: Mendeteksi tombol Esc untuk membuka/menutup Pause Menu
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // DIPERBAIKI: setelah Game Over / ending, Esc tidak membuka menu pause dan tidak melanjutkan game,
            // supaya layar ending tetap tampil dan Player tetap diam.
            if (GameManager.SudahBerakhir)
            {
                if (isPaused) { pauseMenuUI.SetActive(false); isPaused = false; }
                return;
            }
            // Keypad pintu sedang dipakai: Esc menutup keypad, bukan membuka menu pause
            if (KeypadHUD.MenahanEsc) return;
            // Catatan sedang dibaca: Esc menutup catatan, bukan membuka menu pause
            if (NoteInteractable.MenahanEsc) return;
            // Game sedang dibekukan script lain (mis. layar ending / cutscene): jangan ganggu
            if (!isPaused && Time.timeScale == 0f) return;

            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f; // Waktu game berjalan normal kembali
        isPaused = false;
        
        // Mengembalikan kursor ke mode gameplay (terkunci di tengah)
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Pause()
    {
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f; // Menghentikan seluruh gerakan/waktu game
        isPaused = true;
        
        // Memunculkan kursor mouse agar bisa klik menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f; // Pastikan waktu dinormalkan sebelum pindah scene
        
        // NAMA SCENE SUDAH DIPERBAIKI MENJADI "menu" (huruf kecil)
        SceneManager.LoadScene("menu"); 
    }
}