using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(PlayerHealth))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float acceleration = 24f;
    [SerializeField] private float maxSpeed = 6f;
    [SerializeField] private float sprintSpeed = 9f;
    [SerializeField] private float crouchSpeed = 3f;
    [SerializeField] private float jumpImpulse = 7f;
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.24f;
    [SerializeField] private Animator animator;
    [SerializeField] private ParticleSystem landingEffect;

    private Rigidbody body;
    private CapsuleCollider capsule;
    private float inputX;
    private float inputZ;
    private bool sprinting;
    private bool crouching;
    private bool wasGrounded;
    private bool inputEnabled = true;

    public bool IsGrounded { get; private set; }
    public bool IsCrouching => crouching;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        body.constraints = RigidbodyConstraints.FreezeRotation;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        if (!inputEnabled || GameManager.IsPaused) return;
        if (Input.GetMouseButtonDown(0)) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        inputX = Input.GetAxisRaw("Horizontal");
        inputZ = Input.GetAxisRaw("Vertical");
        sprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        crouching = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        capsule.height = crouching ? 1.1f : 1.9f;
        capsule.center = crouching ? new Vector3(0f, -0.4f, 0f) : Vector3.zero;

        if (Input.GetButtonDown("Jump") && IsGrounded && !crouching)
            body.AddForce(Vector3.up * jumpImpulse, ForceMode.Impulse);

        Vector3 planarVelocity = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
        if (animator != null)
        {
            animator.SetFloat("Speed", Mathf.Clamp01(planarVelocity.magnitude / sprintSpeed));
            animator.SetFloat("CrouchSpeed", Mathf.Clamp01(planarVelocity.magnitude / crouchSpeed));
            animator.SetBool("Crouch", crouching);
            // The current controller uses locomotion and crouch blend trees; no air state is required.
        }
    }

    private void FixedUpdate()
    {
        Vector3 origin = groundCheck != null ? groundCheck.position : transform.position + Vector3.down * (capsule.height * 0.5f - 0.06f);
        IsGrounded = false;
        Collider[] groundHits = Physics.OverlapSphere(origin, groundCheckRadius, groundMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < groundHits.Length; i++)
        {
            if (groundHits[i] != capsule && !groundHits[i].transform.IsChildOf(transform))
            {
                IsGrounded = true;
                break;
            }
        }
        if (!wasGrounded && IsGrounded && landingEffect != null)
            Instantiate(landingEffect, transform.position + Vector3.down * 0.85f, Quaternion.identity).Play();
        wasGrounded = IsGrounded;

        Transform cameraTransform = Camera.main != null ? Camera.main.transform : transform;
        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        Vector3 direction = Vector3.ClampMagnitude(forward * inputZ + right * inputX, 1f);
        float speed = crouching ? crouchSpeed : (sprinting ? sprintSpeed : maxSpeed);
        Vector3 targetVelocity = direction * speed;
        Vector3 currentVelocity = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
        body.AddForce((targetVelocity - currentVelocity) * acceleration, ForceMode.Acceleration);

        if (direction.sqrMagnitude > 0.02f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, 12f * Time.fixedDeltaTime));
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Collectible item = other.GetComponent<Collectible>();
        if (item == null || GameManager.Instance == null) return;
        GameManager.Instance.AddScore(item.Points);
        PickupEffect feedback = other.GetComponent<PickupEffect>();
        if (feedback != null) feedback.Play(other.transform.position);
        Destroy(other.gameObject);
    }

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
        if (!enabled) { inputX = 0f; inputZ = 0f; body.linearVelocity = Vector3.zero; }
    }
}
