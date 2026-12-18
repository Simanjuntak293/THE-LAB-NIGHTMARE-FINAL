// Gedung E & F ITK - pencarian objek di scene yang aman di Unity lama maupun Unity 6.6+
// (di Unity 6.6 overload FindObjectsByType dengan FindObjectsSortMode sudah usang).
using UnityEngine;

namespace GedungE
{
    public static class CariObjek
    {
        public static Object[] Semua(System.Type tipe, bool termasukNonaktif = false)
        {
            var mode = termasukNonaktif ? FindObjectsInactive.Include : FindObjectsInactive.Exclude;
#if UNITY_6000_6_OR_NEWER
            return Object.FindObjectsByType(tipe, mode);
#else
            return Object.FindObjectsByType(tipe, mode, FindObjectsSortMode.None);
#endif
        }

        public static T[] Semua<T>(bool termasukNonaktif = false) where T : Object
        {
            var mode = termasukNonaktif ? FindObjectsInactive.Include : FindObjectsInactive.Exclude;
#if UNITY_6000_6_OR_NEWER
            return Object.FindObjectsByType<T>(mode);
#else
            return Object.FindObjectsByType<T>(mode, FindObjectsSortMode.None);
#endif
        }
    }
}
