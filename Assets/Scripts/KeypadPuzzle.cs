using UnityEngine;
using TMPro; 

public class KeypadPuzzle : MonoBehaviour, IInteractable
{
    [Header("Prompt Settings")]
    [SerializeField] private string interactPrompt = "Tekan E untuk Menggunakan Keypad";

    [Header("Keypad Settings")]
    [SerializeField] private string correctPassword = "123"; 
    private string currentInput = "";

    [Header("HUD Settings")]
    [SerializeField] private TextMeshProUGUI inputDisplayText;   
    [SerializeField] private TextMeshProUGUI statusDisplayText;  

    [Header("Door Targets")]
    // KODE YANG DIUBAH: Menggunakan Array ([]) agar bisa memuat banyak pintu sekaligus
    [SerializeField] private TeleportDoor[] targetDoors; 

    public string GetInteractPrompt()
    {
        return interactPrompt;
    }

    public void Interact()
    {
        Debug.Log("Keypad diakses.");
    }

    public void PressButton(string number)
    {
        if (currentInput.Length < correctPassword.Length + 2)
        {
            currentInput += number;
            UpdateInputDisplay();
        }
    }

    public void PressEnter()
    {
        CheckPassword();
    }

    public void PressClear()
    {
        currentInput = "";
        UpdateInputDisplay();
        if (statusDisplayText != null) statusDisplayText.text = ""; 
    }

    private void CheckPassword()
    {
        if (currentInput == correctPassword)
        {
            if (statusDisplayText != null)
            {
                statusDisplayText.text = "Sandi Benar";
                statusDisplayText.color = Color.green; 
            }
            
            // KODE YANG DIUBAH: Membuka kunci semua pintu yang dimasukkan ke Inspector
            foreach (TeleportDoor door in targetDoors)
            {
                if (door != null)
                {
                    door.BukaKunci();
                }
            }

            StartCoroutine(ResetDisplayDelay(1.5f));
        }
        else
        {
            if (statusDisplayText != null)
            {
                statusDisplayText.text = "Password Salah";
                statusDisplayText.color = Color.red; 
            }
            StartCoroutine(ResetDisplayDelay(1.5f));
        }
    }

    private System.Collections.IEnumerator ResetDisplayDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        currentInput = "";
        UpdateInputDisplay();
        if (statusDisplayText != null) statusDisplayText.text = ""; 
    }

    private void UpdateInputDisplay()
    {
        if (inputDisplayText != null) inputDisplayText.text = currentInput;
    }
}