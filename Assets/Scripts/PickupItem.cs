using UnityEngine;

public class PickupItem : MonoBehaviour, IInteractable
{
    [SerializeField] private string itemName = "Spidol";

    public string GetInteractPrompt()
    {
        return "Tekan E untuk mengambil " + itemName;
    }

    public void Interact()
    {
        // Menambahkan jumlah item ke GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddSpidol();
        }
        else
        {
            Debug.LogWarning("GameManager tidak ditemukan di Scene!");
        }

        // Menghapus objek spidol dari area permainan (FR-2.2)
        Destroy(gameObject);
    }
}