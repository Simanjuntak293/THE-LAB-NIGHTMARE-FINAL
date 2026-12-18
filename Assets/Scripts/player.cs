using UnityEngine;

public class DeteksiWASD : MonoBehaviour
{
    [Header("Pengaturan Gerak")]
    public float kecepatan = 5f;

    [Header("Pengaturan Mouse")]
    public float sensitivitasMouse = 300f;
    
    private float rotasiX = 0f;

    void Start()
    {
        AturKursor(true);
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (Input.GetMouseButtonDown(0))
        {
            AturKursor(true);
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            AturKursor(false);
        }

        if (Input.GetKey(KeyCode.W))
        {
            transform.Translate(Vector3.forward * kecepatan * Time.deltaTime);
        }

        if (Input.GetKey(KeyCode.S))
        {
            transform.Translate(Vector3.back * kecepatan * Time.deltaTime);
        }

        if (Input.GetKey(KeyCode.A))
        {
            transform.Translate(Vector3.left * kecepatan * Time.deltaTime);
        }

        if (Input.GetKey(KeyCode.D))
        {
            transform.Translate(Vector3.right * kecepatan * Time.deltaTime);
        }

        float mouseX = Input.GetAxis("Mouse X") * sensitivitasMouse * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivitasMouse * Time.deltaTime;

        transform.Rotate(Vector3.up * mouseX);
    }

    void AturKursor(bool kunci)
    {
        if (kunci)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}