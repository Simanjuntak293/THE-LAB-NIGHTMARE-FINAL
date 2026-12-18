using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    public Transform spawnPoint;
    
    void Start()
    {
        CharacterController controller = GetComponent<CharacterController>();

        if (controller != null && spawnPoint != null)
        {
            // Matikan sementara agar posisinya bisa dipindah tanpa dicegah oleh fisika Unity
            controller.enabled = false; 
            
            // Pindahkan posisinya
            transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            
            // Nyalakan kembali
            controller.enabled = true;
        }
    }
}