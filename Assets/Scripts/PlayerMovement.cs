using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class playerMovement : MonoBehaviour
{
    [Header("Speed")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float crouchSpeed = 3f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Crouch")]
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float crouchTransitionSpeed = 10f;
    [SerializeField] private LayerMask ceilingMask = ~0;

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float groundCheckDistance = 0.3f;

    [Header("Reference")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform cameraRoot;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference crouchAction;
    [SerializeField] private InputActionReference sprintAction;

    private CharacterController _characterController;
    private StaminaDetakJantung _staminaScript;
    private Vector2 _moveInput;
    private Vector3 _verticalVelocity;
    private bool _jumpRequested;
    private bool _crouchHeld;
    private bool _isCrouching;
    private bool _sprintHeld;

    private float _standHeight;
    private float _feetOffset;
    private float _cameraStandY;

    public bool IsCrouching => _isCrouching;

    void Start()
    {
        _characterController = GetComponent<CharacterController>();
        _staminaScript = GetComponent<StaminaDetakJantung>();

        _standHeight = _characterController.height;
        _feetOffset = _characterController.center.y - _standHeight / 2f;

        // Otomatis arahkan ke CinemachineCamera jika slot Camera Root masih tertukar ke Player
        if (cameraRoot == null || cameraRoot == transform)
        {
            if (cameraTransform != null)
                cameraRoot = cameraTransform;
        }

        if (cameraRoot != null)
        {
            _cameraStandY = cameraRoot.localPosition.y;
        }

        TerapkanPengaturanDariMenu();
    }

    private void TerapkanPengaturanDariMenu()
    {
        // Terapkan Master Volume dari Main Menu
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);

        // Terapkan Mouse Sensitivity ke Cinemachine Input Axis Controller
        float sens = PlayerPrefs.GetFloat("MouseSensitivity", 2f);
        if (cameraTransform != null)
        {
            var axisController = cameraTransform.GetComponent<CinemachineInputAxisController>();
            if (axisController != null)
            {
                foreach (var c in axisController.Controllers)
                {
                    if (c.Name.Contains("Look"))
                    {
                        float arah = Mathf.Sign(c.Input.Gain);
                        if (arah == 0f) arah = 1f;
                        c.Input.Gain = arah * sens;
                    }
                }
            }
        }
    }

    private void OnEnable()
    {
        moveAction.action.Enable();
        moveAction.action.performed += OnMovePerformed;
        moveAction.action.canceled += OnMoveCanceled;

        jumpAction.action.Enable();
        jumpAction.action.performed += OnJumpPerformed;

        crouchAction.action.Enable();
        crouchAction.action.performed += OnCrouchPerformed;
        crouchAction.action.canceled += OnCrouchCanceled;

        sprintAction.action.Enable();
        sprintAction.action.performed += OnSprintPerformed;
        sprintAction.action.canceled += OnSprintCanceled;
    }

    private void OnDisable()
    {
        moveAction.action.performed -= OnMovePerformed;
        moveAction.action.canceled -= OnMoveCanceled;
        moveAction.action.Disable();

        jumpAction.action.performed -= OnJumpPerformed;
        jumpAction.action.Disable();

        crouchAction.action.performed -= OnCrouchPerformed;
        crouchAction.action.canceled -= OnCrouchCanceled;
        crouchAction.action.Disable();

        sprintAction.action.performed -= OnSprintPerformed;
        sprintAction.action.canceled -= OnSprintCanceled;
        sprintAction.action.Disable();
    }

    private void OnMovePerformed(InputAction.CallbackContext context)
    {
        _moveInput = context.ReadValue<Vector2>();
    }

    private void OnMoveCanceled(InputAction.CallbackContext context)
    {
        _moveInput = Vector2.zero;
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        _jumpRequested = true;
    }

    private void OnCrouchPerformed(InputAction.CallbackContext context)
    {
        _crouchHeld = true;
    }

    private void OnCrouchCanceled(InputAction.CallbackContext context)
    {
        _crouchHeld = false;
    }

    private void OnSprintPerformed(InputAction.CallbackContext context)
    {
        _sprintHeld = true;
    }

    private void OnSprintCanceled(InputAction.CallbackContext context)
    {
        _sprintHeld = false;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        HandleCrouch();
        HandleMovement();
    }

    private void HandleCrouch()
    {
        // Mendukung Input Action (C) sekaligus tombol Left Ctrl secara langsung
        bool ctrlDitahan = Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
        bool inginJongkok = _crouchHeld || ctrlDitahan;

        if (inginJongkok)
        {
            _isCrouching = true;
        }
        else if (_isCrouching && CanStandUp())
        {
            _isCrouching = false;
        }

        float targetHeight = _isCrouching ? crouchHeight : _standHeight;
        float newHeight = Mathf.Lerp(_characterController.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        if (Mathf.Abs(newHeight - targetHeight) < 0.001f)
        {
            newHeight = targetHeight;
        }

        _characterController.height = newHeight;
        Vector3 center = _characterController.center;
        center.y = _feetOffset + newHeight / 2f;
        _characterController.center = center;

        if (cameraRoot != null)
        {
            Vector3 camPos = cameraRoot.localPosition;
            camPos.y = _cameraStandY - (_standHeight - newHeight);
            cameraRoot.localPosition = camPos;
        }
    }

    private bool CanStandUp()
    {
        float distance = _standHeight - _characterController.height;
        if (distance <= 0.01f) return true;

        float radius = _characterController.radius * 0.9f;
        Vector3 origin = transform.position + Vector3.up * (_characterController.center.y + _characterController.height / 2f - radius);

        RaycastHit[] hits = Physics.SphereCastAll(origin, radius, Vector3.up, distance, ceilingMask, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            // Abaikan collider milik tubuh Player sendiri
            if (hit.transform != transform && !hit.transform.IsChildOf(transform))
            {
                return false;
            }
        }
        return true;
    }

    private float GetCurrentSpeed()
    {
        bool mauLari = !_isCrouching && _sprintHeld && _moveInput.y > 0f;

        if (_staminaScript != null)
        {
            bool bolehLari = _staminaScript.ProsesStaminaDariMovement(mauLari);

            if (_isCrouching) return crouchSpeed;
            if (bolehLari) return runSpeed;
            if (_staminaScript.SedangLelah) return _staminaScript.kecepatanLelah;
            return walkSpeed;
        }

        if (_isCrouching) return crouchSpeed;
        if (mauLari) return runSpeed;
        return walkSpeed;
    }

    private void HandleMovement()
    {
        bool isGrounded = _characterController.isGrounded;

        if (isGrounded && _verticalVelocity.y < 0)
        {
            _verticalVelocity.y = -2f;
        }

        Vector3 move = Vector3.zero;

        if (cameraTransform != null)
        {
            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;

            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            move = forward * _moveInput.y + right * _moveInput.x;
        }

        float currentSpeed = GetCurrentSpeed();

        if (_jumpRequested && isGrounded && !_isCrouching)
            _verticalVelocity.y = MathF.Sqrt(jumpHeight * -2f * gravity);
        _jumpRequested = false;

        _verticalVelocity.y += gravity * Time.deltaTime;

        Vector3 finalMove = move * currentSpeed + _verticalVelocity;

        _characterController.Move(finalMove * Time.deltaTime);
    }
}