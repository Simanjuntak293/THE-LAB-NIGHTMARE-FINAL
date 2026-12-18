using UnityEngine;
using UnityEngine.SceneManagement;

/// Suara langkah kaki pemain (rekaman asli "Footsteps Male" - u_xg7ssi08yr, Pixabay).
/// Bunyi tiap kali pemain menempuh satu langkah di tanah: jongkok pelan, jalan sedang, lari keras & rapat.
/// Dipasang otomatis ke objek bertag Player saat scene dimuat.
[RequireComponent(typeof(CharacterController))]
public class LangkahPemain : MonoBehaviour
{
    [Range(0f, 1f)] public float volumeJalan = 0.45f;
    [Range(0f, 1f)] public float volumeLari = 0.75f;
    [Range(0f, 1f)] public float volumeJongkok = 0.18f;

    CharacterController _cc;
    AudioSource _src;
    Component _gerak; System.Reflection.PropertyInfo _pJongkok;
    float _jarak;
    Vector3 _posLalu; bool _ada;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Daftar() { SceneManager.sceneLoaded -= SaatDimuat; SceneManager.sceneLoaded += SaatDimuat; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void SetelahDimuat() { Pasang(); }

    static void SaatDimuat(Scene s, LoadSceneMode m) { Pasang(); }

    static void Pasang()
    {
        var p = GameObject.FindWithTag("Player");
        if (p && p.GetComponent<CharacterController>() && !p.GetComponent<LangkahPemain>()) p.AddComponent<LangkahPemain>();
    }

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _src = gameObject.AddComponent<AudioSource>();
        _src.playOnAwake = false; _src.spatialBlend = 0f; _src.priority = 100;
        foreach (var c in GetComponents<Component>())
            if (c && c.GetType().Name == "playerMovement") { _gerak = c; _pJongkok = c.GetType().GetProperty("IsCrouching"); }
    }

    void OnEnable() { _ada = false; _jarak = 0f; }

    void Update()
    {
        if (Time.timeScale <= 0f || GameManager.SudahBerakhir) return;
        Vector3 pos = transform.position;
        if (!_ada) { _posLalu = pos; _ada = true; return; }
        Vector3 d = pos - _posLalu; d.y = 0f;
        _posLalu = pos;
        float laju = d.magnitude / Mathf.Max(Time.deltaTime, 1e-4f);
        if (!_cc.isGrounded || laju < 0.6f || d.magnitude > 2f) { _jarak = Mathf.Min(_jarak, 0.6f); return; }   // diam / di udara / teleport

        bool jongkok = _gerak != null && _pJongkok != null && (bool)_pJongkok.GetValue(_gerak);
        float panjangLangkah = 0.9f + laju * 0.22f;              // jalan 5 m/s ~2 m, lari 8 m/s ~2.7 m
        _jarak += d.magnitude;
        if (_jarak < panjangLangkah) return;
        _jarak = 0f;

        var klip = SuaraLangkahAsli.Acak();
        if (!klip) return;
        float vol = jongkok ? volumeJongkok : (laju > 6.2f ? volumeLari : volumeJalan);
        _src.pitch = Random.Range(0.93f, 1.07f) * (laju > 6.2f ? 1.05f : 1f);
        _src.PlayOneShot(klip, vol);
    }
}
