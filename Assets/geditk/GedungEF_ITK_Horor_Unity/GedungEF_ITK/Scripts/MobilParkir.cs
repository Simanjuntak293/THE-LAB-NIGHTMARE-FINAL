// Gedung E & F ITK - penanda mobil yang diparkir (mobil tidak bisa dinaiki, hanya pajangan + penghalang).
// Dipakai oleh menu "Ganti Model Kendaraan dengan Prefab Sendiri" untuk menemukan mobil-mobil di parkiran.
using UnityEngine;

namespace GedungE
{
    public class MobilParkir : MonoBehaviour
    {
        public string tipe = "Hatchback";
        public string warna = "Putih";
        [Tooltip("Panjang mobil (m), dipakai untuk menyamakan ukuran prefab pengganti")] public float panjang = 4.26f;
    }
}
