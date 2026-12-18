using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDController : MonoBehaviour
{
    [Header("Referensi Komponen Player")]
    public StaminaDetakJantung staminaPlayer;
    public SenterPonsel senterPlayer;

    [Header("Elemen UI HUD")]
    public Slider staminaSlider;
    public Image fillStaminaImage;
    public TextMeshProUGUI senterStatusText;

    [Header("Efek Psikologis (Layar Panik)")]
    public Image panicOverlay;
    public float maxAlphaPanik = 0.45f;

    private Color warnaNormal = new Color(0.2f, 0.85f, 1f, 1f);
    private Color warnaLelah = new Color(0.9f, 0.2f, 0.2f, 1f);

    void Start()
    {
        if (staminaPlayer == null)
            staminaPlayer = FindAnyObjectByType<StaminaDetakJantung>();

        if (senterPlayer == null)
            senterPlayer = FindAnyObjectByType<SenterPonsel>();

        if (panicOverlay != null)
        {
            // Memastikan efek layar tidak menghalangi klik tombol pada UI lain
            panicOverlay.raycastTarget = false;
            Color c = panicOverlay.color;
            c.a = 0f;
            panicOverlay.color = c;
        }
    }

    void Update()
    {
        UpdateStaminaUI();
        UpdateSenterUI();
        UpdatePanicEffect();
    }

    void UpdateStaminaUI()
    {
        if (staminaPlayer == null || staminaSlider == null) return;

        staminaSlider.maxValue = staminaPlayer.maxStamina;
        staminaSlider.value = Mathf.Lerp(staminaSlider.value, staminaPlayer.currentStamina, Time.deltaTime * 10f);

        if (fillStaminaImage != null)
        {
            fillStaminaImage.color = staminaPlayer.SedangLelah ? warnaLelah : warnaNormal;
        }
    }

    void UpdateSenterUI()
    {
        if (senterPlayer == null || senterStatusText == null) return;

        if (senterPlayer.IsSenterNyala)
        {
            senterStatusText.text = "[F] Senter : NYALA";
            senterStatusText.color = Color.yellow;
        }
        else
        {
            senterStatusText.text = "[F] Senter : MATI";
            senterStatusText.color = Color.gray;
        }
    }

    void UpdatePanicEffect()
    {
        if (panicOverlay == null || staminaPlayer == null) return;

        float targetAlpha = 0f;

        // Efek panik aktif saat pemain berada di luar tempat persembunyian
        if (staminaPlayer.gameObject.activeInHierarchy)
        {
            float faktorLelah = 1f - (staminaPlayer.currentStamina / staminaPlayer.maxStamina);
            float faktorSatpam = 0f;

            if (staminaPlayer.posisiSatpam != null)
            {
                float jarak = Vector3.Distance(staminaPlayer.transform.position, staminaPlayer.posisiSatpam.position);
                faktorSatpam = Mathf.Clamp01(1f - (jarak / staminaPlayer.jarakBahayaSatpam));
            }

            float intensitas = Mathf.Max(faktorLelah * 0.6f, faktorSatpam);
            float denyut = (Mathf.Sin(Time.time * 6f) + 1f) * 0.5f * 0.1f * intensitas;
            targetAlpha = Mathf.Clamp01((intensitas * maxAlphaPanik) + denyut);
        }

        Color c = panicOverlay.color;
        c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 4f);
        panicOverlay.color = c;
    }
}