// Gedung E & F ITK - item yang bisa dipakai pemain dengan tombol E:
//   Saklar    -> lampu ruang kelas nyala / mati
//   Keran     -> air wastafel / dispenser mengalir (animasi)
//   Proyektor -> layar menampilkan slide + sorot cahaya
//   Kursi     -> pemain duduk / berdiri
// Dipasang otomatis oleh menu "Gedung E & F ITK > Siapkan Scene".
using UnityEngine;

namespace GedungE
{
    public class ItemInteraktif : MonoBehaviour
    {
        public enum Jenis { Saklar, Keran, Proyektor, Kursi }

        public Jenis jenis;
        public bool aktif;
        [Tooltip("Nama yang tampil di layar, mis. 'lampu', 'keran', 'dispenser'")] public string label = "";

        [Header("Saklar")] public Light[] lampu;
        public Transform tuas;

        [Header("Keran")] public Transform air;          // pivot di mulut keran, skala Y = panjang aliran
        [Tooltip("0 = tidak mati sendiri")] public float matiOtomatisDetik = 0f;

        [Header("Proyektor")] public ItemInteraktif induk; // layar -> menunjuk ke proyektornya
        public Renderer layar;
        public Material materialMati, materialNyala;
        public Light sorot;

        [Header("Kursi")] public Vector3 titikDepan;      // titik papan tulis (arah hadap saat duduk)

        float timer, animAir;

        ItemInteraktif Utama => induk ? induk : this;

        void Start()
        {
            Terapkan(true);
        }

        /// Teks petunjuk yang tampil saat pemain melihat item ini.
        public string Petunjuk()
        {
            var u = Utama;
            switch (jenis)
            {
                case Jenis.Saklar: return u.aktif ? "Tekan E matikan lampu" : "Tekan E nyalakan lampu";
                case Jenis.Keran:
                    if (label == "dispenser") return u.aktif ? "Air sedang mengalir..." : "Tekan E ambil air minum";
                    return u.aktif ? "Tekan E matikan keran" : "Tekan E nyalakan keran";
                case Jenis.Proyektor: return u.aktif ? "Tekan E matikan proyektor" : "Tekan E nyalakan proyektor";
                case Jenis.Kursi: return "Tekan E duduk";
            }
            return "";
        }

        public void Gunakan(PemainFPS pemain, Vector3 titikKena)
        {
            if (induk) { induk.Gunakan(pemain, titikKena); return; }
            if (jenis == Jenis.Kursi) { if (pemain) pemain.Duduk(titikKena, titikDepan); return; }
            aktif = !aktif;
            timer = matiOtomatisDetik;
            Terapkan(false);
        }

        public void Atur(bool nyala)
        {
            if (induk) { induk.Atur(nyala); return; }
            aktif = nyala; timer = matiOtomatisDetik; Terapkan(false);
        }

        void Terapkan(bool awal)
        {
            switch (jenis)
            {
                case Jenis.Saklar:
                    if (lampu != null) foreach (var l in lampu) if (l) l.enabled = aktif;
                    if (tuas) tuas.localRotation = Quaternion.Euler(aktif ? -12f : 12f, 0f, 0f);
                    break;
                case Jenis.Keran:
                    if (air && aktif) air.gameObject.SetActive(true);
                    if (awal && air) { animAir = aktif ? 1f : 0f; air.localScale = new Vector3(1f, Mathf.Max(0.001f, animAir), 1f); air.gameObject.SetActive(aktif); }
                    break;
                case Jenis.Proyektor:
                    if (layar) layar.sharedMaterial = aktif ? materialNyala : materialMati;
                    if (sorot) sorot.enabled = aktif;
                    break;
            }
        }

        void Update()
        {
            if (jenis != Jenis.Keran || induk || !air) return;
            // animasi aliran air: tumbuh dari mulut keran ke bawah, lalu bergetar halus
            float target = aktif ? 1f : 0f;
            animAir = Mathf.MoveTowards(animAir, target, Time.deltaTime * 4f);
            float goyang = aktif ? 1f + Mathf.Sin(Time.time * 40f) * 0.06f : 1f;
            air.localScale = new Vector3(goyang, Mathf.Max(0.001f, animAir), goyang);
            if (!aktif && animAir <= 0.001f && air.gameObject.activeSelf) air.gameObject.SetActive(false);
            if (aktif && matiOtomatisDetik > 0f)
            {
                timer -= Time.deltaTime;
                if (timer <= 0f) { aktif = false; }
            }
        }
    }
}
