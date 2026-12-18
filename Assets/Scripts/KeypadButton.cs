using UnityEngine;

public class KeypadButton : MonoBehaviour
{
    [Header("Keypad Reference")]
    [SerializeField] private KeypadPuzzle keypadPuzzle; // Tarik objek Keypad utama ke sini
    [SerializeField] private string buttonValue;        // Masukkan angka ("0"-"9") atau "enter" / "clear"

    private void OnMouseDown()
    {
        if (keypadPuzzle == null) return;

        if (buttonValue == "enter")
        {
            keypadPuzzle.PressEnter();
        }
        else if (buttonValue == "clear")
        {
            keypadPuzzle.PressClear();
        }
        else
        {
            keypadPuzzle.PressButton(buttonValue);
        }
        
        Debug.Log("Tombol ditekan: " + buttonValue);
    }
}