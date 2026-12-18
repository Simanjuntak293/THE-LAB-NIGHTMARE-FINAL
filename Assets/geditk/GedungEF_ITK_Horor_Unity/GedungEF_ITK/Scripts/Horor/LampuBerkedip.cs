// Gedung E & F ITK - Mode Horor: lampu neon tua yang berkedip (pos satpam, koridor).
using UnityEngine;

namespace GedungE
{
    [RequireComponent(typeof(Light))]
    public class LampuBerkedip : MonoBehaviour
    {
        public float intensitasNormal = 1.1f;
        [Range(0f, 1f)] public float seringKedip = 0.25f;
        Light l; float timer; float target;

        void Awake() { l = GetComponent<Light>(); target = intensitasNormal; }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                bool kedip = Random.value < seringKedip;
                target = kedip ? Random.Range(0f, 0.35f) * intensitasNormal : intensitasNormal * Random.Range(0.85f, 1.05f);
                timer = kedip ? Random.Range(0.03f, 0.12f) : Random.Range(0.4f, 3.5f);
            }
            l.intensity = Mathf.Lerp(l.intensity, target, 1f - Mathf.Exp(-40f * Time.deltaTime));
        }
    }
}
