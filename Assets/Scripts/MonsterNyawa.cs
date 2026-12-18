using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// Nyawa monster: berkurang saat disemprot APAR (lihat AparPemain). Habis -> monster tumbang, mengerut,
/// lenyap dalam asap, lalu PertarunganMonster membuka dinding tak terlihat di sekitar Lab Terpadu 2.
public class MonsterNyawa : MonoBehaviour
{
    public float nyawaMaks = 150f;
    [Tooltip("Tampilkan bar nyawa di atas layar (dinyalakan PertarunganMonster saat monster muncul)")]
    public bool tampilBar = false;
    public string namaTampil = "MONSTER";

    public float Nyawa { get; private set; }
    public bool Mati { get; private set; }
    public static System.Action<MonsterNyawa> SaatMati;

    float _kedipHingga;
    GUIStyle _gaya;

    void Awake() { Nyawa = nyawaMaks; }

    /// Dipanggil AparPemain setiap 0.1 detik selama semprotan mengenai monster.
    public void Kena(float kerusakan)
    {
        if (Mati || kerusakan <= 0f) return;
        Nyawa = Mathf.Max(0f, Nyawa - kerusakan);
        _kedipHingga = Time.time + 0.15f;
        tampilBar = true;
        if (Nyawa <= 0f) StartCoroutine(Tumbang());
    }

    IEnumerator Tumbang()
    {
        Mati = true;
        var ai = GetComponent<SatpamAI>(); if (ai) ai.enabled = false;
        var gerak = GetComponent<GedungE.SatpamGerakHalus>(); if (gerak) gerak.enabled = false;
        var ag = GetComponent<NavMeshAgent>(); if (ag) { if (ag.isOnNavMesh) ag.ResetPath(); ag.enabled = false; }
        var ma = GetComponent<MonsterAnimasi>(); if (ma) ma.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        var anim = GetComponentInChildren<Animator>();
        if (anim && anim.runtimeAnimatorController) { anim.SetFloat("Speed", 0f); anim.SetBool("Lumpuh", true); anim.speed = 1.6f; }
        PesanLayar.Tampilkan("Monster itu menjerit dan tumbang!", 3f, new Color(1f, 0.55f, 0.45f));

        // menggeliat 1.5 detik, lalu mengerut & tenggelam ke tanah dalam asap putih
        yield return new WaitForSeconds(1.5f);
        var asap = AparPemain.BuatAsap(transform, 1.0f, 3f);
        Vector3 s0 = transform.localScale, p0 = transform.position;
        float t = 0f;
        while (t < 2.5f)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 2.5f);
            transform.localScale = s0 * Mathf.Lerp(1f, 0.05f, k);
            transform.position = p0 + Vector3.down * 0.6f * k;
            yield return null;
        }
        if (asap) { asap.transform.SetParent(null, true); var em = asap.emission; em.rateOverTime = 0f; Destroy(asap.gameObject, 3f); }
        tampilBar = false;
        if (SaatMati != null) SaatMati(this);
        gameObject.SetActive(false);
    }

    void OnGUI()
    {
        if (!tampilBar || Mati || Time.timeScale <= 0f || GameManager.SudahBerakhir) return;
        if (_gaya == null) _gaya = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        int fs = Mathf.Max(13, Screen.height / 46); _gaya.fontSize = fs;
        float w = Screen.width * 0.36f, h = fs * 0.75f, x = (Screen.width - w) / 2f, y = fs * 2.6f;
        _gaya.normal.textColor = new Color(1f, 0.85f, 0.8f);
        GUI.Label(new Rect(x, y - fs * 1.5f, w, fs * 1.4f), namaTampil, _gaya);
        GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(new Rect(x - 3, y - 3, w + 6, h + 6), Texture2D.whiteTexture);
        GUI.color = Time.time < _kedipHingga ? Color.white : new Color(0.75f, 0.08f, 0.1f, 0.95f);
        GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(Nyawa / nyawaMaks), h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
