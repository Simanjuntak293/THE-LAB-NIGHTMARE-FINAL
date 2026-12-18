using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class PintuTeleport : MonoBehaviour
{
    [Header("Tujuan Teleport")]
    public Transform titikTujuan;
    public string teksInteraksi = "[E] Buka Pintu Toilet";
    public float jarakInteraksi = 3f;

    [Header("Efek Transisi & Suara Pintu")]
    public Image layarHitamFade;            // Opsional: Panel hitam full-screen di Canvas
    public float durasiFade = 0.35f;
    public AudioSource audioSource;
    public AudioClip suaraBukaPintu;

    [Header("Monolog Opsional Saat Masuk Pertama Kali")]
    [TextArea(2, 3)]
    public string dialogPertamaKali = "";

    private Transform _camTransform;
    private Transform _playerTransform;
    private bool _sedangDisorot = false;
    private bool _sudahPernahMasuk = false;
    private static bool _sedangProsesTeleport = false;
    private static PintuTeleport _pintuYangMemproses; // DIPERBAIKI: catat pintu mana yang sedang memproses

    void Start()
    {
        if (Camera.main != null)
            _camTransform = Camera.main.transform;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            _playerTransform = playerObj.transform;

        if (layarHitamFade != null)
        {
            Color c = layarHitamFade.color;
            c.a = 0f;
            layarHitamFade.color = c;
            layarHitamFade.gameObject.SetActive(false);
        }
    }

    // DIPERBAIKI: kalau scene di-restart / pindah scene saat teleport belum selesai,
    // status statis direset supaya semua pintu tidak macet setelah Restart.
    void OnDisable()
    {
        if (_pintuYangMemproses == this)
        {
            _sedangProsesTeleport = false;
            _pintuYangMemproses = null;
        }
    }

    void Update()
    {
        if (_sedangProsesTeleport || Time.timeScale == 0f || _camTransform == null) return;

        Ray ray = new Ray(_camTransform.position, _camTransform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, jarakInteraksi) &&
            (hit.transform == transform || hit.transform.IsChildOf(transform)))
        {
            if (!_sedangDisorot)
            {
                _sedangDisorot = true;
                TampilkanPrompt(true);
            }

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                MulaiTeleport();
            }
        }
        else if (_sedangDisorot)
        {
            _sedangDisorot = false;
            TampilkanPrompt(false);
        }
    }

    private void TampilkanPrompt(bool aktif)
    {
        // Menggunakan DialogText atau prompt khusus jika ada
        if (PromptManagerHelper.TeksPromptGlobal != null)
        {
            PromptManagerHelper.TeksPromptGlobal.text = teksInteraksi;
            PromptManagerHelper.TeksPromptGlobal.gameObject.SetActive(aktif);
        }
    }

    public void MulaiTeleport()
    {
        if (_sedangProsesTeleport || titikTujuan == null || _playerTransform == null) return;
        StartCoroutine(ProsesPindahRuangan());
    }

    private IEnumerator ProsesPindahRuangan()
    {
        _sedangProsesTeleport = true;
        _pintuYangMemproses = this;
        _sedangDisorot = false;
        TampilkanPrompt(false);

        if (audioSource != null && suaraBukaPintu != null)
            audioSource.PlayOneShot(suaraBukaPintu);

        // 1. Layar menggelap seolah membuka pintu dan melangkah masuk
        if (layarHitamFade != null)
        {
            layarHitamFade.gameObject.SetActive(true);
            float t = 0f;
            while (t < durasiFade)
            {
                t += Time.deltaTime;
                SetAlphaFade(Mathf.Clamp01(t / durasiFade));
                yield return null;
            }
        }

        // 2. Pindahkan posisi & arah hadap Player (matikan CharacterController sesaat)
        CharacterController cc = _playerTransform.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        _playerTransform.position = titikTujuan.position;
        _playerTransform.rotation = titikTujuan.rotation;
        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;

        yield return new WaitForSeconds(0.15f);

        // 3. Layar kembali terang di dalam ruangan baru
        if (layarHitamFade != null)
        {
            float t = 0f;
            while (t < durasiFade)
            {
                t += Time.deltaTime;
                SetAlphaFade(1f - Mathf.Clamp01(t / durasiFade));
                yield return null;
            }
            layarHitamFade.gameObject.SetActive(false);
        }

        // 4. Picu monolog karakter jika baru pertama kali masuk
        if (!_sudahPernahMasuk && !string.IsNullOrEmpty(dialogPertamaKali))
        {
            _sudahPernahMasuk = true;
            if (DialogManager.Instance != null)
                DialogManager.Instance.TampilkanSatuKalimat(dialogPertamaKali, 4f);
        }

        _sedangProsesTeleport = false;
        _pintuYangMemproses = null;
    }

    private void SetAlphaFade(float alpha)
    {
        Color c = layarHitamFade.color;
        c.a = alpha;
        layarHitamFade.color = c;
    }
}

// Penghubung otomatis ke teks prompt interaksi di Canvas
public static class PromptManagerHelper
{
    private static TextMeshProUGUI _cachedPrompt;
    public static TextMeshProUGUI TeksPromptGlobal
    {
        get
        {
            if (_cachedPrompt == null)
            {
                // DIPERBAIKI: GameObject.Find tidak bisa menemukan objek yang sedang nonaktif,
                // padahal teks "Tekan E Buka Pintu" sering dimatikan oleh Interactor.
                foreach (TextMeshProUGUI t in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
                {
                    if (t != null && t.name == "Tekan E Buka Pintu" && t.gameObject.scene.IsValid())
                    {
                        _cachedPrompt = t;
                        break;
                    }
                }
            }
            return _cachedPrompt;
        }
    }
}
