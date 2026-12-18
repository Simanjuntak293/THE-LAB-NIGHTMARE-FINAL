// Gedung E & F ITK - Mode Horor: interaksi pintu & saklar Gedung E/F memakai pemain milik game kamu.
// Arahkan kamera ke pintu kelas/toilet/pos satpam -> "Tekan E buka pintu" / "Tekan E tutup pintu".
// Saklar lampu, keran, dispenser, proyektor juga bisa dipakai. Teks ditulis ke teks prompt HUD kamu
// (objek bernama "Tekan E Buka Pintu", TextMeshPro atau UI Text). Jika tidak ada, teks digambar sendiri.
// Tidak memakai IInteractable/Interactor kamu, jadi tidak bentrok dengan loker, keypad, catatan, dll.
using System.Reflection;
using UnityEngine;

namespace GedungE
{
    public class InteraksiGedungEF : MonoBehaviour
    {
        public float jarak = 3f;
        [Tooltip("Nama objek teks prompt di Canvas game kamu")] public string namaTeksPrompt = "Tekan E Buka Pintu";
        public string teksBuka = "Tekan E buka pintu";
        public string teksTutup = "Tekan E tutup pintu";
        public string teksTerkunci = "Pintu terkunci - gunakan keypad di samping pintu";
        public string teksTerkunciGedung = "Pintu depan terkunci - butuh Keycard Khusus";

        GameObject objPrompt; Component kompTeks; PropertyInfo propTeks;
        bool cariSudah, tampilOlehSaya;
        string teksSekarang;
        PintuInteraktif pintuDilihat; ItemInteraktif itemDilihat; Vector3 titikKena;

        void CariPrompt()
        {
            cariSudah = true;
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || t.name != namaTeksPrompt || !t.gameObject.scene.IsValid()) continue;
                foreach (var c in t.GetComponents<Component>())
                {
                    if (c == null) continue;
                    var p = c.GetType().GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
                    if (p != null && p.PropertyType == typeof(string) && p.CanWrite && !(c is Transform))
                    { objPrompt = t.gameObject; kompTeks = c; propTeks = p; return; }
                }
            }
        }

        void Update()
        {
            pintuDilihat = null; itemDilihat = null; teksSekarang = null;
            var cam = Camera.main;
            if (cam == null || Time.timeScale == 0f) return;
            RaycastHit hit;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, jarak, ~0, QueryTriggerInteraction.Ignore))
            {
                titikKena = hit.point;
                pintuDilihat = hit.collider.GetComponentInParent<PintuInteraktif>();
                if (pintuDilihat && pintuDilihat.jenis == PintuInteraktif.Jenis.Geser) pintuDilihat = null;
                if (!pintuDilihat)
                {
                    itemDilihat = hit.collider.GetComponent<ItemInteraktif>();
                    if (!itemDilihat) itemDilihat = hit.collider.GetComponentInParent<ItemInteraktif>();
                    if (itemDilihat && itemDilihat.jenis == ItemInteraktif.Jenis.Kursi) itemDilihat = null;
                }
            }
            if (pintuDilihat) teksSekarang = pintuDilihat.Terbuka ? teksTutup : (pintuDilihat.Terkunci ? (pintuDilihat.jenis == PintuInteraktif.Jenis.Geser ? teksTerkunciGedung : teksTerkunci) : teksBuka);
            else if (itemDilihat) teksSekarang = itemDilihat.Petunjuk();

            if (teksSekarang != null && Masukan.Ditekan(KeyCode.E))
            {
                if (pintuDilihat) pintuDilihat.Toggle(cam.transform.position);
                else if (itemDilihat) itemDilihat.Gunakan(null, titikKena);
            }
        }

        // LateUpdate: ditulis setelah Interactor/script lain, jadi teks tidak berkedip
        void LateUpdate()
        {
            if (!cariSudah) CariPrompt();
            if (kompTeks == null) return;
            if (!string.IsNullOrEmpty(teksSekarang))
            {
                propTeks.SetValue(kompTeks, teksSekarang, null);
                if (!objPrompt.activeSelf) objPrompt.SetActive(true);
                tampilOlehSaya = true;
            }
            else if (tampilOlehSaya)
            {
                objPrompt.SetActive(false);
                tampilOlehSaya = false;
            }
        }

        GUIStyle gaya;
        void OnGUI()
        {
            if (kompTeks != null || string.IsNullOrEmpty(teksSekarang)) return;
            if (gaya == null) gaya = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var r = new Rect(0, Screen.height * 0.58f, Screen.width, 40);
            gaya.normal.textColor = new Color(0, 0, 0, 0.8f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), teksSekarang, gaya);
            gaya.normal.textColor = Color.white; GUI.Label(r, teksSekarang, gaya);
        }
    }
}
