using UnityEngine;
using UnityEngine.SceneManagement;

/// Lencana kecil "EDISI PREMIUM" di pojok kanan atas.
public class LencanaPremium : MonoBehaviour
{
    GUIStyle _gaya;
    void OnGUI()
    {
        if (GameManager.SudahBerakhir) return;
        bool menu = SceneManager.GetActiveScene().name == "menu";
        if (_gaya == null) _gaya = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
        _gaya.fontSize = Mathf.Max(11, (int)(Screen.height / (menu ? 32f : 55f)));
        _gaya.normal.textColor = new Color(1f, 0.78f, 0.25f, menu ? 1f : 0.75f);
        float w = Screen.width * 0.4f, h = _gaya.fontSize * 1.8f;
        GUI.Label(new Rect(Screen.width - w - Screen.width * 0.02f, Screen.height * (menu ? 0.04f : 0.012f), w, h), "★ EDISI PREMIUM", _gaya);
    }
}
