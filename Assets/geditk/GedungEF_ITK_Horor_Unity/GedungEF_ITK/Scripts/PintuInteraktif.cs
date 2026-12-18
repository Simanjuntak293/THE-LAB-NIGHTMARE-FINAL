// Gedung E & F ITK - pintu beranimasi (engsel berputar / kaca geser).
// Dipasang otomatis oleh menu "Gedung E & F ITK > Siapkan Scene".
// Bisa dipanggil dari script lain: pintu.Buka(posisiPemain), pintu.Tutup(), pintu.Toggle(posisiPemain).
using System.Collections.Generic;
using UnityEngine;

namespace GedungE
{
    public class PintuInteraktif : MonoBehaviour
    {
        public enum Jenis { Engsel, Geser }

        public Jenis jenis = Jenis.Engsel;
        [Tooltip("Sudut buka pintu engsel (derajat)")] public float sudutBuka = 95f;
        [Tooltip("Vektor geser saat terbuka (pintu kaca), dalam ruang lokal parent")] public Vector3 offsetGeser;
        [Tooltip("Kecepatan animasi")] public float kecepatan = 3.5f;
        [Tooltip("Pintu geser membuka sendiri jika pemain mendekat (sensor)")] public bool sensorOtomatis = true;
        public float jarakSensor = 3.2f;
        [Tooltip("Pintu engsel menutup sendiri setelah n detik (0 = tidak)")] public float tutupOtomatisDetik = 0f;
        [Tooltip("Daun pintu pasangan (pintu ganda) yang ikut terbuka/tertutup")] public PintuInteraktif pasangan;
        public AudioClip suaraBuka, suaraTutup;
        [Tooltip("Paksa sisi ayun daun (arah dalam ruang lokal parent), mis. ruang sempit yang ada barang di balik pintu. (0,0,0) = otomatis menjauhi pemain")]
        public Vector3 sisiBuka = Vector3.zero;

        [Header("Pemain (objek ber-tag Player)")]
        [Tooltip("Pintu engsel terbuka sendiri saat pemain mendekat dan menghadap pintu")]
        public bool bukaSaatDidekati = true;
        public float jarakDidekati = 1.4f;
        [Tooltip("Daun pintu tidak pernah menghalangi pemain (collider daun diabaikan untuk Character Controller pemain)")]
        public bool tembusPemain = true;

        [Header("Kunci (pintu kelas)")]
        [Tooltip("Pintu terkunci: pemain tidak bisa membuka/menembusnya sampai dibuka dengan keycard di keypad. Satpam tetap bisa.")]
        public bool terkunci = false;

        public bool Terbuka { get; private set; }
        public bool Terkunci { get { return terkunci; } }
        /// Dipanggil saat pemain mencoba membuka pintu yang terkunci (untuk pesan "terkunci").
        public static System.Action<PintuInteraktif> SaatDitolak;
        public static readonly List<PintuInteraktif> Semua = new List<PintuInteraktif>();
        /// Objek lain (mis. satpam) yang juga memicu sensor pintu kaca otomatis.
        public static readonly List<Transform> PemicuSensor = new List<Transform>();

        Quaternion rotTutup, rotTarget;
        Vector3 posTutup, posTarget;
        float timerTutup;
        Vector3 pusatDaun;          // titik tengah daun pintu (world), dipakai untuk arah ayun
        AudioSource audioSrc;
        Collider[] koliderDaun;
        Collider koliderPemainDiabaikan;
        static Transform pemain; static float cariPemainLagi;

        void Awake()
        {
            rotTutup = rotTarget = transform.localRotation;
            posTutup = posTarget = transform.localPosition;
            var r = GetComponentsInChildren<Renderer>();
            if (r.Length > 0)
            {
                Bounds b = r[0].bounds;
                foreach (var x in r) b.Encapsulate(x.bounds);
                pusatDaun = b.center;
                BatasTertutup = b;
            }
            else { pusatDaun = transform.position; BatasTertutup = new Bounds(transform.position, new Vector3(1f, 2.2f, 0.1f)); }
            if (suaraBuka || suaraTutup)
            {
                audioSrc = gameObject.AddComponent<AudioSource>();
                audioSrc.spatialBlend = 1f; audioSrc.playOnAwake = false;
            }
        }

        void Start()
        {
            koliderDaun = GetComponentsInChildren<Collider>(true);
            AbaikanPemain();
        }

        static Transform CariPemain()
        {
            if (pemain) return pemain;
            if (Time.unscaledTime < cariPemainLagi) return null;
            cariPemainLagi = Time.unscaledTime + 1f;
            var go = GameObject.FindWithTag("Player");
            if (go) pemain = go.transform;
            return pemain;
        }

        /// Buka kunci (dipakai keypad + keycard). Pasangan pintu ganda ikut terbuka kuncinya.
        public void BukaKunci()
        {
            terkunci = false;
            AbaikanPemain();
            if (pasangan && pasangan.terkunci) pasangan.BukaKunci();
        }

        /// Kunci lagi pintu ini (dan pasangannya).
        public void Kunci()
        {
            terkunci = true;
            KembalikanTabrakanPemain();
            if (pasangan && !pasangan.terkunci) pasangan.Kunci();
        }

        // pintu terkunci: daun pintu kembali menghalangi pemain
        void KembalikanTabrakanPemain()
        {
            if (koliderPemainDiabaikan == null || koliderDaun == null) return;
            foreach (var c in koliderDaun) if (c && c != koliderPemainDiabaikan) Physics.IgnoreCollision(koliderPemainDiabaikan, c, false);
            koliderPemainDiabaikan = null;
        }

        // daun pintu tidak bertabrakan dengan pemain -> pemain selalu bisa lewat (kecuali pintu terkunci)
        void AbaikanPemain()
        {
            if (!tembusPemain || koliderDaun == null || terkunci) return;
            var p = CariPemain();
            if (!p) return;
            Collider kp = p.GetComponent<CharacterController>();
            if (!kp) kp = p.GetComponentInChildren<CharacterController>();
            if (!kp) kp = p.GetComponentInChildren<Collider>();
            if (!kp || kp == koliderPemainDiabaikan) return;
            foreach (var c in koliderDaun) if (c && c != kp) Physics.IgnoreCollision(kp, c, true);
            koliderPemainDiabaikan = kp;
        }

        void OnEnable() { Semua.Add(this); }
        void OnDisable() { Semua.Remove(this); }

        /// Titik tengah daun pintu (dunia) - dipakai satpam untuk membuka pintu yang dilewatinya.
        public Vector3 PusatDaun { get { return pusatDaun; } }
        /// Batas daun pintu saat tertutup (dunia) = lubang pintu.
        public Bounds BatasTertutup { get; private set; }

        /// Dipakai pemain (tombol E). Pintu terkunci tidak bisa dibuka pemain; satpam memakai Buka() langsung.
        public void Toggle(Vector3 posisiPemain)
        {
            if (Terbuka) { Tutup(); return; }
            if (terkunci) { if (SaatDitolak != null) SaatDitolak(this); return; }
            Buka(posisiPemain);
        }

        public void Buka(Vector3 posisiPemain)
        {
            if (Terbuka) return;
            Terbuka = true;
            timerTutup = tutupOtomatisDetik;
            if (jenis == Jenis.Geser)
            {
                posTarget = posTutup + offsetGeser;
            }
            else
            {
                // pilih arah putar yang membuat daun pintu menjauhi pemain
                Vector3 r = pusatDaun - transform.position; r.y = 0f;
                Vector3 a = transform.position + Quaternion.Euler(0, sudutBuka, 0) * r;
                Vector3 b = transform.position + Quaternion.Euler(0, -sudutBuka, 0) * r;
                Vector3 p = posisiPemain; p.y = a.y;
                float s = (a - p).sqrMagnitude >= (b - p).sqrMagnitude ? sudutBuka : -sudutBuka;
                if (sisiBuka != Vector3.zero)
                {
                    Vector3 sisi = transform.parent ? transform.parent.TransformDirection(sisiBuka) : sisiBuka;
                    s = Vector3.Dot(a - transform.position, sisi) >= Vector3.Dot(b - transform.position, sisi) ? sudutBuka : -sudutBuka;
                }
                rotTarget = Quaternion.Euler(0, s, 0) * rotTutup;
            }
            if (audioSrc && suaraBuka) audioSrc.PlayOneShot(suaraBuka);
            if (pasangan && !pasangan.Terbuka) pasangan.Buka(posisiPemain);
        }

        public void Tutup()
        {
            if (!Terbuka) return;
            Terbuka = false;
            rotTarget = rotTutup; posTarget = posTutup;
            if (audioSrc && suaraTutup) audioSrc.PlayOneShot(suaraTutup);
            if (pasangan && pasangan.Terbuka) pasangan.Tutup();
        }

        void Update()
        {
            float t = 1f - Mathf.Exp(-kecepatan * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, rotTarget, t);
            transform.localPosition = Vector3.Lerp(transform.localPosition, posTarget, t);

            if (jenis == Jenis.Geser && sensorOtomatis)
            {
                bool ada = false;
                // satpam (pemicu sensor) selalu bisa membuka, walau pintu terkunci
                foreach (var pemicu in PemicuSensor)
                    if (pemicu && (pemicu.position - pusatDaun).sqrMagnitude < jarakSensor * jarakSensor) { ada = true; break; }
                if (!terkunci)                       // pemain hanya membuka pintu kaca yang tidak terkunci
                {
                    if (!ada)
                        foreach (var pm in PemainFPS.Semua)
                            if ((pm.transform.position - pusatDaun).sqrMagnitude < jarakSensor * jarakSensor) { ada = true; break; }
                    var cam = Camera.main;
                    if (!ada && cam && (cam.transform.position - pusatDaun).sqrMagnitude < jarakSensor * jarakSensor) ada = true;
                    var pp = CariPemain();           // pemain milik game (tag Player)
                    if (!ada && pp && pp.gameObject.activeInHierarchy && (pp.position - pusatDaun).sqrMagnitude < jarakSensor * jarakSensor) ada = true;
                }
                if (terkunci) { if (koliderPemainDiabaikan) KembalikanTabrakanPemain(); }
                else if (tembusPemain && !koliderPemainDiabaikan) AbaikanPemain();
                if (ada && !terkunci) Buka(pusatDaun); else Tutup();        // pintu kaca terkunci: butuh keycard
            }
            else
            {
                if (terkunci) { if (koliderPemainDiabaikan) KembalikanTabrakanPemain(); }
                else if (tembusPemain && !koliderPemainDiabaikan) AbaikanPemain();
                if (bukaSaatDidekati && !Terbuka && !terkunci)
                {
                    var p = CariPemain();
                    if (p && p.gameObject.activeInHierarchy)
                    {
                        Vector3 d = pusatDaun - p.position; d.y = 0f;
                        if (d.sqrMagnitude < jarakDidekati * jarakDidekati && d.sqrMagnitude > 1e-4f)
                        {
                            var cam = Camera.main;
                            Vector3 f = cam ? cam.transform.forward : p.forward; f.y = 0f;
                            if (f.sqrMagnitude < 1e-4f || Vector3.Dot(f.normalized, d.normalized) > 0.2f) Buka(p.position);
                        }
                    }
                }
                if (Terbuka && tutupOtomatisDetik > 0f)
                {
                    timerTutup -= Time.deltaTime;
                    if (timerTutup <= 0f) Tutup();
                }
            }
        }

        /// Dipakai tur kamera: buka semua pintu dalam radius tertentu.
        public static void BukaDekat(Vector3 pos, float radius)
        {
            foreach (var p in Semua)
                if ((p.pusatDaun - pos).sqrMagnitude < radius * radius) p.Buka(pos);
        }
    }
}
