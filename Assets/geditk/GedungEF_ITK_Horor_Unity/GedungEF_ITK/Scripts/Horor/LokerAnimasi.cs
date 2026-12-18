// Gedung E & F ITK - Mode Horor: animasi pintu loker untuk script HidingLocker milik game kamu.
// HidingLocker tetap mengatur masuk/keluar persembunyian. Script ini hanya "melihat" status di dalamnya
// (field isHidden, lewat refleksi) lalu membuka-menutup daun pintu loker + bunyi engsel besi.
using System.Reflection;
using UnityEngine;

namespace GedungE
{
    public class LokerAnimasi : MonoBehaviour
    {
        [Tooltip("Pivot engsel daun pintu loker")] public Transform pintu;
        public float sudutBuka = 105f;
        public float lamaTerbuka = 0.45f;
        [Range(0f, 1f)] public float volume = 0.7f;

        Component loker; FieldInfo fSembunyi;
        bool statusLalu; float timer; Quaternion rotTutup;
        AudioSource audioSrc;
        static AudioClip klipBuka, klipTutup;

        void Start()
        {
            foreach (var c in GetComponents<Component>())
                if (c != null && c.GetType().Name == "HidingLocker")
                {
                    loker = c;
                    fSembunyi = c.GetType().GetField("isHidden", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                }
            if (pintu) rotTutup = pintu.localRotation;
            statusLalu = Sembunyi();
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.spatialBlend = 1f; audioSrc.minDistance = 1f; audioSrc.maxDistance = 16f; audioSrc.playOnAwake = false;
            if (!klipBuka) { klipBuka = BuatKlip(0.55f, 1f, "LokerBuka"); klipTutup = BuatKlip(0.30f, 0.6f, "LokerTutup"); }
        }

        bool Sembunyi()
        {
            if (loker == null || fSembunyi == null) return false;
            object v = fSembunyi.GetValue(loker);
            return v is bool && (bool)v;
        }

        void Update()
        {
            bool s = Sembunyi();
            if (s != statusLalu) { timer = lamaTerbuka; audioSrc.PlayOneShot(klipBuka, volume); statusLalu = s; }
            if (!pintu) return;
            float target = 0f;
            if (timer > 0f)
            {
                timer -= Time.unscaledDeltaTime;
                target = sudutBuka;
                if (timer <= 0f) audioSrc.PlayOneShot(klipTutup, volume);
            }
            Quaternion q = rotTutup * Quaternion.Euler(0f, -target, 0f);
            pintu.localRotation = Quaternion.Slerp(pintu.localRotation, q, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
        }

        /// Dipanggil script lain bila ingin menggoyang pintu (mis. satpam memeriksa loker).
        public void Goyang() { timer = 0.12f; if (audioSrc) audioSrc.PlayOneShot(klipTutup, volume * 0.6f); }

        static AudioClip BuatKlip(float durasi, float derit, string nama)
        {
            int sr = 44100, n = (int)(sr * durasi);
            var d = new float[n]; var rnd = new System.Random(nama.Length * 13);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float noise = (float)(rnd.NextDouble() * 2 - 1); lp += (noise - lp) * 0.3f;
                // derit engsel: frekuensi naik-turun + gesekan
                float f = 520f + 180f * Mathf.Sin(t * 23f) + 90f * Mathf.Sin(t * 61f);
                float deritS = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Sin(2f * Mathf.PI * f * 2.01f * t) * 0.35f * derit * Mathf.Clamp01(t * 12f) * Mathf.Exp(-t * 3f);
                // dentang plat besi di akhir
                float tt = Mathf.Max(0f, t - durasi * 0.72f);
                float dentang = tt > 0f ? Mathf.Exp(-tt * 28f) * (Mathf.Sin(2f * Mathf.PI * 180f * tt) * 0.6f + Mathf.Sin(2f * Mathf.PI * 437f * tt) * 0.35f + lp * 0.5f) : 0f;
                d[i] = Mathf.Clamp(deritS + dentang + lp * 0.05f, -1f, 1f);
            }
            var c = AudioClip.Create(nama, n, 1, sr, false); c.SetData(d, 0); return c;
        }
    }
}
