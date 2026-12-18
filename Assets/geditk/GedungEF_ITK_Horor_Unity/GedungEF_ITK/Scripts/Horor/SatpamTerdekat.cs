// Gedung E & F ITK - Mode Horor: detak jantung & layar panik bereaksi ke satpam TERDEKAT.
// StaminaDetakJantung milik game kamu hanya menyimpan satu "posisiSatpam". Script ini mengisinya terus-menerus
// dengan satpam (SatpamAI) yang paling dekat dengan pemain, jadi semua satpam di Gedung E & F ikut terasa.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace GedungE
{
    public class SatpamTerdekat : MonoBehaviour
    {
        public float jedaCek = 0.3f;

        Transform pemain; Component stamina; FieldInfo fPosisi;
        readonly List<Component> satpam = new List<Component>();
        Type tipeSatpam; float timer, timerDaftar;

        void Start()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                tipeSatpam = asm.GetType("SatpamAI");
                if (tipeSatpam != null) break;
            }
            var p = GameObject.FindWithTag("Player");
            if (p) pemain = p.transform;
            if (pemain)
                foreach (var c in pemain.GetComponents<Component>())
                    if (c != null && c.GetType().Name == "StaminaDetakJantung")
                    { stamina = c; fPosisi = c.GetType().GetField("posisiSatpam", BindingFlags.Public | BindingFlags.Instance); }
        }

        void Update()
        {
            if (!pemain || stamina == null || fPosisi == null || tipeSatpam == null) return;
            timerDaftar -= Time.unscaledDeltaTime;
            if (timerDaftar <= 0f)
            {
                timerDaftar = 5f; satpam.Clear();
                foreach (var o in CariObjek.Semua(tipeSatpam)) satpam.Add((Component)o);
            }
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = jedaCek;
            Transform terdekat = null; float min = float.MaxValue;
            foreach (var s in satpam)
            {
                if (s == null || !s.gameObject.activeInHierarchy) continue;
                float d = (s.transform.position - pemain.position).sqrMagnitude;
                if (d < min) { min = d; terdekat = s.transform; }
            }
            if (terdekat) fPosisi.SetValue(stamina, terdekat);
        }
    }
}
