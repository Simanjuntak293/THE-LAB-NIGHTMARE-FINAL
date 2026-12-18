// Gedung E & F ITK - motor yang bisa dinaiki.
//   Dekati motor lalu "Tekan E naik motor".
//   W / S = gas / rem-mundur, A / D = belok, Spasi = rem, Shift = gas penuh,
//   V = ganti kamera (orang ketiga / orang pertama), F = lampu depan, R = tegakkan motor, E = turun.
// Animasi: standar samping naik-turun, motor miring saat parkir dan saat menikung,
// roda berputar, setang berbelok, lampu depan, suara mesin (dibuat dari kode, tanpa file audio).
// Fisika: arkade sederhana (Rigidbody + 2 bola di roda + kotak badan), aman untuk Unity 2021 - Unity 6.
using UnityEngine;

namespace GedungE
{
    [RequireComponent(typeof(Rigidbody))]
    public class MotorKendaraan : MonoBehaviour
    {
        [Header("Bagian (dipasang otomatis oleh Siapkan Scene)")]
        public Transform visual;
        public Transform kemudi, rodaDepan, rodaBelakang, standar, titikDuduk;
        public Vector3 kakiStandarLokal = new Vector3(0.23f, -0.32f, -0.12f);
        public Light lampuDepan;
        public float jariRodaDepan = 0.30f, jariRodaBelakang = 0.31f, jarakSumbu = 1.41f;
        public float panjang = 2.05f;

        [Header("Performa")]
        [Tooltip("m/detik (16.7 = 60 km/jam)")] public float kecepatanMaks = 16.7f;
        public float percepatan = 5.0f;
        public float pengereman = 10f;
        public float kecepatanMundur = 2.0f;
        public float sudutBelokMaks = 32f;
        public float miringParkir = 7f;
        public bool suaraMesin = true;

        public static MotorKendaraan Aktif { get; private set; }
        public bool Dikendarai { get { return pengendara != null; } }
        public float KecepatanKmj { get { return Mathf.Abs(kecepatan) * 3.6f; } }

        Rigidbody rb;
        PemainFPS pengendara;
        Camera kam; Transform kamInduk; Vector3 kamPos; Quaternion kamRot;
        float kecepatan, belok, yaw, yawKamera, putarD, putarB, miring, angguk, transisi;
        Vector2 masukan; bool rem, gasPenuh;
        Quaternion kemudiAwal, rodaDepanAwal, rodaBelakangAwal, standarAwal;
        Vector3 sumbuStandar = Vector3.right; float tandaStandar = 1f, sisiStandar = 1f;
        bool kameraKetiga = true;
        float orbitYaw, orbitPitch = 14f, lihatYaw, lihatPitch, diamMouse;
        int frameNaik = -10;
        AudioSource audioMesin;
        string pesan; float pesanTimer;
        static AudioClip klipMesin;

        // ------------------------------------------------------------------ siklus
        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.mass = 190f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            if (!visual) visual = transform;
            if (kemudi) kemudiAwal = kemudi.localRotation;
            if (rodaDepan) rodaDepanAwal = rodaDepan.localRotation;
            if (rodaBelakang) rodaBelakangAwal = rodaBelakang.localRotation;
            if (standar)
            {
                standarAwal = standar.localRotation;
                sumbuStandar = Quaternion.Inverse(standar.rotation) * transform.right;
                Vector3 a = Quaternion.AngleAxis(80f, sumbuStandar) * kakiStandarLokal;
                Vector3 b = Quaternion.AngleAxis(-80f, sumbuStandar) * kakiStandarLokal;
                tandaStandar = a.y > b.y ? 1f : -1f;
                float x = transform.InverseTransformPoint(standar.position).x;
                sisiStandar = Mathf.Abs(x) > 0.001f ? Mathf.Sign(x) : 1f;
            }
            yaw = transform.eulerAngles.y;
            if (lampuDepan) lampuDepan.enabled = false;
            TerapkanVisual(0f);
        }

        void OnDisable() { if (Aktif == this) Aktif = null; }

        // ------------------------------------------------------------------ naik / turun
        public void Naik(PemainFPS p)
        {
            if (p == null || Dikendarai || Aktif != null) return;
            pengendara = p; Aktif = this; frameNaik = Time.frameCount;
            kam = p.kamera;
            if (kam)
            {
                kamInduk = kam.transform.parent; kamPos = kam.transform.localPosition; kamRot = kam.transform.localRotation;
                kam.transform.SetParent(null, true);
            }
            var cc = p.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            p.enabled = false;
            p.transform.position = transform.position + Vector3.up * 0.2f;
            yaw = yawKamera = transform.eulerAngles.y;
            kecepatan = 0f; belok = 0f; orbitYaw = 0f;
            rb.isKinematic = false;
            AturKecepatan(Vector3.zero);
            if (suaraMesin) MulaiSuara();
            Pesan("Motor siap. W gas, S rem, A/D belok, E turun");
        }

        public void Turun()
        {
            if (!Dikendarai) return;
            if (Mathf.Abs(kecepatan) > 1.5f) { Pesan("Pelankan motor dulu untuk turun"); return; }
            var p = pengendara;
            kecepatan = 0f;
            AturKecepatan(Vector3.zero);
            rb.isKinematic = true;
            // turun di sisi standar (kiri), kalau terhalang coba sisi lain / belakang / depan
            Vector3[] calon = {
                transform.position + transform.right * (sisiStandar * 0.95f),
                transform.position - transform.right * (sisiStandar * 0.95f),
                transform.position - transform.forward * (panjang * 0.5f + 0.6f),
                transform.position + transform.forward * (panjang * 0.5f + 0.6f) };
            Vector3 pos = calon[0];
            foreach (var c in calon)
            {
                if (!Physics.CheckCapsule(c + Vector3.up * 0.4f, c + Vector3.up * 1.5f, 0.27f, ~0, QueryTriggerInteraction.Ignore)) { pos = c; break; }
            }
            p.transform.position = pos + Vector3.up * 0.05f;
            if (kam)
            {
                kam.transform.SetParent(kamInduk, false);
                kam.transform.localPosition = kamPos; kam.transform.localRotation = kamRot;
            }
            var cc = p.GetComponent<CharacterController>();
            if (cc) cc.enabled = true;
            p.enabled = true;
            p.AturArah(transform.eulerAngles.y);
            pengendara = null; Aktif = null; kam = null;
            if (audioMesin) audioMesin.Stop();
            if (lampuDepan) lampuDepan.enabled = false;
        }

        void Pesan(string s) { pesan = s; pesanTimer = 2.5f; }

        // ------------------------------------------------------------------ input + visual
        void Update()
        {
            if (pesanTimer > 0f) pesanTimer -= Time.deltaTime;
            float targetTransisi = Dikendarai ? 1f : 0f;
            transisi = Mathf.MoveTowards(transisi, targetTransisi, Time.deltaTime / 0.6f);
            if (!Dikendarai) { masukan = Vector2.zero; rem = false; return; }

            if (Masukan.Ditekan(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (Masukan.KlikKiri() && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            masukan = transisi >= 0.98f ? Masukan.Gerak() : Vector2.zero;
            rem = Masukan.Ditahan(KeyCode.Space);
            gasPenuh = Masukan.Ditahan(KeyCode.LeftShift);
            if (Masukan.Ditekan(KeyCode.V)) { kameraKetiga = !kameraKetiga; lihatYaw = lihatPitch = 0f; }
            if (Masukan.Ditekan(KeyCode.F) && lampuDepan) lampuDepan.enabled = !lampuDepan.enabled;
            if (Masukan.Ditekan(KeyCode.R)) Tegakkan();
            if (Masukan.Ditekan(KeyCode.E) && Time.frameCount != frameNaik) { Turun(); return; }

            Vector2 m = Cursor.lockState == CursorLockMode.Locked ? Masukan.Mouse() * 2f : Vector2.zero;
            if (kameraKetiga)
            {
                orbitYaw += m.x; orbitPitch = Mathf.Clamp(orbitPitch - m.y, -5f, 50f);
                diamMouse = m.sqrMagnitude > 0.01f ? 0f : diamMouse + Time.deltaTime;
                if (diamMouse > 1.5f && Mathf.Abs(kecepatan) > 1f) orbitYaw = Mathf.Lerp(orbitYaw, 0f, 1f - Mathf.Exp(-2f * Time.deltaTime));
            }
            else
            {
                lihatYaw = Mathf.Clamp(lihatYaw + m.x, -110f, 110f);
                lihatPitch = Mathf.Clamp(lihatPitch - m.y, -60f, 60f);
            }
            if (audioMesin && audioMesin.isPlaying)
            {
                float rpm = Mathf.Abs(kecepatan) / kecepatanMaks;
                audioMesin.pitch = Mathf.Lerp(audioMesin.pitch, 0.65f + rpm * 1.5f + Mathf.Max(0f, masukan.y) * 0.18f, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }
        }

        void Tegakkan()
        {
            transform.position += Vector3.up * 0.6f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            kecepatan = 0f; AturKecepatan(Vector3.zero);
            Pesan("Motor ditegakkan");
        }

        // ------------------------------------------------------------------ fisika arkade
        void FixedUpdate()
        {
            if (!Dikendarai || rb.isKinematic) return;
            float dt = Time.fixedDeltaTime;
            Vector3 maju = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 v = AmbilKecepatan();
            float nyata = Vector3.Dot(v, maju);
            if (Mathf.Abs(kecepatan) > 0.5f && Mathf.Abs(nyata) < Mathf.Abs(kecepatan) - 2f)
                kecepatan = Mathf.MoveTowards(kecepatan, nyata, 25f * dt);                 // menabrak sesuatu

            float gas = masukan.y;
            float maks = kecepatanMaks * (gasPenuh ? 1.25f : 1f);
            if (gas > 0.05f)
            {
                if (kecepatan < -0.1f) kecepatan += pengereman * dt;
                else kecepatan += percepatan * gas * (1f - Mathf.Clamp01(kecepatan / maks)) * dt * (gasPenuh ? 1.4f : 1f);
            }
            else if (gas < -0.05f)
            {
                if (kecepatan > 0.1f) kecepatan -= pengereman * -gas * dt;
                else kecepatan = Mathf.Max(kecepatan - percepatan * 0.5f * dt, -kecepatanMundur);
            }
            else kecepatan = Mathf.MoveTowards(kecepatan, 0f, 1.6f * dt);
            if (rem) kecepatan = Mathf.MoveTowards(kecepatan, 0f, pengereman * 1.4f * dt);

            RaycastHit hit;
            bool diTanah = Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out hit, 0.85f, ~0, QueryTriggerInteraction.Ignore)
                           && hit.rigidbody != rb;
            float faktor = Mathf.Lerp(1f, 0.3f, Mathf.Abs(kecepatan) / kecepatanMaks);
            belok = Mathf.MoveTowards(belok, masukan.x * sudutBelokMaks * faktor, 110f * dt);
            if (diTanah) yaw += Mathf.Rad2Deg * kecepatan * Mathf.Tan(belok * Mathf.Deg2Rad) / Mathf.Max(0.5f, jarakSumbu) * dt;
            rb.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
            rb.angularVelocity = Vector3.zero;
            maju = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            if (diTanah)
            {
                Vector3 baru = maju * kecepatan; baru.y = Mathf.Min(v.y, 4f);
                AturKecepatan(baru);
                rb.AddForce(Vector3.down * 12f, ForceMode.Acceleration);
            }
        }

        Vector3 AmbilKecepatan()
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        void AturKecepatan(Vector3 v)
        {
            if (rb.isKinematic) return;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        // ------------------------------------------------------------------ animasi bagian motor + kamera
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            putarD += kecepatan / Mathf.Max(0.1f, jariRodaDepan) * Mathf.Rad2Deg * dt;
            putarB += kecepatan / Mathf.Max(0.1f, jariRodaBelakang) * Mathf.Rad2Deg * dt;
            putarD %= 360f; putarB %= 360f;
            if (rodaDepan) rodaDepan.localRotation = rodaDepanAwal * Quaternion.Euler(putarD, 0f, 0f);
            if (rodaBelakang) rodaBelakang.localRotation = rodaBelakangAwal * Quaternion.Euler(putarB, 0f, 0f);
            if (kemudi) kemudi.localRotation = kemudiAwal * Quaternion.Euler(0f, belok * 0.8f, 0f);
            if (!Dikendarai) belok = Mathf.MoveTowards(belok, 0f, 60f * dt);

            float miringJalan = 0f;
            if (Dikendarai)
            {
                float lat = kecepatan * kecepatan * Mathf.Tan(belok * Mathf.Deg2Rad) / (Mathf.Max(0.5f, jarakSumbu) * 9.81f);
                miringJalan = Mathf.Clamp(Mathf.Atan(lat) * Mathf.Rad2Deg, -35f, 35f);
            }
            miring = Mathf.Lerp(miring, miringJalan, 1f - Mathf.Exp(-5f * dt));
            float targetAngguk = 0f;
            if (Dikendarai)
            {
                RaycastHit hd, hb;
                Vector3 pd = transform.position + transform.forward * (jarakSumbu * 0.5f) + Vector3.up * 0.6f;
                Vector3 pb = transform.position - transform.forward * (jarakSumbu * 0.5f) + Vector3.up * 0.6f;
                if (Physics.Raycast(pd, Vector3.down, out hd, 1.4f, ~0, QueryTriggerInteraction.Ignore) && hd.rigidbody != rb &&
                    Physics.Raycast(pb, Vector3.down, out hb, 1.4f, ~0, QueryTriggerInteraction.Ignore) && hb.rigidbody != rb)
                    targetAngguk = -Mathf.Atan2(hd.point.y - hb.point.y, jarakSumbu) * Mathf.Rad2Deg;
            }
            angguk = Mathf.Lerp(angguk, targetAngguk, 1f - Mathf.Exp(-8f * dt));
            TerapkanVisual(transisi);
            if (lampuDepan && !Dikendarai) lampuDepan.enabled = false;

            if (Dikendarai && kam) GerakKamera(dt);
        }

        void TerapkanVisual(float t)
        {
            float rollParkir = -sisiStandar * miringParkir;
            float rollJalan = -miring;
            float roll = Mathf.Lerp(rollParkir, rollJalan, Mathf.SmoothStep(0f, 1f, t));
            if (visual && visual != transform) visual.localRotation = Quaternion.Euler(angguk, 0f, 0f) * Quaternion.AngleAxis(roll, Vector3.forward);
            if (standar) standar.localRotation = standarAwal * Quaternion.AngleAxis(tandaStandar * 80f * Mathf.SmoothStep(0f, 1f, t), sumbuStandar);
        }

        void GerakKamera(float dt)
        {
            yawKamera = Mathf.LerpAngle(yawKamera, yaw, 1f - Mathf.Exp(-4f * dt));
            if (kameraKetiga)
            {
                Vector3 target = transform.position + Vector3.up * 1.3f;
                Vector3 arah = Quaternion.Euler(orbitPitch, yawKamera + orbitYaw, 0f) * Vector3.back;
                float jarak = 4.3f;
                RaycastHit h;
                if (Physics.SphereCast(target, 0.2f, arah, out h, jarak, ~0, QueryTriggerInteraction.Ignore) && h.rigidbody != rb)
                    jarak = Mathf.Max(0.8f, h.distance - 0.1f);
                Vector3 pos = target + arah * jarak;
                kam.transform.position = Vector3.Lerp(kam.transform.position, pos, 1f - Mathf.Exp(-12f * dt));
                kam.transform.rotation = Quaternion.LookRotation(target + Quaternion.Euler(0f, yawKamera, 0f) * Vector3.forward * 1.2f - kam.transform.position);
            }
            else
            {
                Vector3 duduk = titikDuduk ? titikDuduk.position : transform.position + Vector3.up * 0.85f;
                kam.transform.position = duduk + (visual ? visual.up : Vector3.up) * 0.72f + transform.forward * 0.12f;
                kam.transform.rotation = (visual ? visual.rotation : transform.rotation) * Quaternion.Euler(lihatPitch + 6f, lihatYaw, 0f);
            }
        }

        // ------------------------------------------------------------------ suara mesin (dibuat dari kode)
        void MulaiSuara()
        {
            if (!audioMesin)
            {
                audioMesin = gameObject.AddComponent<AudioSource>();
                audioMesin.loop = true; audioMesin.playOnAwake = false;
                audioMesin.spatialBlend = 0.8f; audioMesin.volume = 0.35f;
                audioMesin.minDistance = 2f; audioMesin.maxDistance = 40f;
            }
            if (klipMesin == null) klipMesin = BuatKlipMesin();
            audioMesin.clip = klipMesin; audioMesin.pitch = 0.65f;
            audioMesin.Play();
        }

        static AudioClip BuatKlipMesin()
        {
            const int sr = 22050; int n = sr;
            var data = new float[n];
            var acak = new System.Random(7);
            const float f = 46f;     // bilangan bulat per detik -> loop tanpa klik
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float s = 0.55f * Mathf.Sin(2f * Mathf.PI * f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * 2f * f * t + 0.5f)
                        + 0.12f * Mathf.Sin(2f * Mathf.PI * 3f * f * t + 1.1f) + 0.06f * Mathf.Sin(2f * Mathf.PI * 5f * f * t);
                float letup = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * f * t)), 6f);
                data[i] = (s * 0.6f + letup * 0.5f - 0.2f + ((float)acak.NextDouble() - 0.5f) * 0.06f) * 0.5f;
            }
            var klip = AudioClip.Create("MesinMotor", n, 1, sr, false);
            klip.SetData(data, 0);
            return klip;
        }

        // ------------------------------------------------------------------ tampilan layar saat berkendara
        GUIStyle gaya, gayaBesar;
        void OnGUI()
        {
            if (!Dikendarai) return;
            if (gaya == null)
            {
                gaya = new GUIStyle(GUI.skin.label) { fontSize = 15 }; gaya.normal.textColor = Color.white;
                gayaBesar = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                gayaBesar.normal.textColor = Color.white;
            }
            float w = Screen.width, h = Screen.height;
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(new Rect(w - 210, h - 110, 190, 90), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(w - 210, h - 110, 190, 60), Mathf.RoundToInt(KecepatanKmj) + " km/jam", gayaBesar);
            GUI.Label(new Rect(w - 200, h - 52, 190, 30), kecepatan < -0.1f ? "Mundur" : (rem ? "Rem" : "Jalan"), gaya);
            GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(12, h - 74, 560, 60), Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(22, h - 70, 560, 60),
                "W gas   S rem/mundur   A/D belok   Spasi rem   Shift gas penuh\n" +
                "V kamera   F lampu   R tegakkan   E turun dari motor", gaya);
            if (pesanTimer > 0f && !string.IsNullOrEmpty(pesan))
            {
                var r = new Rect(w / 2 - 260, h * 0.22f, 520, 40);
                GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                var g2 = new GUIStyle(gayaBesar) { fontSize = 18 };
                GUI.Label(r, pesan, g2);
            }
        }
    }
}
