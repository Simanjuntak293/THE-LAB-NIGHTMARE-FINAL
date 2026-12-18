using UnityEngine;

/// Menutup objek 'target' setiap kali objek ini diaktifkan (mis. kotak konfirmasi di menu jeda selalu tertutup
/// saat menu jeda dibuka lagi).
public class TutupSaatAktif : MonoBehaviour
{
    public GameObject target;
    void OnEnable() { if (target) target.SetActive(false); }
}
