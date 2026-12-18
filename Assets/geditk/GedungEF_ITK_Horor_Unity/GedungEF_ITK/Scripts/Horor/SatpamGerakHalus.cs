// Gedung E & F ITK - Mode Horor: membuat satpam (SatpamAI milik game kamu) bergerak luwes, tidak kaku.
//  - kecepatan mengikuti status SatpamAI: Patrol (jalan santai), Search (jalan cepat), Chase (lari)
//  - berbelok halus (tidak patah-patah), sempat berhenti & menoleh kiri-kanan di tiap titik patroli
//  - animasi jalan/lari prosedural: kaki melangkah sesuai jarak tempuh (tidak meluncur), lengan berayun,
//    badan naik-turun, napas saat diam; kepala menatap pemain saat mengejar
//  - senter di tangan kanan, suara langkah kaki 3D (dibuat dari kode, tanpa file audio)
//  - membuka pintu kelas yang dilewati, memicu pintu kaca otomatis
// Script SatpamAI TIDAK diubah: script ini hanya membaca statusnya (lewat refleksi), jadi tidak bentrok.
// Bisa juga dipasang ke model satpam milikmu sendiri: jika punya Animator + controller, parameter
// kecepatan (Speed) diisi otomatis; jika humanoid tanpa controller, anggota badan digerakkan lewat otot humanoid.
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

namespace GedungE
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class SatpamGerakHalus : MonoBehaviour
    {
        [Header("Kecepatan per status SatpamAI (m/detik)")]
        public float kecepatanPatroli = 1.25f;
        public float kecepatanCari = 2.1f;
        public float kecepatanKejar = 3.7f;
        [Tooltip("Derajat per detik")] public float kecepatanBelok = 200f;
        public float percepatan = 5f;

        [Header("Berhenti & menoleh di titik patroli")]
        public Vector2 lamaBerhenti = new Vector2(1.2f, 3.2f);
        public float sudutMenoleh = 60f;

        [Header("Kerangka (diisi otomatis oleh menu Mode Horor)")]
        public Transform panggul;
        public Transform badan, kepala, lenganAtasL, lenganAtasR, lenganBawahL, lenganBawahR, pahaL, pahaR, betisL, betisR;
        [Tooltip("Panjang satu langkah (m) saat berjalan")] public float panjangLangkah = 0.68f;

        [Header("Model sendiri (opsional)")]
        public Animator animator;
        public string parameterKecepatan = "Speed";
        [Tooltip("Model humanoid tanpa controller: seberapa turun lengan dari pose-T (0..1)")] public float lenganTurunHumanoid = 0.62f;

        [Header("Senter & suara")]
        public Light senter;
        public bool senterNyala = true;
        public bool suaraLangkah = true;
        [Range(0f, 1f)] public float volumeLangkah = 0.55f;

        [Header("Pintu")]
        public bool bukaPintu = true;
        public float jarakPintu = 1.7f;
        [Tooltip("Tutup kembali pintu yang dibuka satpam setelah selesai memeriksa ruangan")]
        public bool tutupPintuKembali = true;

        [Header("Anti macet")]
        [Tooltip("Jika saat patroli satpam tidak maju selama ini (detik), lanjut ke titik patroli berikutnya")]
        public float batasMacet = 4f;

        NavMeshAgent agent;
        Component ai;
        FieldInfo fStatus, fPemain, fIndeks, fTitik;
        Vector3 posCekMacet; float timerMacet;
        class PintuDibuka { public PintuInteraktif pintu; public int tahap; }
        readonly System.Collections.Generic.List<PintuDibuka> pintuSaya = new System.Collections.Generic.List<PintuDibuka>();
        Quaternion rPanggul, rBadan, rKepala, rLAL, rLAR, rLBL, rLBR, rPL, rPR, rBL, rBR;
        Vector3 pPanggul;
        float fase, amp, lari, faseLalu, berhentiSisa, tolehYaw, tolehTarget, tolehTimer, cekPintu, yawDasar;
        Vector3 tujuanLalu; bool adaTujuan;
        AudioSource audioLangkah;
        bool adalahMonster;          // monster tidak bersuara langkah
        static AudioClip klipLangkah;
        bool punyaParamKecepatan;
        HumanPoseHandler pose; HumanPose hp; float[] ototAwal; int[] idxOtot;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.updateRotation = false;
            agent.acceleration = percepatan;
            agent.angularSpeed = 720f;
            agent.autoBraking = true;
            if (agent.stoppingDistance > 0.35f) agent.stoppingDistance = 0.2f;
            foreach (var c in GetComponents<Component>())
            {
                if (c == null || c.GetType().Name != "SatpamAI") continue;
                ai = c;
                fStatus = c.GetType().GetField("currentState", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                fPemain = c.GetType().GetField("player", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                fIndeks = c.GetType().GetField("currentWaypointIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                fTitik = c.GetType().GetField("waypoints", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            }
            if (panggul) { rPanggul = panggul.localRotation; pPanggul = panggul.localPosition; }
            if (badan) rBadan = badan.localRotation;
            if (kepala) rKepala = kepala.localRotation;
            if (lenganAtasL) rLAL = lenganAtasL.localRotation;
            if (lenganAtasR) rLAR = lenganAtasR.localRotation;
            if (lenganBawahL) rLBL = lenganBawahL.localRotation;
            if (lenganBawahR) rLBR = lenganBawahR.localRotation;
            if (pahaL) rPL = pahaL.localRotation;
            if (pahaR) rPR = pahaR.localRotation;
            if (betisL) rBL = betisL.localRotation;
            if (betisR) rBR = betisR.localRotation;
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (animator && animator.runtimeAnimatorController)
                foreach (var p in animator.parameters)
                    if (p.name == parameterKecepatan && p.type == AnimatorControllerParameterType.Float) punyaParamKecepatan = true;
            if (animator && !animator.runtimeAnimatorController && animator.avatar && animator.avatar.isHuman) SiapkanHumanoid();
            if (senter) senter.enabled = senterNyala;
            if (suaraLangkah)
            {
                audioLangkah = gameObject.AddComponent<AudioSource>();
                audioLangkah.spatialBlend = 1f; audioLangkah.rolloffMode = AudioRolloffMode.Linear;
                audioLangkah.minDistance = 1.5f; audioLangkah.maxDistance = 22f; audioLangkah.playOnAwake = false;
                if (!klipLangkah) klipLangkah = BuatKlipLangkah();
            }
            fase = Random.value * 6.283f;
        }

        void OnEnable() { PintuInteraktif.PemicuSensor.Add(transform); }
        void OnDisable() { PintuInteraktif.PemicuSensor.Remove(transform); }

        // Satpam tidak maju saat patroli (titik tak terjangkau / terhalang) -> pindah ke titik patroli berikutnya.
        void CekMacet(string st)
        {
            if (st != "Patrol" || berhentiSisa > 0f || agent.pathPending)
            { timerMacet = 0f; posCekMacet = transform.position; return; }
            bool rusak = agent.pathStatus == NavMeshPathStatus.PathInvalid;
            timerMacet += Time.deltaTime;
            if (!rusak && timerMacet < batasMacet) return;
            bool tidakMaju = (transform.position - posCekMacet).sqrMagnitude < 0.3f * 0.3f;
            if (rusak || (tidakMaju && agent.remainingDistance > 0.6f)) LewatiTitik();
            timerMacet = 0f; posCekMacet = transform.position;
        }

        void LewatiTitik()
        {
            if (ai == null || fIndeks == null || fTitik == null) return;
            var titik = fTitik.GetValue(ai) as Transform[];
            if (titik == null || titik.Length == 0) return;
            int i = ((int)fIndeks.GetValue(ai) + 1) % titik.Length;
            fIndeks.SetValue(ai, i);
            if (titik[i]) agent.SetDestination(titik[i].position);
        }

        string Status()
        {
            if (ai == null || fStatus == null) return "Patrol";
            object v = fStatus.GetValue(ai);
            return v != null ? v.ToString() : "Patrol";
        }

        Transform Pemain()
        {
            if (ai == null || fPemain == null) return null;
            return fPemain.GetValue(ai) as Transform;
        }

        void Update()
        {
            if (!agent.enabled || !agent.isOnNavMesh) { Animasikan(0f); return; }
            string st = Status();
            float target = st == "Chase" ? kecepatanKejar : (st == "Search" ? kecepatanCari : kecepatanPatroli);
            agent.speed = Mathf.MoveTowards(agent.speed, target, 6f * Time.deltaTime);

            // --- berhenti sejenak & menoleh saat berganti titik patroli
            Vector3 tujuan = agent.destination;
            if (st == "Patrol")
            {
                if (adaTujuan && (tujuan - tujuanLalu).sqrMagnitude > 0.25f && (transform.position - tujuanLalu).sqrMagnitude < 1.2f)
                {
                    berhentiSisa = Random.Range(lamaBerhenti.x, lamaBerhenti.y);
                    tolehTimer = 0f; yawDasar = transform.eulerAngles.y;
                }
            }
            else berhentiSisa = 0f;
            tujuanLalu = tujuan; adaTujuan = true;
            if (berhentiSisa > 0f)
            {
                berhentiSisa -= Time.deltaTime;
                agent.isStopped = true;
                tolehTimer -= Time.deltaTime;
                if (tolehTimer <= 0f) { tolehTarget = Random.Range(-sudutMenoleh, sudutMenoleh); tolehTimer = Random.Range(0.7f, 1.4f); }
                // badan ikut berputar sedikit -> pandangan satpam (SatpamAI) menyapu sekeliling
                transform.rotation = Quaternion.Euler(0f, yawDasar + tolehYaw * 0.45f, 0f);
                if (berhentiSisa <= 0f) { agent.isStopped = false; tolehTarget = 0f; }
            }
            else if (agent.isStopped) agent.isStopped = false;
            CekMacet(st);

            // --- berbelok halus ke arah gerak
            Vector3 v = agent.desiredVelocity; v.y = 0f;
            if (v.sqrMagnitude < 0.01f) { v = agent.velocity; v.y = 0f; }
            if (v.sqrMagnitude > 0.01f && berhentiSisa <= 0f)
            {
                Quaternion q = Quaternion.LookRotation(v.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, q, kecepatanBelok * Time.deltaTime);
            }

            // --- kepala menatap pemain saat mengejar
            if (st == "Chase")
            {
                var p = Pemain();
                if (p && p.gameObject.activeInHierarchy)
                {
                    Vector3 d = transform.InverseTransformPoint(p.position);
                    tolehTarget = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -70f, 70f);
                }
            }
            else if (berhentiSisa <= 0f) tolehTarget = Mathf.MoveTowards(tolehTarget, 0f, 90f * Time.deltaTime);
            tolehYaw = Mathf.Lerp(tolehYaw, tolehTarget, 1f - Mathf.Exp(-4f * Time.deltaTime));

            float laju = new Vector3(agent.velocity.x, 0f, agent.velocity.z).magnitude;
            Animasikan(laju);

            cekPintu -= Time.deltaTime;
            if (bukaPintu && cekPintu <= 0f && laju > 0.2f) { cekPintu = 0.2f; BukaPintuDepan(); }
            if (tutupPintuKembali) UrusPintuSaya(st);
        }

        // Pintu yang dibuka satpam: masuk ruangan (menjauh) -> kembali ke pintu -> keluar melewati pintu -> pintu ditutup.
        // Jika satpam hanya lewat lalu pergi jauh (> 14 m), pintunya juga ditutup kembali.
        void UrusPintuSaya(string st)
        {
            for (int i = pintuSaya.Count - 1; i >= 0; i--)
            {
                var e = pintuSaya[i];
                if (!e.pintu || !e.pintu.Terbuka) { pintuSaya.RemoveAt(i); continue; }
                Vector3 d = e.pintu.PusatDaun - transform.position; d.y = 0f;
                float jarak = d.magnitude;
                if (e.tahap == 0 && jarak > 2.6f) e.tahap = 1;            // sudah masuk memeriksa ruangan
                else if (e.tahap == 1 && jarak < 1.4f) e.tahap = 2;       // kembali ke pintu
                else if (e.tahap == 2 && jarak > 1.9f) e.tahap = 3;       // sudah keluar melewati pintu
                bool selesai = e.tahap == 3 || (e.tahap >= 1 && jarak > 14f);
                if (!selesai || st != "Patrol" || AdaOrangDiPintu(e.pintu)) continue;
                e.pintu.Tutup();
                pintuSaya.RemoveAt(i);
                if (e.tahap == 3 && berhentiSisa <= 0f && d.sqrMagnitude > 0.01f)
                {
                    // berhenti sebentar & menoleh ke pintu yang ditutupnya
                    berhentiSisa = 0.8f; tolehTimer = 5f; tolehTarget = 0f;
                    yawDasar = Quaternion.LookRotation(d.normalized, Vector3.up).eulerAngles.y;
                }
            }
        }

        bool AdaOrangDiPintu(PintuInteraktif p)
        {
            var pm = Pemain();
            if (pm && pm.gameObject.activeInHierarchy && JarakDatar(pm.position, p.PusatDaun) < 1.5f) return true;
            var cam = Camera.main;
            return cam && JarakDatar(cam.transform.position, p.PusatDaun) < 1.5f;
        }

        static float JarakDatar(Vector3 a, Vector3 b) { a.y = b.y = 0f; return (a - b).magnitude; }

        // apakah titik (pintu) berada di jalur NavMesh satpam dalam 4 m ke depan
        bool DiJalur(Vector3 titik)
        {
            var jalur = agent.path;
            var c = jalur != null ? jalur.corners : null;
            if (c == null || c.Length == 0) return true;
            Vector3 a = transform.position; float tempuh = 0f;
            for (int i = 0; i < c.Length && tempuh < 4f; i++)
            {
                Vector3 b = c[i];
                if (JarakKeGaris(titik, a, b) < 0.9f) return true;
                tempuh += JarakDatar(a, b); a = b;
            }
            return false;
        }

        static float JarakKeGaris(Vector3 p, Vector3 a, Vector3 b)
        {
            p.y = a.y = b.y = 0f;
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return (a + ab * t - p).magnitude;
        }

        void BukaPintuDepan()
        {
            foreach (var p in PintuInteraktif.Semua)
            {
                if (!p || p.Terbuka || p.jenis != PintuInteraktif.Jenis.Engsel) continue;
                Vector3 d = p.PusatDaun - transform.position;
                if (Mathf.Abs(d.y - 1f) > 1.6f) continue;
                d.y = 0f;
                if (d.sqrMagnitude > jarakPintu * jarakPintu) continue;
                if (Vector3.Dot(transform.forward, d.normalized) < 0.1f) continue;
                if (!DiJalur(p.PusatDaun)) continue;            // hanya pintu yang benar-benar dilewati
                p.Buka(transform.position);
                if (tutupPintuKembali) pintuSaya.Add(new PintuDibuka { pintu = p });
            }
        }

        // ------------------------------------------------------------------ animasi
        void Animasikan(float laju)
        {
            float dt = Time.deltaTime;
            amp = Mathf.Lerp(amp, Mathf.Clamp01(laju / 1.1f), 1f - Mathf.Exp(-6f * dt));
            lari = Mathf.Lerp(lari, Mathf.Clamp01((laju - 2.0f) / 1.5f), 1f - Mathf.Exp(-4f * dt));
            float langkah = panjangLangkah * (1f + 0.55f * lari);
            fase += laju / (2f * langkah) * 2f * Mathf.PI * dt;
            if (fase > 1000f) fase -= 2f * Mathf.PI * 150f;

            // suara langkah: tiap kali kaki menapak (sin melewati nol)
            float s = Mathf.Sin(fase);
            if (audioLangkah && amp > 0.25f && Mathf.Sign(s) != Mathf.Sign(faseLalu)
                && !(adalahMonster = adalahMonster || GetComponent("MonsterNyawa") != null || GetComponent("MonsterAnimasi") != null))
            {
                // rekaman asli "Footsteps Male" (Pixabay) kalau ada; cadangan: klip lama
                var asli = SuaraLangkahAsli.Acak();
                audioLangkah.pitch = Random.Range(0.92f, 1.06f) * (1f + 0.08f * lari);
                audioLangkah.PlayOneShot(asli ? asli : klipLangkah, volumeLangkah * (asli ? 1.1f : 1f) * (0.6f + 0.6f * lari) * amp);
            }
            faseLalu = s;

            if (animator && punyaParamKecepatan) animator.SetFloat(parameterKecepatan, laju);
            if (pose != null) { AnimasiHumanoid(s); return; }
            if (!panggul) return;

            float c = Mathf.Cos(fase), t = Time.time;
            float aKaki = (24f + 16f * lari) * amp, aLutut = (38f + 40f * lari) * amp, aLengan = (20f + 25f * lari) * amp;
            float napas = Mathf.Sin(t * 1.7f) * (1f - amp);

            panggul.localPosition = pPanggul + new Vector3(0f, (Mathf.Cos(2f * fase) * 0.018f - 0.012f) * amp - 0.04f * lari, 0f);
            panggul.localRotation = rPanggul * Quaternion.Euler(0f, s * 6f * amp, -s * 2.5f * amp);
            if (badan) badan.localRotation = rBadan * Quaternion.Euler(3f * amp + 9f * lari + napas * 1.3f, -s * 9f * amp + tolehYaw * 0.3f, 0f);
            if (kepala) kepala.localRotation = rKepala * Quaternion.Euler(-3f * amp - 6f * lari + napas * 0.6f, tolehYaw * 0.7f + s * 3f * amp, 0f);

            if (pahaL) pahaL.localRotation = rPL * Quaternion.Euler(-s * aKaki, 0f, 0f);
            if (pahaR) pahaR.localRotation = rPR * Quaternion.Euler(s * aKaki, 0f, 0f);
            if (betisL) betisL.localRotation = rBL * Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(fase + 1.3f)) * aLutut + 4f * amp, 0f, 0f);
            if (betisR) betisR.localRotation = rBR * Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(fase + 1.3f + Mathf.PI)) * aLutut + 4f * amp, 0f, 0f);

            if (lenganAtasL) lenganAtasL.localRotation = rLAL * Quaternion.Euler(s * aLengan + napas * 1.5f, 0f, -3f - 6f * lari);
            if (lenganBawahL) lenganBawahL.localRotation = rLBL * Quaternion.Euler(-(8f + 14f * amp + 50f * lari) - Mathf.Max(0f, s) * 12f * amp, 0f, 0f);
            // tangan kanan memegang senter: ayun kecil agar sorotan tetap stabil
            if (lenganAtasR) lenganAtasR.localRotation = rLAR * Quaternion.Euler(-s * aLengan * 0.3f + c * 1.5f * amp, 0f, 2f);
            if (lenganBawahR) lenganBawahR.localRotation = rLBR * Quaternion.Euler(-12f * lari + napas, -tolehYaw * 0.15f, 0f);
        }

        void SiapkanHumanoid()
        {
            pose = new HumanPoseHandler(animator.avatar, animator.transform);
            pose.GetHumanPose(ref hp);
            ototAwal = (float[])hp.muscles.Clone();
            string[] nama = { "Left Upper Leg Front-Back", "Right Upper Leg Front-Back", "Left Lower Leg Stretch", "Right Lower Leg Stretch",
                              "Left Arm Front-Back", "Right Arm Front-Back", "Left Arm Down-Up", "Right Arm Down-Up",
                              "Left Forearm Stretch", "Right Forearm Stretch", "Head Turn Left-Right", "Spine Front-Back" };
            idxOtot = new int[nama.Length];
            for (int i = 0; i < nama.Length; i++) idxOtot[i] = System.Array.IndexOf(HumanTrait.MuscleName, nama[i]);
        }

        void AnimasiHumanoid(float s)
        {
            pose.GetHumanPose(ref hp);
            var m = hp.muscles;
            System.Action<int, float> atur = (i, v) => { if (idxOtot[i] >= 0) m[idxOtot[i]] = Mathf.Clamp(ototAwal[idxOtot[i]] + v, -1f, 1f); };
            float a = amp * (0.55f + 0.3f * lari);
            atur(0, s * a); atur(1, -s * a);
            atur(2, -Mathf.Max(0f, Mathf.Sin(fase + 1.3f)) * a * 0.9f); atur(3, -Mathf.Max(0f, Mathf.Sin(fase + 1.3f + Mathf.PI)) * a * 0.9f);
            atur(4, -s * a * 0.6f); atur(5, s * a * 0.6f);
            atur(6, -lenganTurunHumanoid); atur(7, -lenganTurunHumanoid);
            atur(8, 0.25f + 0.2f * lari); atur(9, 0.25f + 0.2f * lari);
            atur(10, -tolehYaw / 80f); atur(11, 0.05f + 0.15f * lari);
            hp.muscles = m;
            pose.SetHumanPose(ref hp);
        }

        static AudioClip BuatKlipLangkah()
        {
            int sr = 44100, n = (int)(sr * 0.16f);
            var data = new float[n];
            var rnd = new System.Random(7);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.18f; lp2 += (lp - lp2) * 0.35f;
                float tumit = Mathf.Exp(-t * 70f) * (lp2 * 2.4f + Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.55f);
                float gesek = (t > 0.035f ? Mathf.Exp(-(t - 0.035f) * 45f) : 0f) * lp * 0.7f;
                data[i] = Mathf.Clamp(tumit + gesek, -1f, 1f) * 0.9f;
            }
            var clip = AudioClip.Create("LangkahSatpam", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
