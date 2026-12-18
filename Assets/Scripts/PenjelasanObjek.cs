using UnityEngine;

/// Catatan yang bisa dibaca di Inspector: menjelaskan isi sebuah grup di Hierarchy
/// (dipasang oleh menu Tools > The Lab Nightmare > Hierarchy > Rapikan Hierarchy Scene Ini).
/// Tidak melakukan apa-apa saat game berjalan.
[DisallowMultipleComponent]
[AddComponentMenu("The Lab Nightmare/Penjelasan Objek")]
public class PenjelasanObjek : MonoBehaviour
{
    [Tooltip("Judul singkat grup / objek.")]
    public string judul;

    [TextArea(6, 40)]
    [Tooltip("Penjelasan isi grup, script yang dipakai, dan cara mengujinya.")]
    public string isi;

    [Tooltip("True jika objek ini hanyalah grup (folder) buatan alat Rapikan Hierarchy.")]
    public bool adalahGrup;
}
