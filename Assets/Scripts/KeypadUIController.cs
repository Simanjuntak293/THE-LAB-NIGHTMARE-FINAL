using System;
using TMPro;
using UnityEngine;

public class KeypadUIController : MonoBehaviour
{
    [Header("Referensi UI")]
    public GameObject keypadPanel;
    public TMP_Text displayText;

    [Header("Komponen yang Dijeda Saat Keypad Buka")]
    public Behaviour[] scriptsToDisable;

    private string currentInput = "";
    private string targetCode = "1234";
    private int maxLength = 6;
    private Action onSuccessCallback;

    private void Awake()
    {
        if (keypadPanel != null)
        {
            keypadPanel.SetActive(false);
        }
        UpdateDisplay();
    }

    public void OpenKeypad(string correctCode, Action onSuccess, int codeLength = 4)
    {
        targetCode = correctCode;
        onSuccessCallback = onSuccess;
        maxLength = Mathf.Max(1, codeLength);
        currentInput = "";
        UpdateDisplay();

        if (keypadPanel != null)
        {
            keypadPanel.SetActive(true);
        }

        SetGameplayInputEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseKeypad()
    {
        if (keypadPanel != null)
        {
            keypadPanel.SetActive(false);
        }

        currentInput = "";
        UpdateDisplay();
        onSuccessCallback = null;

        SetGameplayInputEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void PressDigit(string digit)
    {
        if (currentInput.Length >= maxLength) return;
        currentInput += digit;
        UpdateDisplay();
    }

    public void ClearInput()
    {
        currentInput = "";
        UpdateDisplay();
    }

    public void SubmitCode()
    {
        if (currentInput == targetCode)
        {
            Action success = onSuccessCallback;
            CloseKeypad();
            success?.Invoke();
        }
        else
        {
            currentInput = "";
            UpdateDisplay();
        }
    }

    private void UpdateDisplay()
    {
        if (displayText != null)
        {
            displayText.text = string.IsNullOrEmpty(currentInput) ? "----" : currentInput;
        }
    }

    private void SetGameplayInputEnabled(bool enabled)
    {
        foreach (Behaviour script in scriptsToDisable)
        {
            if (script != null)
            {
                script.enabled = enabled;
            }
        }
    }
}