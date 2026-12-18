using UnityEngine;
using TMPro; // Diperlukan untuk TextMeshPro

public class HidingLocker : MonoBehaviour, IInteractable
{
    [Header("Prompt Settings")]
    [SerializeField] private string enterPrompt = "Tekan E untuk Bersembunyi";
    [SerializeField] private string exitPrompt = "Tekan E untuk Keluar dari Locker";

    [Header("Hiding Position")]
    [SerializeField] private Transform exitPoint; // Titik keluar pemain di depan locker

    [Header("HUD Status Settings")]
    [SerializeField] private TextMeshProUGUI stealthStatusText; // Tarik teks HUD ke sini

    private bool isHidden = false;
    private GameObject playerObject;
    private float waktuMasuk = -10f; // DIPERBAIKI: jeda supaya tombol E yang sama tidak langsung mengeluarkan pemain

    public string GetInteractPrompt()
    {
        return isHidden ? exitPrompt : enterPrompt;
    }

    public void Interact()
    {
        if (!isHidden)
        {
            EnterHiding();
        }
    }

    private void Update()
    {
        // DIPERBAIKI: abaikan saat game di-pause, dan beri jeda 0.25 detik setelah masuk
        if (!isHidden || Time.timeScale == 0f) return;
        if (Time.unscaledTime - waktuMasuk < 0.25f) return;

        // Jika pemain sedang bersembunyi, tekan tombol E untuk keluar
        if (Input.GetKeyDown(KeyCode.E))
        {
            ExitHiding();
        }
    }

    private void EnterHiding()
    {
        isHidden = true;
        waktuMasuk = Time.unscaledTime;

        if (playerObject == null)
        {
            playerObject = GameObject.FindWithTag("Player");
        }

        if (playerObject != null)
        {
            playerObject.SetActive(false);
            Debug.Log("Pemain masuk dan bersembunyi di dalam locker.");
        }
        PandanganLoker.Mulai(transform, exitPoint);       // pandangan gelap dari celah-celah pintu loker

        // Ubah teks HUD menjadi status Bersembunyi
        if (stealthStatusText != null)
        {
            stealthStatusText.text = "Status player : Bersembunyi (Aman)";
            stealthStatusText.color = Color.green;
        }
    }

    private void ExitHiding()
    {
        PandanganLoker.Selesai();
        if (playerObject != null)
        {
            if (exitPoint != null)
            {
                playerObject.transform.position = exitPoint.position;
            }
            else
            {
                playerObject.transform.position = transform.position - (transform.forward * 1.5f);
            }

            playerObject.SetActive(true);
        }

        isHidden = false;
        Debug.Log("Pemain keluar dari locker.");

        // Kembalikan teks HUD ke status normal
        if (stealthStatusText != null)
        {
            stealthStatusText.text = "Status player : Terlihat";
            stealthStatusText.color = Color.white;
        }
    }
}
