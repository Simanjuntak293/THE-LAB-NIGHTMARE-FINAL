using UnityEngine;

/// Memberi bonus item Edisi Premium sesaat setelah scene game dimulai, lalu menghapus dirinya.
public class BonusPremium : MonoBehaviour
{
    float _waktu;
    void Update()
    {
        _waktu += Time.unscaledDeltaTime;
        if (_waktu < 1.5f) return;                       // tunggu pemain & HUD siap
        AparPemain.BonusErlenmeyer(EdisiPremium.BONUS_ERLENMEYER);
        PesanLayar.Tampilkan("EDISI PREMIUM: kamu membawa " + EdisiPremium.BONUS_ERLENMEYER + " erlenmeyer bonus, kebal jatuh & kebal satpam.", 4f, new Color(1f, 0.78f, 0.25f));
        Destroy(gameObject);
    }
}
