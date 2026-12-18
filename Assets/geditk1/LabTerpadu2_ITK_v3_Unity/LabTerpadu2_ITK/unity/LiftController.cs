using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lift 3 lantai Gedung Laboratorium Terpadu 2 ITK.
/// Kabin naik-turun, pintu geser membuka otomatis saat pemain berdiri di depan lift
/// pada lantai mana pun, lalu menutup kembali.
///
/// Diisi otomatis oleh editor tool (ITK -> Tempatkan Pintu dan Lift Lab Terpadu 2).
/// Arah geser tiap daun dihitung otomatis (menjauhi daun pasangannya), jadi tetap benar
/// apa pun konversi sumbu yang dilakukan Unity saat mengimpor OBJ.
/// </summary>
[AddComponentMenu("ITK/Lift Controller")]
public class LiftController : MonoBehaviour
{
    [System.Serializable]
    public class Lantai
    {
        public string nama = "Lantai";
        [Tooltip("Ketinggian lantai dalam koordinat dunia.")]
        public float tinggiY;
        public Transform daunKiri;
        public Transform daunKanan;
        [Tooltip("Titik di depan pintu lift tempat pemain memanggil lift.")]
        public Transform titikTunggu;

        [HideInInspector] public Vector3 posKiriTutup, posKananTutup, arahKiri, arahKanan;
    }

    [Header("Bagian Lift")]
    public Transform kabin;
    public List<Lantai> lantai = new List<Lantai>();

    [Header("Gerak")]
    public float kecepatanKabin = 1.6f;
    [Tooltip("Jarak geser tiap daun (m). Bawaan setengah lebar bukaan = 0.55.")]
    public float jarakGeser = 0.55f;
    public float durasiPintu = 1.1f;
    public float tahanTerbuka = 3.5f;

    [Header("Pemanggil")]
    public float jarakPanggil = 2.6f;
    public string tagPemain = "Player";
    [Tooltip("Tombol untuk naik/turun satu lantai saat berada di dalam kabin.")]
    public KeyCode tombolNaik = KeyCode.PageUp;
    public KeyCode tombolTurun = KeyCode.PageDown;

    [Header("Status")]
    [SerializeField] private int lantaiSekarang = 0;
    [SerializeField] private bool sibuk = false;

    private Transform pemain;
    public int LantaiSekarang => lantaiSekarang;
    public bool Sibuk => sibuk;

    void Awake()
    {
        foreach (var L in lantai)
        {
            if (L.daunKiri == null || L.daunKanan == null) continue;
            L.posKiriTutup = L.daunKiri.position;
            L.posKananTutup = L.daunKanan.position;
            // daun menggeser menjauhi pasangannya
            Vector3 cKiri = PusatDaun(L.daunKiri);
            Vector3 cKanan = PusatDaun(L.daunKanan);
            Vector3 tengah = (cKiri + cKanan) * 0.5f;
            L.arahKiri = Datar(cKiri - tengah).normalized;
            L.arahKanan = Datar(cKanan - tengah).normalized;
        }
        if (kabin != null && lantai.Count > 0)
        {
            var p = kabin.position;
            kabin.position = new Vector3(p.x, lantai[0].tinggiY, p.z);
        }
    }

    Vector3 PusatDaun(Transform daun)
    {
        var r = daun.GetComponentInChildren<Renderer>();
        return r != null ? r.bounds.center : daun.position;
    }

    static Vector3 Datar(Vector3 v) { v.y = 0f; return v; }

    void Start()
    {
        if (!string.IsNullOrEmpty(tagPemain))
        {
            var go = GameObject.FindGameObjectWithTag(tagPemain);
            if (go != null) pemain = go.transform;
        }
        if (pemain == null && Camera.main != null) pemain = Camera.main.transform;
    }

    void Update()
    {
        if (sibuk || pemain == null || lantai.Count == 0) return;

        // di dalam kabin: PageUp / PageDown pindah lantai
        if (kabin != null && Vector3.Distance(Datar(pemain.position), Datar(kabin.position)) < 1.0f
            && Mathf.Abs(pemain.position.y - kabin.position.y) < 2.5f)
        {
            if (Input.GetKeyDown(tombolNaik) && lantaiSekarang < lantai.Count - 1)
            { StartCoroutine(Antar(lantaiSekarang + 1)); return; }
            if (Input.GetKeyDown(tombolTurun) && lantaiSekarang > 0)
            { StartCoroutine(Antar(lantaiSekarang - 1)); return; }
        }

        for (int i = 0; i < lantai.Count; i++)
        {
            var t = lantai[i].titikTunggu;
            if (t == null) continue;
            if (Vector3.Distance(pemain.position, t.position) <= jarakPanggil)
            {
                StartCoroutine(Layani(i));
                return;
            }
        }
    }

    public void PanggilKe(int i)
    {
        if (!sibuk && i >= 0 && i < lantai.Count) StartCoroutine(Layani(i));
    }

    IEnumerator Layani(int tujuan)
    {
        sibuk = true;
        if (tujuan != lantaiSekarang)
        {
            yield return GerakPintu(lantaiSekarang, 1f, 0f);
            yield return GerakKabin(tujuan, null);
            lantaiSekarang = tujuan;
        }
        yield return GerakPintu(tujuan, 0f, 1f);
        yield return new WaitForSeconds(tahanTerbuka);
        yield return GerakPintu(tujuan, 1f, 0f);
        sibuk = false;
    }

    IEnumerator Antar(int tujuan)
    {
        sibuk = true;
        yield return GerakPintu(lantaiSekarang, 1f, 0f);
        yield return GerakKabin(tujuan, pemain);
        lantaiSekarang = tujuan;
        yield return GerakPintu(tujuan, 0f, 1f);
        yield return new WaitForSeconds(tahanTerbuka);
        yield return GerakPintu(tujuan, 1f, 0f);
        sibuk = false;
    }

    IEnumerator GerakKabin(int tujuan, Transform penumpang)
    {
        if (kabin == null) yield break;
        float target = lantai[tujuan].tinggiY;
        var cc = penumpang != null ? penumpang.GetComponent<CharacterController>() : null;
        while (Mathf.Abs(kabin.position.y - target) > 0.001f)
        {
            float y0 = kabin.position.y;
            float y1 = Mathf.MoveTowards(y0, target, kecepatanKabin * Time.deltaTime);
            kabin.position = new Vector3(kabin.position.x, y1, kabin.position.z);
            if (penumpang != null)
            {
                if (cc != null) cc.enabled = false;
                penumpang.position += Vector3.up * (y1 - y0);
                if (cc != null) cc.enabled = true;
            }
            yield return null;
        }
    }

    IEnumerator GerakPintu(int i, float dari, float ke)
    {
        var L = lantai[i];
        if (L.daunKiri == null || L.daunKanan == null) yield break;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.05f, durasiPintu);
            float k = Mathf.SmoothStep(dari, ke, Mathf.Clamp01(t));
            L.daunKiri.position = L.posKiriTutup + L.arahKiri * jarakGeser * k;
            L.daunKanan.position = L.posKananTutup + L.arahKanan * jarakGeser * k;
            yield return null;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.7f);
        foreach (var L in lantai)
            if (L.titikTunggu != null) Gizmos.DrawWireSphere(L.titikTunggu.position, jarakPanggil);
    }
}
