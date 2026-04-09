using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

public class PlayerController : MonoBehaviour
{
    PlayerInput playerInput;
    PlayerInput.MainActions input;

    public KeyCode switchKey = KeyCode.E;

    CharacterController controller;
    Animator animator;
    AudioSource audioSource;

    [Header("Controller")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 10f;
    public float sprintDuration = 3f;
    public float sprintCooldown = 5f;
    public float gravity = -9.8f;
    public float jumpHeight = 1.2f;

    public bool isActive = true;

    float sprintTimer;
    float cooldownTimer;
    bool isSprinting;
    bool sprintOnCooldown;

    Vector3 _PlayerVelocity;
    bool isGrounded;

    [Header("Camera")]
    public Camera cam;
    public float sensitivity;

    float xRotation = 0f;

    // ─────────────────────────────────────────────
    // VR
    // ─────────────────────────────────────────────
    [Header("VR")]
    [Tooltip("Assigned automatically if left empty.")]
    public XROrigin xrOrigin;

    [Tooltip("Left controller Transform (for movement direction).")]
    public Transform leftControllerTransform;

    [Tooltip("Right controller Transform (for teleport ray source).")]
    public Transform rightControllerTransform;

    [Tooltip("LayerMask for valid teleport surfaces.")]
    public LayerMask teleportMask = ~0;

    [Tooltip("Max teleport ray distance.")]
    public float teleportMaxDistance = 15f;

    [Tooltip("Degrees per second for smooth VR turning.")]
    public float vrTurnSpeed = 60f;

    [Tooltip("Snap-turn angle in degrees (0 = smooth turning).")]
    public float snapTurnAngle = 45f;

    [Tooltip("Use snap turning instead of smooth turning in VR.")]
    public bool useSnapTurn = false;

    // Runtime VR state
    bool isVRMode = false;
    bool teleportMode = false;          // toggled with B button
    bool bButtonPrevious = false;
    bool rightThumbPrevious = false;    // for jump (thumbstick click)
    bool snapTurnPending = false;
    float snapCooldown = 0.3f;
    float snapTimer = 0f;

    // Teleport arc visualiser
    LineRenderer teleportLine;
    GameObject teleportMarker;

    // XR device handles
    InputDevice leftController;
    InputDevice rightController;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator   = GetComponentInChildren<Animator>();
        audioSource = GetComponent<AudioSource>();

        playerInput = new PlayerInput();
        input = playerInput.Main;
        AssignInputs();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;

        // XR Origin (auto-find if not assigned)
        if (xrOrigin == null)
            xrOrigin = FindObjectOfType<XROrigin>();

        SetupTeleportVisuals();
    }

   void Start()
{
    DetectVRMode();
    StartCoroutine(DebugControllersDelayed());
}

IEnumerator DebugControllersDelayed()
{
    yield return new WaitForSeconds(2f);
    var devices = new List<UnityEngine.XR.InputDevice>();
    InputDevices.GetDevices(devices);
    Debug.Log("Total XR devices found: " + devices.Count);
    foreach (var d in devices)
        Debug.Log("Device: " + d.name + " valid: " + d.isValid);
}

    // ─────────────────────────────────────────────
    // VR Detection
    // ─────────────────────────────────────────────

   void DetectVRMode()
{
    bool xrActive = false;

    // Check for real headset
    if (XRGeneralSettings.Instance != null
        && XRGeneralSettings.Instance.Manager != null
        && XRGeneralSettings.Instance.Manager.activeLoader != null)
    {
        xrActive = true;
    }

    // Check for Meta XR Simulator or any active XR display
    if (!xrActive)
    {
        var displays = new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(displays);
        foreach (var display in displays)
        {
            if (display.running)
            {
                xrActive = true;
                break;
            }
        }
    }

    // Fallback — check if any XR devices are connected
    if (!xrActive)
    {
        var devices = new List<InputDevice>();
        InputDevices.GetDevices(devices);
        xrActive = devices.Count > 0;
    }

    isVRMode = xrActive;

    if (isVRMode)
    {
        Debug.Log("[PlayerController] VR headset detected — switching to VR controls.");
        InitialiseVRControllers();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    else
    {
        Debug.Log("[PlayerController] No VR headset — using desktop controls.");
    }
}

    void InitialiseVRControllers()
    {
        leftController  = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        // Re-query if not found yet (headset may still be initialising)
        InputDevices.deviceConnected += OnDeviceConnected;
    }

    void OnDeviceConnected(InputDevice device)
    {
        if (device.characteristics.HasFlag(InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller))
            leftController = device;

        if (device.characteristics.HasFlag(InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller))
            rightController = device;
    }

    void OnDestroy()
    {
        InputDevices.deviceConnected -= OnDeviceConnected;
    }

    // ─────────────────────────────────────────────
    // Teleport Visuals Setup
    // ─────────────────────────────────────────────

    void SetupTeleportVisuals()
    {
        // Line renderer for the teleport arc
        teleportLine = gameObject.AddComponent<LineRenderer>();
        teleportLine.startWidth  = 0.02f;
        teleportLine.endWidth    = 0.02f;
        teleportLine.positionCount = 2;
        teleportLine.enabled     = false;

        // Marker disc shown at landing point
        teleportMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        teleportMarker.transform.localScale = new Vector3(0.4f, 0.02f, 0.4f);
        Destroy(teleportMarker.GetComponent<Collider>());
        teleportMarker.SetActive(false);
    }

    // ─────────────────────────────────────────────
    // Update
    // ─────────────────────────────────────────────

    void Update()
    {
        isGrounded = controller.isGrounded;

        if (isVRMode)
        {
            VRUpdate();
        }
        else
        {
            MoveInput(input.Movement.ReadValue<Vector2>());
            LookInput(input.Look.ReadValue<Vector2>());
        }
    }

    // ─────────────────────────────────────────────
    // VR Update (all VR logic lives here)
    // ─────────────────────────────────────────────

    void VRUpdate()
    {
        if (!isActive) return;

        HandleVRTeleportToggle();

        if (teleportMode)
        {
            HandleTeleportAiming();
        }
        else
        {
            HandleVRLocomotion();
            HandleVRTurning();
            HandleVRJump();
        }

        // Gravity always applied
        _PlayerVelocity.y += gravity * Time.deltaTime;
        if (isGrounded && _PlayerVelocity.y < 0)
            _PlayerVelocity.y = -2f;

        controller.Move(_PlayerVelocity * Time.deltaTime);
    }

    // Toggle teleport mode with B button (right controller)
    void HandleVRTeleportToggle()
    {
        rightController.TryGetFeatureValue(CommonUsages.secondaryButton, out bool bPressed);

        if (bPressed && !bButtonPrevious)
        {
            teleportMode = !teleportMode;

            if (!teleportMode)
            {
                // Hide visuals when exiting teleport mode
                teleportLine.enabled = false;
                teleportMarker.SetActive(false);
            }
        }

        bButtonPrevious = bPressed;
    }

    // Smooth thumbstick locomotion + sprint (mirrors desktop logic)
    void HandleVRLocomotion()
    {
        leftController.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 leftStick);

        if (leftStick.magnitude < 0.1f) return;

        // Determine movement direction relative to the headset's forward
        Transform headTransform = cam != null ? cam.transform : (xrOrigin != null ? xrOrigin.Camera.transform : transform);
        Vector3 forward = Vector3.ProjectOnPlane(headTransform.forward, Vector3.up).normalized;
        Vector3 right   = Vector3.ProjectOnPlane(headTransform.right,   Vector3.up).normalized;

        Vector3 moveDir = (forward * leftStick.y + right * leftStick.x);

        // Reuse sprint logic
        HandleSprint();

        // Check left controller grip or left trigger as sprint in VR
        leftController.TryGetFeatureValue(CommonUsages.gripButton, out bool gripSprint);
        if (gripSprint) isSprinting = true;

        float speed = isSprinting ? sprintSpeed : walkSpeed;
        controller.Move(moveDir * speed * Time.deltaTime);
    }

    // Smooth or snap turning via right thumbstick X-axis
    void HandleVRTurning()
    {
        rightController.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 rightStick);

        if (useSnapTurn)
        {
            snapTimer -= Time.deltaTime;
            if (snapTimer <= 0f && Mathf.Abs(rightStick.x) > 0.6f)
            {
                float dir = Mathf.Sign(rightStick.x);
                transform.Rotate(Vector3.up, dir * snapTurnAngle);
                snapTimer = snapCooldown;
            }
        }
        else
        {
            if (Mathf.Abs(rightStick.x) > 0.1f)
                transform.Rotate(Vector3.up, rightStick.x * vrTurnSpeed * Time.deltaTime);
        }
    }

    // Right thumbstick click = jump in VR
    void HandleVRJump()
    {
        rightController.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool thumbClick);

        if (thumbClick && !rightThumbPrevious && isGrounded)
            _PlayerVelocity.y = Mathf.Sqrt(jumpHeight * -3.0f * gravity);

        rightThumbPrevious = thumbClick;
    }

    // Draw ray from right controller; right trigger confirms teleport
    void HandleTeleportAiming()
    {
        Transform source = rightControllerTransform != null ? rightControllerTransform : cam.transform;

        Ray ray = new Ray(source.position, source.forward);
        bool hit = Physics.Raycast(ray, out RaycastHit hitInfo, teleportMaxDistance, teleportMask);

        // Update line
        teleportLine.enabled = true;
        teleportLine.SetPosition(0, source.position);
        teleportLine.SetPosition(1, hit ? hitInfo.point : ray.GetPoint(teleportMaxDistance));

        // Update marker
        teleportMarker.SetActive(hit);
        if (hit) teleportMarker.transform.position = hitInfo.point + Vector3.up * 0.02f;

        // Confirm teleport on right trigger press
        rightController.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger);
        if (trigger && hit)
        {
            ExecuteTeleport(hitInfo.point);
        }
    }

    void ExecuteTeleport(Vector3 destination)
    {
        // Offset so the player stands on the surface, not inside it
        Vector3 targetPos = destination + Vector3.up * (controller.height * 0.5f + controller.skinWidth);
        controller.enabled = false;
        transform.position = targetPos;
        controller.enabled = true;

        _PlayerVelocity = Vector3.zero;

        // Exit teleport mode after jumping
        teleportMode = false;
        teleportLine.enabled = false;
        teleportMarker.SetActive(false);
    }

    // ─────────────────────────────────────────────
    // Desktop Input (unchanged)
    // ─────────────────────────────────────────────

    void MoveInput(Vector2 inputVec)
    {
        if (isActive)
        {
            Vector3 moveDirection = Vector3.zero;
            moveDirection.x = inputVec.x;
            moveDirection.z = inputVec.y;

            HandleSprint();

            float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;
            controller.Move(transform.TransformDirection(moveDirection) * currentSpeed * Time.deltaTime);
        }

        _PlayerVelocity.y += gravity * Time.deltaTime;

        if (isGrounded && _PlayerVelocity.y < 0)
            _PlayerVelocity.y = -2f;

        controller.Move(_PlayerVelocity * Time.deltaTime);
    }

    public void SetActiveState(bool state)
    {
        isActive = state;

        if (isActive)
            _PlayerVelocity = Vector3.zero;
    }

    void HandleSprint()
    {
        if (sprintOnCooldown)
        {
            cooldownTimer -= Time.deltaTime;

            if (cooldownTimer <= 0f)
                sprintOnCooldown = false;

            isSprinting = false;
            return;
        }

        // Desktop: left shift. VR sprint handled via grip in HandleVRLocomotion.
        bool shiftHeld = !isVRMode && Keyboard.current.leftShiftKey.isPressed;

        if (shiftHeld && sprintTimer < sprintDuration)
        {
            isSprinting = true;
            sprintTimer += Time.deltaTime;

            if (sprintTimer >= sprintDuration)
            {
                sprintOnCooldown = true;
                cooldownTimer    = sprintCooldown;
                isSprinting      = false;
            }
        }
        else if (!isVRMode)
        {
            isSprinting = false;
        }

        if (!isSprinting && !sprintOnCooldown)
            sprintTimer = Mathf.Max(0, sprintTimer - Time.deltaTime * 0.5f);
    }

    void LookInput(Vector3 inputVec)
    {
        float mouseX = inputVec.x;
        float mouseY = inputVec.y;

        xRotation -= mouseY * Time.deltaTime * sensitivity;
        xRotation  = Mathf.Clamp(xRotation, -80, 80);

        cam.transform.localRotation = Quaternion.Euler(xRotation, 0, 0);
        transform.Rotate(Vector3.up * (mouseX * Time.deltaTime * sensitivity));
    }

    void OnEnable()  => input.Enable();
    void OnDisable() => input.Disable();

    void Jump()
    {
        if (isGrounded && isActive && !isVRMode)
            _PlayerVelocity.y = Mathf.Sqrt(jumpHeight * -3.0f * gravity);
    }

    void AssignInputs()
    {
        input.Jump.performed += ctx => Jump();
    }
}