using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class Interactor : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactRange = 3f;
    [SerializeField] private LayerMask interactLayer;
    [SerializeField] private TextMeshProUGUI promptText; // Hubungkan ke UI HUD teks "Tekan E"
    [SerializeField] private InputActionReference interactAction;

    private IInteractable _currentInteractable;

    // DIPERBAIKI: teks prompt ini juga dipakai PintuTeleport (dan mungkin KursiEnding / MobilEnding / ItemSenjataEnding).
    // Dulu Interactor mematikan teks itu SETIAP frame saat tidak melihat IInteractable, sehingga prompt
    // milik script lain langsung hilang. Sekarang Interactor hanya mematikan teks yang ia nyalakan sendiri.
    private bool _promptDariSaya = false;

    private void OnEnable()
    {
        if (interactAction != null && interactAction.action != null)
        {
            interactAction.action.Enable();
            interactAction.action.performed += OnInteractPerformed;
        }
    }

    private void OnDisable()
    {
        if (interactAction != null && interactAction.action != null)
        {
            interactAction.action.performed -= OnInteractPerformed;
            interactAction.action.Disable();
        }

        // Player dibekukan (catatan / keypad / ending) -> script ini mati dan Update tidak jalan,
        // jadi teks "Tekan E ..." yang sedang tampil harus disembunyikan sekarang supaya tidak menimpa panel.
        _currentInteractable = null;
        if (_promptDariSaya && promptText != null) promptText.gameObject.SetActive(false);
        _promptDariSaya = false;
    }

    void Update()
    {
        CheckForInteractable();
    }

    private void CheckForInteractable()
    {
        if (Camera.main == null) return;

        // Saat catatan sedang dibaca, sembunyikan teks prompt supaya tidak menimpa panel catatan
        if (NoteInteractable.SedangMembaca)
        {
            _currentInteractable = null;
            if (promptText != null && promptText.gameObject.activeSelf) promptText.gameObject.SetActive(false);
            _promptDariSaya = false;
            return;
        }

        // Membuat garis raycast dari kamera utama player ke arah depan
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactLayer))
        {
            // Memeriksa apakah objek yang disentuh memiliki komponen IInteractable
            if (hit.collider.TryGetComponent(out IInteractable interactable))
            {
                _currentInteractable = interactable;
                if (promptText != null)
                {
                    promptText.text = interactable.GetInteractPrompt(); // Menampilkan teks prompt
                    promptText.gameObject.SetActive(true);
                    _promptDariSaya = true;
                }
                return;
            }
        }

        // Jika tidak ada objek interaktif di depan player
        _currentInteractable = null;
        if (_promptDariSaya && promptText != null) promptText.gameObject.SetActive(false);
        _promptDariSaya = false;
    }

    private void OnInteractPerformed(InputAction.CallbackContext context)
    {
        // Eksekusi fungsi Interact saat tombol E ditekan
        if (_currentInteractable != null)
        {
            _currentInteractable.Interact();
        }
    }
}
