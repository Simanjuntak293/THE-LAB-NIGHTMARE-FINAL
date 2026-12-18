// Gedung E & F ITK - tur kamera otomatis (animasi fly-through) melewati luar gedung, lobi,
// atrium, koridor lantai 2, ruang kelas, toilet & wastafel, lantai 3, lalu keluar lewat skylight.
// Titik rute diambil dari penanda di dalam model saat "Siapkan Scene".
using UnityEngine;

namespace GedungE
{
    public class TurKamera : MonoBehaviour
    {
        public Camera kamera;
        public Vector3[] titik;          // posisi kamera
        public Vector3[] lihat;          // titik yang dilihat
        [Tooltip("Lama perjalanan antar titik (detik)")] public float durasiPerTitik = 3.2f;
        public bool ulangiTerus = false;
        public bool mulaiOtomatis = false;

        public bool Berjalan { get; private set; }
        float t;
        Vector3 posAwal, posKamAwal; Quaternion rotAwal, rotKamAwal;
        CharacterController cc;

        void Start()
        {
            if (!kamera) kamera = GetComponentInChildren<Camera>();
            cc = GetComponent<CharacterController>();
            if (mulaiOtomatis) Mulai();
        }

        public void Mulai()
        {
            if (titik == null || titik.Length < 2 || !kamera) return;
            posAwal = transform.position; rotAwal = transform.rotation;
            posKamAwal = kamera.transform.localPosition; rotKamAwal = kamera.transform.localRotation;
            if (cc) cc.enabled = false;
            t = 0f; Berjalan = true;
        }

        public void Hentikan()
        {
            if (!Berjalan) return;
            Berjalan = false;
            transform.position = posAwal; transform.rotation = rotAwal;
            kamera.transform.localPosition = posKamAwal;
            kamera.transform.localRotation = rotKamAwal;
            if (cc) cc.enabled = true;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * ((2f * p1) + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        Vector3 Ambil(Vector3[] a, int i) { return a[Mathf.Clamp(i, 0, a.Length - 1)]; }

        void LateUpdate()
        {
            if (!Berjalan) return;
            t += Time.deltaTime / durasiPerTitik;
            int n = titik.Length - 1;
            if (t >= n)
            {
                if (ulangiTerus) t -= n; else { Hentikan(); return; }
            }
            int i = Mathf.FloorToInt(t);
            float u = Mathf.SmoothStep(0f, 1f, t - i);
            Vector3 pos = CatmullRom(Ambil(titik, i - 1), Ambil(titik, i), Ambil(titik, i + 1), Ambil(titik, i + 2), u);
            Vector3 tgt = CatmullRom(Ambil(lihat, i - 1), Ambil(lihat, i), Ambil(lihat, i + 1), Ambil(lihat, i + 2), u);
            kamera.transform.position = pos;
            Vector3 d = tgt - pos;
            if (d.sqrMagnitude > 1e-4f)
                kamera.transform.rotation = Quaternion.Slerp(kamera.transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-6f * Time.deltaTime));
            PintuInteraktif.BukaDekat(pos, 3.5f);
        }

        void OnDrawGizmosSelected()
        {
            if (titik == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i + 1 < titik.Length; i++) Gizmos.DrawLine(titik[i], titik[i + 1]);
            Gizmos.color = Color.yellow;
            for (int i = 0; i < titik.Length && lihat != null && i < lihat.Length; i++) Gizmos.DrawLine(titik[i], lihat[i]);
        }
    }
}
