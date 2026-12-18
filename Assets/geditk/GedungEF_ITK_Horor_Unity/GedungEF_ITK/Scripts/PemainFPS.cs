// Gedung E & F ITK - pemain orang pertama (FPS).
// WASD jalan, Shift lari, Spasi lompat, Mouse lihat,
// E  = interaksi: buka/tutup pintu, saklar lampu, keran, dispenser, proyektor, duduk/berdiri, naik motor
// T  = tur kamera otomatis, L = semua lampu, H = sembunyikan bantuan, Esc = lepas kursor.
using System.Collections.Generic;
using UnityEngine;

namespace GedungE
{
    [RequireComponent(typeof(CharacterController))]
    public class PemainFPS : MonoBehaviour
    {
        public Camera kamera;
        public float kecepatanJalan = 3.2f;
        public float kecepatanLari = 6.0f;
        public float tinggiLompat = 1.0f;
        public float gravitasi = -18f;
        public float sensitivitasMouse = 2.0f;
        public float jarakInteraksi = 3.0f;
        public float tinggiMataDuduk = 1.15f;
        public bool tampilkanBantuan = true;

        public static readonly List<PemainFPS> Semua = new List<PemainFPS>();
        public bool SedangDuduk { get; private set; }

        CharacterController cc;
        float pitch, yaw, kecepatanY;
        PintuInteraktif pintuDilihat;
        ItemInteraktif itemDilihat;
        MotorKendaraan motorDilihat;
        Vector3 titikDilihat;
        TurKamera tur;
        Vector3 posSebelumDuduk;
        string pesan; float pesanTimer;

        void OnEnable() { Semua.Add(this); }
        void OnDisable() { Semua.Remove(this); }

        void Start()
        {
            cc = GetComponent<CharacterController>();
            if (!kamera) kamera = GetComponentInChildren<Camera>();
            tur = GetComponent<TurKamera>();
            yaw = transform.eulerAngles.y;
            pitch = kamera ? kamera.transform.localEulerAngles.x : 0f;
            if (pitch > 180f) pitch -= 360f;
            KunciKursor(true);
        }

        void KunciKursor(bool kunci)
        {
            Cursor.lockState = kunci ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !kunci;
        }

        public void Pesan(string s, float detik = 1.6f) { pesan = s; pesanTimer = detik; }

        /// dipakai saat turun dari motor: hadapkan pemain ke arah tertentu
        public void AturArah(float yawDerajat)
        {
            yaw = yawDerajat; pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (kamera) kamera.transform.localRotation = Quaternion.identity;
            kecepatanY = 0f;
        }

        // ---------------- duduk / berdiri ----------------
        public void Duduk(Vector3 titikKursi, Vector3 titikDepan)
        {
            if (SedangDuduk) return;
            SedangDuduk = true;
            posSebelumDuduk = transform.position;
            cc.enabled = false;
            float tinggiKamera = kamera ? kamera.transform.localPosition.y : 1.62f;
            float lantai = titikDepan.y;                       // penanda depan kelas ada di permukaan lantai
            transform.position = new Vector3(titikKursi.x, lantai + tinggiMataDuduk - tinggiKamera, titikKursi.z);
            Vector3 arah = titikDepan - titikKursi; arah.y = 0f;
            if (arah.sqrMagnitude > 0.01f) { yaw = Quaternion.LookRotation(arah).eulerAngles.y; transform.rotation = Quaternion.Euler(0, yaw, 0); }
            pitch = 0f; if (kamera) kamera.transform.localRotation = Quaternion.identity;
        }

        public void Berdiri()
        {
            if (!SedangDuduk) return;
            SedangDuduk = false;
            transform.position = posSebelumDuduk;
            cc.enabled = true;
        }

        void Update()
        {
            if (pesanTimer > 0f) pesanTimer -= Time.deltaTime;
            if (Masukan.Ditekan(KeyCode.Escape)) KunciKursor(false);
            if (Masukan.KlikKiri() && Cursor.lockState != CursorLockMode.Locked) KunciKursor(true);
            if (Masukan.Ditekan(KeyCode.H)) tampilkanBantuan = !tampilkanBantuan;
            if (Masukan.Ditekan(KeyCode.L)) PengaturLampu.Toggle();
            if (Masukan.Ditekan(KeyCode.T) && tur && !SedangDuduk) { if (tur.Berjalan) tur.Hentikan(); else tur.Mulai(); }
            if (tur && tur.Berjalan) return;

            // lihat sekeliling
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 m = Masukan.Mouse() * sensitivitasMouse;
                yaw += m.x; pitch = Mathf.Clamp(pitch - m.y, -85f, 85f);
                transform.rotation = Quaternion.Euler(0, yaw, 0);
                if (kamera) kamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }

            if (SedangDuduk)
            {
                pintuDilihat = null; itemDilihat = null;
                if (Masukan.Ditekan(KeyCode.E)) Berdiri();
                return;
            }

            // gerak
            Vector2 g = Masukan.Gerak();
            float v = Masukan.Lari() ? kecepatanLari : kecepatanJalan;
            Vector3 arah = (transform.right * g.x + transform.forward * g.y) * v;
            if (cc.isGrounded)
            {
                kecepatanY = -2f;
                if (Masukan.Ditekan(KeyCode.Space)) kecepatanY = Mathf.Sqrt(tinggiLompat * -2f * gravitasi);
            }
            kecepatanY += gravitasi * Time.deltaTime;
            arah.y = kecepatanY;
            cc.Move(arah * Time.deltaTime);
            if (transform.position.y < -20f) { cc.enabled = false; transform.position = new Vector3(transform.position.x, 2f, transform.position.z); cc.enabled = true; }

            // apa yang sedang dilihat?
            pintuDilihat = null; itemDilihat = null; motorDilihat = null;
            if (kamera && Physics.Raycast(kamera.transform.position, kamera.transform.forward, out RaycastHit hit, jarakInteraksi, ~0, QueryTriggerInteraction.Ignore))
            {
                pintuDilihat = hit.collider.GetComponentInParent<PintuInteraktif>();
                if (pintuDilihat && pintuDilihat.jenis != PintuInteraktif.Jenis.Engsel) pintuDilihat = null;
                if (!pintuDilihat) itemDilihat = hit.collider.GetComponentInParent<ItemInteraktif>();
                if (!pintuDilihat && !itemDilihat)
                {
                    motorDilihat = hit.collider.GetComponentInParent<MotorKendaraan>();
                    if (motorDilihat && (motorDilihat.Dikendarai || MotorKendaraan.Aktif != null)) motorDilihat = null;
                }
                titikDilihat = hit.point;
            }
            bool tekan = Masukan.Ditekan(KeyCode.E);
            if (tekan && pintuDilihat) pintuDilihat.Toggle(transform.position);
            else if (tekan && itemDilihat) itemDilihat.Gunakan(this, titikDilihat);
            else if (tekan && motorDilihat) { var m = motorDilihat; motorDilihat = null; m.Naik(this); }
        }

        GUIStyle gaya, gayaBesar;
        void OnGUI()
        {
            if (gaya == null)
            {
                gaya = new GUIStyle(GUI.skin.label) { fontSize = 15 }; gaya.normal.textColor = Color.white;
                gayaBesar = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                gayaBesar.normal.textColor = Color.white;
            }
            if (tur && tur.Berjalan)
            {
                GUI.Label(new Rect(20, Screen.height - 40, 600, 30), "Tur kamera berjalan...  tekan T untuk berhenti", gaya);
                return;
            }
            float cx = Screen.width / 2f, cy = Screen.height / 2f;
            if (!SedangDuduk) GUI.Box(new Rect(cx - 3, cy - 3, 6, 6), GUIContent.none);

            string petunjuk = null;
            if (SedangDuduk) petunjuk = "Tekan E berdiri";
            else if (pintuDilihat) petunjuk = pintuDilihat.Terbuka ? "Tekan E tutup pintu" : "Tekan E buka pintu";
            else if (itemDilihat) petunjuk = itemDilihat.Petunjuk();
            else if (motorDilihat) petunjuk = "Tekan E naik motor";
            if (!string.IsNullOrEmpty(petunjuk))
            {
                var r = new Rect(cx - 190, cy + 40, 380, 40);
                GUI.color = new Color(0, 0, 0, 0.65f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(r, petunjuk, gayaBesar);
            }
            if (pesanTimer > 0f && !string.IsNullOrEmpty(pesan))
                GUI.Label(new Rect(cx - 250, cy - 90, 500, 36), pesan, gayaBesar);

            if (tampilkanBantuan)
            {
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(new Rect(12, 12, 360, 190), Texture2D.whiteTexture); GUI.color = Color.white;
                GUI.Label(new Rect(24, 18, 350, 190),
                    "GEDUNG E & F - ITK\n" +
                    "WASD  jalan    Shift  lari    Spasi  lompat\n" +
                    "Mouse  lihat sekeliling\n" +
                    "E  buka/tutup pintu, saklar, keran,\n" +
                    "    proyektor, duduk/berdiri, naik motor\n" +
                    "T  tur kamera    L  semua lampu\n" +
                    "H  sembunyikan bantuan    Esc  lepas kursor", gaya);
            }
        }
    }
}
