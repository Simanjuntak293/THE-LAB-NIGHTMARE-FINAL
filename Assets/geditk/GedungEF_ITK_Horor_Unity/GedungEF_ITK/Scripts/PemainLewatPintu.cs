// Gedung E & F ITK - membuat Player (Character Controller milik game) bisa lewat pintu sambil BERDIRI.
// Aktif otomatis saat Play (tidak mengubah scene, tidak perlu dipasang manual).
//  * Semua collider pintu/kusen diabaikan oleh Player.
//  * Layar kiri-bawah menampilkan benda yang menahan Player (nama, tinggi sentuhan dari kaki).
//  * Kalau Player menekan maju di depan pintu tapi tertahan benda apa pun, Player dipindah ke balik pintu.
//  * F10 = pindai penghalang setinggi kepala di sekitar Player. F9 = sembunyikan/tampilkan info.
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace GedungE
{
    public class PemainLewatPintu : MonoBehaviour
    {
        public static bool tampilkanInfo = false;   // info debug di kiri-bawah: tekan F9 untuk menampilkan
        public static bool bantuLewatPintu = true;

        static readonly string[] kataPintu = { "pintu", "kusen", "door", "engsel", "ambang" };

        CharacterController cc;
        readonly HashSet<Collider> diabaikan = new HashSet<Collider>();
        readonly HashSet<string> sudahDilog = new HashSet<string>();
        readonly List<string> baris = new List<string>();
        float infoHingga, waktuMulai, pindaiLagi, macet, jedaBantu;

        // ---------------------------------------------------------------- pemasang otomatis
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Mulai()
        {
            var g = new GameObject("PemainLewatPintu_Pemasang");
            g.hideFlags = HideFlags.HideAndDontSave;
            g.AddComponent<Pemasang>();
        }

        class Pemasang : MonoBehaviour
        {
            float cekLagi;
            void Update()
            {
                if (Time.unscaledTime < cekLagi) return;
                cekLagi = Time.unscaledTime + 0.5f;
                var cc = CariCC();
                if (cc == null) return;
                if (!cc.GetComponent<PemainLewatPintu>()) cc.gameObject.AddComponent<PemainLewatPintu>();
                Destroy(gameObject);
            }
        }

        static CharacterController CariCC()
        {
            var go = GameObject.FindWithTag("Player");
            if (go)
            {
                var c = go.GetComponent<CharacterController>();
                if (!c) c = go.GetComponentInChildren<CharacterController>();
                if (c) return c;
            }
            foreach (var c in CariObjek.Semua<CharacterController>())          // tanpa tag: pakai CC pertama yang bukan NPC
                if (c && c.gameObject.activeInHierarchy && c.GetComponent<UnityEngine.AI.NavMeshAgent>() == null) return c;
            return null;
        }

        // ---------------------------------------------------------------- Player
        void Awake() { cc = GetComponent<CharacterController>(); waktuMulai = Time.unscaledTime; }

        void Start() { BebaskanSemuaPintu(); }

        static bool SeperatiPintu(Transform t)
        {
            for (int i = 0; i < 2 && t != null; i++, t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                foreach (var k in kataPintu) if (n.Contains(k)) return true;
            }
            return false;
        }

        // pintu terkunci, atau pintu yang harus dibuka dengan E (tembusPemain = false, mis. pintu Lab Terpadu 2), tetap menghalangi
        static bool MilikPintuTerkunci(Collider c)
        {
            var p = c.GetComponentInParent<PintuInteraktif>();
            return p != null && (p.Terkunci || !p.tembusPemain);
        }

        void Bebaskan(Collider c)
        {
            if (!cc || !c || c == cc || c.transform.IsChildOf(transform) || diabaikan.Contains(c)) return;
            if (MilikPintuTerkunci(c)) return;          // pintu kelas terkunci tetap menghalangi (butuh keycard)
            Physics.IgnoreCollision(cc, c, true);
            diabaikan.Add(c);
        }

        void BebaskanSemuaPintu()
        {
            int n = 0;
            foreach (var c in CariObjek.Semua<Collider>(true))
                if (c && SeperatiPintu(c.transform)) { Bebaskan(c); n++; }
            Debug.Log("[PemainLewatPintu] " + n + " collider pintu/kusen dibebaskan untuk Player.");
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var c = hit.collider;
            if (!c || diabaikan.Contains(c)) return;
            if (hit.normal.y > 0.6f) return;                                    // lantai/tangga
            if (SeperatiPintu(c.transform)) { Bebaskan(c); Catat("dibebaskan: " + Path(c.transform)); return; }
            float tinggi = hit.point.y - cc.bounds.min.y;
            Catat(string.Format("MENAHAN: {0}  | kena di {1:0.00} m dari kaki | normal.y {2:0.0}", Path(c.transform), tinggi, hit.normal.y));
        }

        void Update()
        {
            if (Masukan.Ditekan(KeyCode.F9)) tampilkanInfo = !tampilkanInfo;
            if (Masukan.Ditekan(KeyCode.F10)) Pindai();
            if (Time.unscaledTime > pindaiLagi && Time.unscaledTime - waktuMulai < 3f) { pindaiLagi = Time.unscaledTime + 1.5f; BebaskanSemuaPintu(); }
        }

        // ---------------------------------------------------------------- bantu lewat pintu
        void LateUpdate()
        {
            if (!cc || !bantuLewatPintu || !cc.enabled) return;
            Vector2 inp = Masukan.Gerak();
            Vector3 v = cc.velocity; v.y = 0f;
            if (inp.sqrMagnitude < 0.09f || v.magnitude > 0.7f) { macet = 0f; return; }
            macet += Time.deltaTime;
            if (macet < 0.2f || Time.unscaledTime < jedaBantu) return;

            var cam = Camera.main; Transform rt = cam ? cam.transform : transform;
            Vector3 f = rt.forward; f.y = 0f; Vector3 r = rt.right; r.y = 0f;
            if (f.sqrMagnitude < 1e-4f) return;
            f.Normalize(); r.Normalize();
            Vector3 arah = f * inp.y + r * inp.x;
            if (arah.sqrMagnitude < 1e-4f) return;
            arah.Normalize();

            float kakiY = cc.bounds.min.y;
            Vector3 kaki = new Vector3(transform.position.x, kakiY, transform.position.z);
            PintuInteraktif pilih = null; float skor = -1f; Vector3 tujuan = Vector3.zero;
            foreach (var p in PintuInteraktif.Semua)
            {
                if (!p) continue;
                if (p.Terkunci && !p.Terbuka) continue;                            // terkunci: harus pakai keycard
                if (!p.tembusPemain && !p.Terbuka) continue;                       // pintu "buka dengan E": tidak dibuka/ditembus otomatis
                Bounds b = p.BatasTertutup;
                bool sepanjangX = b.size.x >= b.size.z;
                Vector3 sumbu = sepanjangX ? Vector3.right : Vector3.forward;   // sepanjang dinding
                Vector3 normal = sepanjangX ? Vector3.forward : Vector3.right;  // menembus dinding
                Vector3 d = kaki - b.center; d.y = 0f;
                float lat = Vector3.Dot(d, sumbu), dep = Vector3.Dot(d, normal);
                float lebar = sepanjangX ? b.extents.x : b.extents.z;
                if (Mathf.Abs(lat) > lebar + 0.2f || Mathf.Abs(dep) > 1.3f) continue;
                if (kakiY < b.min.y - 0.9f || kakiY > b.min.y + 0.9f) continue;
                float searah = Vector3.Dot(arah, normal);
                if (Mathf.Abs(searah) < 0.35f) continue;
                float tanda = Mathf.Sign(searah);
                if (tanda * dep > 0.45f) continue;                                  // sudah di seberang
                float s = Mathf.Abs(searah) - Mathf.Abs(dep) * 0.2f;
                if (s <= skor) continue;
                skor = s; pilih = p;
                float latBaru = Mathf.Clamp(lat, -Mathf.Max(0f, lebar - 0.3f), Mathf.Max(0f, lebar - 0.3f));
                Vector3 dasar = new Vector3(b.center.x, transform.position.y, b.center.z) + sumbu * latBaru;
                tujuan = dasar + normal * (tanda * 0.95f);
                // cari titik seberang yang kosong (sedikit ditinggikan, lalu jatuh oleh gravitasi)
                float naik = Mathf.Max(0f, b.min.y - kakiY) + 0.15f;
                foreach (float jauh in new[] { 0.95f, 1.25f, 0.75f })
                {
                    Vector3 cbn = dasar + normal * (tanda * jauh) + Vector3.up * naik;
                    Vector3 pusat = cbn + transform.rotation * cc.center;
                    float rr = cc.radius * 0.95f, ph = Mathf.Max(0f, cc.height * 0.5f - cc.radius);
                    if (!Physics.CheckCapsule(pusat + Vector3.down * ph, pusat + Vector3.up * ph, rr, ~0, QueryTriggerInteraction.Ignore))
                    { tujuan = cbn; break; }
                }
            }
            if (pilih == null) return;
            pilih.Buka(transform.position);
            transform.position = tujuan;
            Physics.SyncTransforms();
            macet = 0f; jedaBantu = Time.unscaledTime + 0.6f;
            Catat("dibantu lewat: " + pilih.name);
        }

        // ---------------------------------------------------------------- pindai penghalang setinggi kepala
        void Pindai()
        {
            if (!cc) return;
            float kaki = cc.bounds.min.y;
            Vector3 p = transform.position;
            Vector3 maju = Camera.main ? Camera.main.transform.forward : transform.forward; maju.y = 0f;
            if (maju.sqrMagnitude < 1e-4f) maju = Vector3.forward;
            maju.Normalize();

            var ketemu = new Dictionary<Collider, float>();
            for (int i = 0; i < 2; i++)
            {
                Vector3 c0 = p + maju * (i * 0.9f);
                var a = new Vector3(c0.x, kaki + 1.1f, c0.z);
                var b = new Vector3(c0.x, kaki + 2.1f, c0.z);
                foreach (var c in Physics.OverlapCapsule(a, b, 0.55f, ~0, QueryTriggerInteraction.Collide))
                {
                    if (!c || c == cc || c.transform.IsChildOf(transform) || diabaikan.Contains(c)) continue;
                    if (!ketemu.ContainsKey(c)) ketemu[c] = (c.ClosestPoint(p) - p).sqrMagnitude;
                }
            }
            var daftar = new List<KeyValuePair<Collider, float>>(ketemu);
            daftar.Sort((x, y) => x.Value.CompareTo(y.Value));
            baris.Clear();
            baris.Add("PINDAI KEPALA (1.1 - 2.1 m dari kaki, radius 0.55 m di depan Player): " + daftar.Count + " collider");
            var sb = new StringBuilder();
            for (int i = 0; i < daftar.Count && i < 6; i++)
            {
                var c = daftar[i].Key;
                var mc = c as MeshCollider;
                string s = string.Format("{0}  | tinggi {1:0.00}..{2:0.00} m{3}{4}", Path(c.transform), c.bounds.min.y - kaki, c.bounds.max.y - kaki,
                    c.isTrigger ? " | trigger" : "", mc != null && mc.convex ? " | CONVEX" : "");
                baris.Add(s); sb.AppendLine(s);
            }
            infoHingga = Time.unscaledTime + 12f;
            Debug.Log("[PemainLewatPintu] " + baris[0] + "\n" + sb);
        }

        // ---------------------------------------------------------------- tampilan
        void Catat(string teks)
        {
            if (baris.Count > 0 && baris[0].StartsWith("PINDAI") && Time.unscaledTime < infoHingga) return;
            baris.RemoveAll(s => s == teks);
            baris.Add(teks);
            while (baris.Count > 5) baris.RemoveAt(0);
            infoHingga = Time.unscaledTime + 6f;
            if (sudahDilog.Count > 300) sudahDilog.Clear();
            if (sudahDilog.Add(teks)) Debug.Log("[PemainLewatPintu] " + teks);
        }

        static string Path(Transform t)
        {
            string s = t.name;
            for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        void OnGUI()
        {
            if (!tampilkanInfo) return;
            bool petunjuk = Time.unscaledTime - waktuMulai < 20f;
            bool ada = Time.unscaledTime < infoHingga && baris.Count > 0;
            if (!petunjuk && !ada) return;
            var sb = new StringBuilder();
            if (petunjuk) sb.AppendLine("F10 = cek apa yang menahan kepala di pintu   |   F9 = sembunyikan info ini");
            if (ada) foreach (var s in baris) sb.AppendLine(s);
            float h = 22f * (baris.Count + 1) + 8f;
            var r = new Rect(10f, Screen.height - h - 10f, Mathf.Min(Screen.width - 20f, 1100f), h);
            GUI.Box(r, "");
            GUI.Label(new Rect(r.x + 6f, r.y + 4f, r.width - 12f, r.height - 8f), sb.ToString());
        }
    }
}
