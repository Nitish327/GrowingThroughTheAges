using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    PlayerInput playerInput;
    PlayerInput.MainActions input;

    public KeyCode switchKey = KeyCode.E;

    CharacterController controller;
    Animator animator;
    AudioSource audioSource;

    [Header("Controller")]
    public DisableArmsEnableGun arms;
    public float walkSpeed = 5f;
    public float sprintSpeed = 10f;
    public float sprintDuration = 3f;
    public float sprintCooldown = 5f;
    public float gravity = -9.8f;
    public float jumpHeight = 1.2f;

    float sprintTimer;
    float cooldownTimer;
    bool isSprinting;
    bool sprintOnCooldown;

    [Header("Attacking")]
    public swordInfo sword;
    public axeInfo axe;
    public warHammerInfo hammer;
    public spearInfo spear;
    public float attackDistance = 3f;
    public float attackDelay = 0.4f;
    public float attackSpeed = 1f;
    public int attackDamage = 1;
    public float knockbackForce = 5f;
    public LayerMask attackLayer;

    Vector3 _PlayerVelocity;
    bool isGrounded;

    [Header("Camera")]
    public Camera cam;
    public float sensitivity;

    float xRotation = 0f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        audioSource = GetComponent<AudioSource>();

        playerInput = new PlayerInput();
        input = playerInput.Main;
        AssignInputs();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        isGrounded = controller.isGrounded;

    }

    void FixedUpdate()
    {
        MoveInput(input.Movement.ReadValue<Vector2>());
    }

    void LateUpdate()
    {
        LookInput(input.Look.ReadValue<Vector2>());
    }

    void MoveInput(Vector2 inputVec)
    {
        Vector3 moveDirection = Vector3.zero;
        moveDirection.x = inputVec.x;
        moveDirection.z = inputVec.y;

        HandleSprint();

        float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;

        controller.Move(transform.TransformDirection(moveDirection) * currentSpeed * Time.deltaTime);

        _PlayerVelocity.y += gravity * Time.deltaTime;

        if (isGrounded && _PlayerVelocity.y < 0)
            _PlayerVelocity.y = -2f;

        controller.Move(_PlayerVelocity * Time.deltaTime);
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

        if (Keyboard.current.leftShiftKey.isPressed && sprintTimer < sprintDuration)
        {
            isSprinting = true;
            sprintTimer += Time.deltaTime;

            if (sprintTimer >= sprintDuration)
            {
                sprintOnCooldown = true;
                cooldownTimer = sprintCooldown;
                isSprinting = false;
            }
        }
        else
        {
            isSprinting = false;
        }

        if (!isSprinting && !sprintOnCooldown)
        {
            sprintTimer = Mathf.Max(0, sprintTimer - Time.deltaTime * 0.5f);
        }
    }

    void LookInput(Vector3 inputVec)
    {
        float mouseX = inputVec.x;
        float mouseY = inputVec.y;

        xRotation -= (mouseY * Time.deltaTime * sensitivity);
        xRotation = Mathf.Clamp(xRotation, -80, 80);

        cam.transform.localRotation = Quaternion.Euler(xRotation, 0, 0);
        transform.Rotate(Vector3.up * (mouseX * Time.deltaTime * sensitivity));
    }

    void OnEnable()
    {
        input.Enable();
    }

    void OnDisable()
    {
        input.Disable();
    }

    void Jump()
    {
        if (isGrounded)
            _PlayerVelocity.y = Mathf.Sqrt(jumpHeight * -3.0f * gravity);
    }

    void AssignInputs()
    {
        input.Jump.performed += ctx => Jump();
    }

   
}
  
