
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class KnifeScript : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform knifeChild;

    [Header("Launch Settings")]
    [SerializeField] private float horizontalSpeed = 1.5f;
    [SerializeField] private float verticalSpeed = 3f;

    [Header("Gravity Settings")]
    [SerializeField, Min(0f)] private float gravityMultiplier = 1.5f;

    [Header("Rotation Settings")]
    [SerializeField, Min(0f)] private float rotationSpeed = 720f;

    private const float FLIP_ANGLE = 360f;

    private Rigidbody rb;

    private bool launchRequested;
    private float remainingRotation;

    private bool CanPlay =>
        GameManager.instance != null &&
        GameManager.instance.IsPlaying;

    // ==============================
    // Initialization
    // ==============================

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (knifeChild == null && transform.childCount > 0)
        {
            knifeChild = transform.GetChild(0);
        }

        if (knifeChild == null)
        {
            Debug.LogError("Knife transform is missing!", this);
            enabled = false;
            return;
        }

        ConfigureRigidbody();
    }

    private void ConfigureRigidbody()
    {
        rb.isKinematic = false;
        rb.useGravity = true;

        rb.interpolation =
            RigidbodyInterpolation.Interpolate;

        rb.collisionDetectionMode =
            CollisionDetectionMode.Continuous;

        rb.constraints =
            RigidbodyConstraints.FreezeRotation;
    }

    // ==============================
    // Unity Updates
    // ==============================

    private void Update()
    {
        if (!CanPlay)
        {
            launchRequested = false;
            return;
        }

        HandleInput();
        UpdateRotation();
    }

    private void FixedUpdate()
    {
        if (!CanPlay)
            return;

        if (HasReachedFinish())
        {
            CompleteLevel();
            return;
        }

        if (launchRequested)
        {
            launchRequested = false;
            Launch();
        }

        ApplyGravity();
    }

    // ==============================
    // Input
    // ==============================

    private void HandleInput()
    {
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            RequestLaunch();
        }
    }

    public void RequestLaunch()
    {
        if (CanPlay)
            launchRequested = true;
    }

    // ==============================
    // Movement
    // ==============================

    private void Launch()
    {
        rb.linearVelocity = new Vector3(
            horizontalSpeed,
            verticalSpeed,
            0f
        );

        remainingRotation = FLIP_ANGLE;
    }

    private void ApplyGravity()
    {
        if (rb.isKinematic || gravityMultiplier == 1f)
            return;

        rb.AddForce(
            Physics.gravity * (gravityMultiplier - 1f),
            ForceMode.Acceleration
        );
    }

    // ==============================
    // Rotation
    // ==============================

    private void UpdateRotation()
    {
        if (remainingRotation <= 0f)
            return;

        float rotationStep = Mathf.Min(
            rotationSpeed * Time.deltaTime,
            remainingRotation
        );

        knifeChild.Rotate(
            0f,
            0f,
            -rotationStep,
            Space.Self
        );

        remainingRotation -= rotationStep;
    }

    // ==============================
    // Level Completion
    // ==============================

    private bool HasReachedFinish()
    {
        return rb.position.x >=
            GameManager.instance.FinishX;
    }

    private void CompleteLevel()
    {
        launchRequested = false;
        remainingRotation = 0f;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        GameManager.instance.GameWon();
    }
}
