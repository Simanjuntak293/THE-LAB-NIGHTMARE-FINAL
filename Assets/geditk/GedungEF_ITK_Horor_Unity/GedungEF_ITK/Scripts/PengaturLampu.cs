// Gedung E & F ITK - saklar lampu global (tombol L): lampu titik + cahaya material lampu plafon.
using System.Collections.Generic;
using UnityEngine;

namespace GedungE
{
    public class PengaturLampu : MonoBehaviour
    {
        public List<Light> lampu = new List<Light>();
        public List<Material> materialLampu = new List<Material>();
        public bool menyala = true;
        static PengaturLampu instance;
        readonly Dictionary<Material, Color> emisiAwal = new Dictionary<Material, Color>();

        void Awake()
        {
            instance = this;
            foreach (var m in materialLampu)
                if (m && m.HasProperty("_EmissionColor")) emisiAwal[m] = m.GetColor("_EmissionColor");
        }

        void OnDestroy()
        {
            foreach (var kv in emisiAwal) if (kv.Key) kv.Key.SetColor("_EmissionColor", kv.Value);
        }

        public static void Toggle()
        {
            if (!instance) return;
            instance.Atur(!instance.menyala);
        }

        public void Atur(bool nyala)
        {
            menyala = nyala;
            foreach (var l in lampu) if (l) l.enabled = nyala;
            foreach (var kv in emisiAwal) if (kv.Key) kv.Key.SetColor("_EmissionColor", nyala ? kv.Value : Color.black);
        }
    }
}
