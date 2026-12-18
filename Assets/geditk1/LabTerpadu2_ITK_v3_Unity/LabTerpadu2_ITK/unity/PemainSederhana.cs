using UnityEngine;

/// <summary>
/// Pemain orang-pertama sederhana untuk menguji model dan animasi pintu.
/// Pakai: buat GameObject kosong -> tambah CharacterController -> tambah script ini,
/// lalu jadikan Main Camera sebagai anak objek ini (posisi lokal 0, 1.6, 0).
/// Beri tag "Player" supaya terdeteksi DoorController.
///
/// WASD = jalan, Mouse = lihat, Shift = lari, Space = lompat, Esc = lepas kursor.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PemainSederhana : MonoBehaviour
{
    public float kecepatan = 3.2f;
    public float kecepatanLari = 6.0f;
    public float sensitivitas = 2.2f;
    public float gravitasi = -18f;
    public float tinggiLompat = 1.1f;

    private CharacterController cc;
    private Transform kamera;
    private float pitch;
    private Vector3 kecepatanVertikal;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        kamera = Camera.main != null ? Camera.main.transform : transform;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // melihat
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(Vector3.up, Input.GetAxis("Mouse X") * sensitivitas);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensitivitas, -85f, 85f);
            if (kamera != transform) kamera.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        // berjalan
        float v = Input.GetKey(KeyCode.LeftShift) ? kecepatanLari : kecepatan;
        Vector3 arah = transform.right * Input.GetAxis("Horizontal")
                     + transform.forward * Input.GetAxis("Vertical");
        if (arah.sqrMagnitude > 1f) arah.Normalize();

        if (cc.isGrounded)
        {
            kecepatanVertikal.y = -1f;
            if (Input.GetKeyDown(KeyCode.Space))
                kecepatanVertikal.y = Mathf.Sqrt(-2f * gravitasi * tinggiLompat);
        }
        kecepatanVertikal.y += gravitasi * Time.deltaTime;

        cc.Move((arah * v + kecepatanVertikal) * Time.deltaTime);
    }
}
