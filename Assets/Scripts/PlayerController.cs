using UnityEngine;
using UnityEngine.Serialization;

public class PlayerController : MonoBehaviour
{
    [FormerlySerializedAs("playerRB")] [SerializeField]
    private Rigidbody2D playerRb;

    [SerializeField]
    private LayerMask groundLayer;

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

    void Start()
    { 
        _groundCheck = transform.Find("GroundCheck");
    }

    void Update()
    {
        // Get horizontal input
        _horizontalInput = Input.GetAxisRaw("Horizontal");

        // Check if player is grounded
        _grounded = Physics2D.Raycast(_groundCheck.position, Vector2.down, groundCastDist, groundLayer);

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
