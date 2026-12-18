using UnityEngine;

public class PuzzleInteractable : MonoBehaviour, IInteractable
{
    [Header("Prompt Settings")]
    [SerializeField] private string interactPrompt = "Tekan E untuk Memeriksa Teka-teki";

    [Header("Puzzle UI Settings")]
    [SerializeField] private GameObject puzzleUIPanel; // Tarik Panel Puzzle UI dari Canvas ke sini

    public string GetInteractPrompt()
    {
        return interactPrompt;
    }

    public void Interact()
    {
        OpenPuzzleUI();
    }

    public void OpenPuzzleUI()
    {
        if (puzzleUIPanel != null)
        {
            puzzleUIPanel.SetActive(true);

            // Munculkan dan bebaskan kursor mouse agar bisa klik tombol puzzle
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Debug.Log("Antarmuka puzzle berhasil dibuka.");
        }
    }

    // Fungsi ini bisa dipasang ke Tombol Keluar (Button -> On Click)
    public void ClosePuzzleUI()
    {
        if (puzzleUIPanel != null)
        {
            puzzleUIPanel.SetActive(false);

            // Kembalikan kursor mouse seperti semula (terkunci di tengah untuk gameplay FPS)
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            Debug.Log("Antarmuka puzzle ditutup.");
        }
    }
}