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
        playerRb.velocity = new Vector2(_horizontalInput * speed, playerRb.velocity.y);
    }
}
