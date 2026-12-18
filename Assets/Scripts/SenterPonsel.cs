using UnityEngine;

public class SenterPonsel : MonoBehaviour
{
    [Header("Komponen Senter")]
    public Light lampuSenter;
    public KeyCode tombolSenter = KeyCode.F;
    public bool nyalaSaatMulai = false;

    [Header("Audio Opsional")]
    public AudioSource audioSenter;
    public AudioClip suaraKlik;

    private bool isNyala;
    public bool IsSenterNyala => isNyala;

    void Start()
    {
        isNyala = nyalaSaatMulai;
        if (lampuSenter != null)
        {
            lampuSenter.enabled = isNyala;
        }
    }

    void Update()
    {
        // Abaikan input jika game sedang di-pause atau berakhir
        if (Time.timeScale == 0f) return;

        if (Input.GetKeyDown(tombolSenter))
        {
            ToggleSenter();
        }
    }

    public void ToggleSenter()
    {
        if (lampuSenter == null) return;

        isNyala = !isNyala;
        lampuSenter.enabled = isNyala;

        if (audioSenter != null && suaraKlik != null)
        {
            audioSenter.PlayOneShot(suaraKlik);
        }
    }
}