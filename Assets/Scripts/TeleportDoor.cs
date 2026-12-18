using UnityEngine;

public class TeleportDoor : MonoBehaviour, IInteractable
{
    [Header("Status Pintu")]
    public bool isUnlocked = false; // Akan diubah jadi true secara otomatis oleh Keypad

    [Header("Teleport Settings")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform teleportDestination;

    // Menentukan teks yang muncul saat player mengarahkan kamera ke pintu
    public string GetInteractPrompt()
    {
        if (isUnlocked)
        {
            return "Tekan E untuk Buka Pintu (Pergi ke ITK)";
        }
        else
        {
            return "Pintu Terkunci (Butuh Sandi Keypad)";
        }
    }

    // Fungsi yang dipanggil saat player menekan E
    public void Interact()
    {
        if (isUnlocked)
        {
            if (playerTransform != null && teleportDestination != null)
            {
                // Matikan CharacterController sementara
                CharacterController cc = playerTransform.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;

                // Pindahkan posisi pemain ke titik tujuan (ITK)
                playerTransform.position = teleportDestination.position;
                playerTransform.rotation = teleportDestination.rotation;

                // Nyalakan kembali CharacterController
                if (cc != null) cc.enabled = true;
                
                Debug.Log("Teleport berhasil via Pintu!");
            }
        }
    }
    
    // Fungsi ini akan dipanggil oleh Keypad saat sandi benar
    public void BukaKunci()
    {
        isUnlocked = true;
        Debug.Log("Kunci pintu terbuka!");
    }
}