// Gedung E & F ITK - pengaman tangga untuk Player (Character Controller milik game).
// Aktif otomatis saat Play (tidak mengubah scene, tidak perlu dipasang manual).
//  * Step Offset Player dibatasi 0.45 m. Dengan Step Offset 1 m, Player bisa "naik" ke atas pegangan tangga
//    (tinggi ±0.9 m) saat turun di dekat pagar, lalu tersangkut di antara pegangan dan tangga di atasnya.
//    Anak tangga hanya 0.175 m, jadi 0.45 m tetap cukup untuk naik-turun tangga dan undakan.
//  * Di sepanjang pegangan tangga tengah (…_Tangga_…__Stainless) dipasang dinding tak terlihat setinggi
//    pegangan + 1.2 m, supaya Player tidak bisa naik/melompat ke atas pegangan. Satpam (NavMesh) tidak terpengaruh.
using UnityEngine;

namespace GedungE
{
    public class PengamanTangga : MonoBehaviour
    {
        public const float BATAS_STEP_OFFSET = 0.45f;
        public const float TAMBAH_TINGGI_PAGAR = 1.2f;

        CharacterController cc;
        float cariLagi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Mulai()
        {
            var g = new GameObject("PengamanTangga");
            g.hideFlags = HideFlags.HideAndDontSave;
            g.AddComponent<PengamanTangga>();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => PasangPagar();
            PasangPagar();
        }

        static bool PeganganTengah(string n)
        {
            // E_L1_Tangga_Depan__Stainless, F_L2_Tangga_Belakang__Stainless, ...
            return n.EndsWith("__Stainless") && n.Contains("_Tangga_") && (n.StartsWith("E_L") || n.StartsWith("F_L"));
        }

        static void PasangPagar()
        {
            int n = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (!mf || !mf.sharedMesh || !PeganganTengah(mf.name)) continue;
                if (mf.transform.Find("Pagar_Tak_Terlihat")) continue;
                var b = mf.sharedMesh.bounds;                                  // lokal (sumbu gedung)
                var g = new GameObject("Pagar_Tak_Terlihat");
                g.layer = mf.gameObject.layer;
                g.transform.SetParent(mf.transform, false);
                var bc = g.AddComponent<BoxCollider>();
                float tebal = Mathf.Max(0.12f, Mathf.Min(b.size.x, b.size.z));
                Vector3 uk = b.size;
                if (b.size.x < b.size.z) uk.x = tebal; else uk.z = tebal;
                uk.y = b.size.y + TAMBAH_TINGGI_PAGAR;
                bc.size = uk;
                bc.center = b.center + Vector3.up * (TAMBAH_TINGGI_PAGAR / 2f);
                n++;
            }
            if (n > 0) Debug.Log("[PengamanTangga] " + n + " pagar tak terlihat dipasang di pegangan tangga Gedung E & F.");
        }

        void LateUpdate()
        {
            if (!cc)
            {
                if (Time.unscaledTime < cariLagi) return;
                cariLagi = Time.unscaledTime + 1f;
                var p = GameObject.FindWithTag("Player");
                if (!p) return;
                cc = p.GetComponent<CharacterController>();
                if (!cc) cc = p.GetComponentInChildren<CharacterController>();
                if (!cc) return;
            }
            if (cc.stepOffset > BATAS_STEP_OFFSET) cc.stepOffset = BATAS_STEP_OFFSET;
        }
    }
}
