using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

[DefaultExecutionOrder(200)]
public class PeekLean : MonoBehaviour
{
    [Header("Pengaturan Mengintip (Lean)")]
    public float jarakIntip = 0.85f;        // Jarak kepala bergeser ke samping (meter)
    public float sudutMiring = 18f;         // Kemiringan sudut pandang kamera (derajat)
    public float kecepatanTransisi = 10f;   // Kehalusan animasi miring

    [Header("Cegah Kamera Tembus Tembok")]
    public LayerMask wallMask = ~0;
    public float radiusCekTembok = 0.15f;

    [Header("Referensi Kamera")]
    public Transform cameraTransform;       // Isi dengan CinemachineCamera
    private CinemachineCamera _cinemachineCam;

    private float _baseLocalX;
    private float _baseLocalZ;
    private float _currentOffset = 0f;
    private float _currentTilt = 0f;

    public bool IsLeaning => Mathf.Abs(_currentOffset) > 0.05f;

    void Start()
    {
        if (cameraTransform == null)
        {
            CinemachineCamera cam = GetComponentInChildren<CinemachineCamera>();
            if (cam != null) cameraTransform = cam.transform;
        }

        if (cameraTransform != null)
        {
            _cinemachineCam = cameraTransform.GetComponent<CinemachineCamera>();
            _baseLocalX = cameraTransform.localPosition.x;
            _baseLocalZ = cameraTransform.localPosition.z;
        }
    }

    void LateUpdate()
    {
        if (Time.timeScale == 0f || cameraTransform == null)
        {
            ResetLeanSmooth();
            return;
        }

        float arahInput = 0f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.isPressed) arahInput -= 1f; // Q = Intip Kiri
            if (Keyboard.current.rKey.isPressed) arahInput += 1f; // R = Intip Kanan
        }

        Vector3 camRight = cameraTransform.right;
        camRight.y = 0f;
        camRight.Normalize();

        float targetOffset = arahInput * jarakIntip;
        float targetTilt = -arahInput * sudutMiring;

        // Cegah kamera menembus tembok saat mengintip
        if (Mathf.Abs(targetOffset) > 0.01f)
        {
            Vector3 arahCek = camRight * Mathf.Sign(targetOffset);
            Vector3 titikKepala = transform.position + Vector3.up * cameraTransform.localPosition.y;

            RaycastHit[] hits = Physics.SphereCastAll(titikKepala, radiusCekTembok, arahCek, Mathf.Abs(targetOffset), wallMask, QueryTriggerInteraction.Ignore);
            float jarakAman = Mathf.Abs(targetOffset);

            foreach (RaycastHit hit in hits)
            {
                if (hit.transform != transform && !hit.transform.IsChildOf(transform))
                {
                    jarakAman = Mathf.Min(jarakAman, Mathf.Max(0f, hit.distance - 0.05f));
                }
            }

            float rasioAman = jarakAman / Mathf.Abs(targetOffset);
            targetOffset *= rasioAman;
            targetTilt *= rasioAman;
        }

        _currentOffset = Mathf.Lerp(_currentOffset, targetOffset, kecepatanTransisi * Time.deltaTime);
        _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, kecepatanTransisi * Time.deltaTime);

        TerapkanKeKamera(camRight);
    }

    private void ResetLeanSmooth()
    {
        if (cameraTransform == null) return;

        _currentOffset = Mathf.Lerp(_currentOffset, 0f, kecepatanTransisi * Time.deltaTime);
        _currentTilt = Mathf.Lerp(_currentTilt, 0f, kecepatanTransisi * Time.deltaTime);

        Vector3 camRight = cameraTransform.right;
        camRight.y = 0f;
        camRight.Normalize();

        TerapkanKeKamera(camRight);
    }

    private void TerapkanKeKamera(Vector3 camRight)
    {
        Vector3 localShift = transform.InverseTransformDirection(camRight * _currentOffset);
        Vector3 pos = cameraTransform.localPosition;
        pos.x = _baseLocalX + localShift.x;
        pos.z = _baseLocalZ + localShift.z;
        cameraTransform.localPosition = pos;

        if (_cinemachineCam != null)
        {
            var lens = _cinemachineCam.Lens;
            lens.Dutch = _currentTilt;
            _cinemachineCam.Lens = lens;
        }
        else
        {
            Vector3 rot = cameraTransform.localEulerAngles;
            rot.z = _currentTilt;
            cameraTransform.localEulerAngles = rot;
        }
    }
}