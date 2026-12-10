using UnityEngine;
using UnityEngine.Serialization;

public class PlayerController : MonoBehaviour
{
    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
    private static readonly int IsJumpingHash = Animator.StringToHash("IsJumping");
    private static readonly int IsFallingHash = Animator.StringToHash("IsFalling");

    [FormerlySerializedAs("playerRB")] [SerializeField]
    private Rigidbody2D playerRb;

    [SerializeField]
    private LayerMask groundLayer;

    [SerializeField]
    private Transform visualRoot;
    
    [SerializeField]
    private Animator playerAnimator;

    [SerializeField] public float speed = 10f;
    [SerializeField] public float jumpHeight = 20f;

    private float _horizontalInput;

    private bool _grounded;
    private bool _wasGrounded = true;
    private float _airTime;
    private float _stepTimer;
    [SerializeField] private float stepInterval = 0.25f;
    private Transform _groundCheck;
    [SerializeField] private float groundCastDist = 0.15f;
    [SerializeField] private float gravityMultiplier = 5f;

    // Momentum kept after letting go of a web swing
    [Tooltip("How fast leftover swing speed fades toward normal running speed in the air (units per second, per second).")]
    [SerializeField] private float momentumFalloff = 8f;
    private bool _carryingMomentum;
    private float _carryX;
    private float _carryGraceTimer;

    private bool _hasAnimatorOverride;

    void Awake()
    {
        if (!playerRb) playerRb = GetComponent<Rigidbody2D>();
        if (!playerAnimator) playerAnimator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        _groundCheck = transform.Find("GroundCheck");
    }

    void Update()
    {
        // Get horizontal input
        _horizontalInput = Input.GetAxisRaw("Horizontal");
    
        // Making player turn left/right depending on direction pressed
        if (visualRoot != null)
        {
            if (_horizontalInput > 0.01f)
            {
                Vector3 scale = visualRoot.localScale;
                scale.x = Mathf.Abs(scale.x);
                visualRoot.localScale = scale;
            }
            else if (_horizontalInput < -0.01f)
            {
                Vector3 scale = visualRoot.localScale;
                scale.x = -Mathf.Abs(scale.x);
                visualRoot.localScale = scale;
            }
        }
        
        // Check if player is grounded
        _grounded = _groundCheck && Physics2D.Raycast(_groundCheck.position, Vector2.down, groundCastDist, groundLayer);

        // Landing sound (only after a real fall, not a tiny bump)
        if (_grounded && !_wasGrounded && _airTime > 0.15f) Sfx.Play(Sfx.Land);
        _airTime = _grounded ? 0f : _airTime + Time.deltaTime;
        _wasGrounded = _grounded;

        // Footstep sounds while running on the ground
        if (_grounded && _horizontalInput != 0)
        {
            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                Sfx.Play(Sfx.Step);
                _stepTimer = stepInterval;
            }
        }
        else
        {
            _stepTimer = 0f;
        }

        // Jump
        if (Input.GetButtonDown("Jump") && _grounded)
        {
            playerRb.velocity = new Vector2(playerRb.velocity.x, jumpHeight);
            Sfx.Play(Sfx.Jump);
        }

        if (!_hasAnimatorOverride)
        {
            UpdateAnimatorFromPhysics();
        }
    }

    void OnEnable()
    {
        // Re-evaluate immediately when re-enabled after a grapple/aim lock
        if (!_hasAnimatorOverride)
        {
            UpdateAnimatorFromPhysics();
        }
    }

    private void UpdateAnimatorFromPhysics()
    {
        if (!playerAnimator || !playerRb) return;

        bool isMovingHorizontally = Mathf.Abs(playerRb.velocity.x) > 0.1f || (_grounded && Mathf.Abs(_horizontalInput) > 0.01f);
        bool isWalking = _grounded && isMovingHorizontally;
        bool isJumping = !_grounded && playerRb.velocity.y > 0.1f;
        bool isFalling = !_grounded && playerRb.velocity.y < -0.1f;

        ApplyAnimatorBools(isWalking, isJumping, isFalling);
    }

    public void SetAnimatorOverride(bool isWalking, bool isJumping, bool isFalling)
    {
        _hasAnimatorOverride = true;
        ApplyAnimatorBools(isWalking, isJumping, isFalling);
    }

    public void ClearAnimatorOverride()
    {
        _hasAnimatorOverride = false;
        UpdateAnimatorFromPhysics();
    }

    private void ApplyAnimatorBools(bool isWalking, bool isJumping, bool isFalling)
    {
        if (!playerAnimator) return;
        playerAnimator.SetBool(IsWalkingHash, isWalking);
        playerAnimator.SetBool(IsJumpingHash, isJumping);
        playerAnimator.SetBool(IsFallingHash, isFalling);
    }

    void FixedUpdate()
    {
        playerRb.AddForce(Physics2D.gravity * (gravityMultiplier - 1f), ForceMode2D.Force);
        float targetX = _horizontalInput * speed;

        if (_carryingMomentum)
        {
            // Keep the swing's sideways speed, fading toward normal control.
            // Ends on landing (after a short grace period) or once it has faded.
            _carryGraceTimer -= Time.fixedDeltaTime;
            _carryX = Mathf.MoveTowards(_carryX, targetX, momentumFalloff * Time.fixedDeltaTime);
            if ((_grounded && _carryGraceTimer <= 0f) || Mathf.Approximately(_carryX, targetX))
                _carryingMomentum = false;
            playerRb.velocity = new Vector2(_carryX, playerRb.velocity.y);
        }
        else
        {
            playerRb.velocity = new Vector2(targetX, playerRb.velocity.y);
        }
    }

    // Called by PlayerGrapple when a boost orb launches Webb: drop any leftover swing momentum.
    public void CancelMomentum()
    {
        _carryingMomentum = false;
        _carryX = 0f;
    }

    // Called by PlayerGrapple when Webb lets go of a swing: launch him with the
    // swing's velocity and keep the sideways part instead of snapping to run speed.
    public void LaunchWithMomentum(Vector2 velocity)
    {
        playerRb.velocity = velocity;
        _carryX = velocity.x;
        _carryingMomentum = true;
        _carryGraceTimer = 0.1f;
    }
}