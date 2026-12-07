using UnityEngine;

// Aiming for the web-grapple.
// Arrow keys (or WASD) pick one of 8 directions. Holding C locks Webb in place
// so the player can line up a shot, and shows an arrow for where the grapple will go.
// PlayerGrapple reads AimDirection when Z is pressed.
public class PlayerAim : MonoBehaviour
{
    [SerializeField] private Rigidbody2D playerRb;
    [SerializeField] private PlayerController playerController;

    [SerializeField] private KeyCode holdKey = KeyCode.C;

    [Header("Aim arrow")]
    [SerializeField] private float arrowLength = 4f;
    [SerializeField] private float arrowWidth = 0.25f;
    [SerializeField] private Color arrowColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] private bool showArrowWhenNotHolding;

    // Normalized direction the grapple should fire in. Always one of 8 directions.
    public Vector2 AimDirection { get; private set; } = Vector2.right;

    // True while C is held and the player is locked in place.
    public bool IsHolding { get; private set; }

    // Set by PlayerGrapple while the web is pulling Webb. Lets go of the C lock
    // (and ignores C) so the pull can move Webb. Aiming still works.
    public bool Suspended
    {
        get => _suspended;
        set
        {
            _suspended = value;
            if (value && IsHolding) StopHolding();
        }
    }

    private int _facing = 1;
    private float _savedGravityScale;
    private LineRenderer _arrow;
    private bool _ready;
    private bool _suspended;

    void Awake()
    {
        Setup();
    }

    void Update()
    {
        HandleInput(Input.GetKey(holdKey), Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    }

    void FixedUpdate()
    {
        // Keep the player pinned while holding, even if something bumps them
        if (IsHolding)
        {
            playerRb.velocity = Vector2.zero;
        }
    }

    void OnDisable()
    {
        if (IsHolding) StopHolding();
    }

    // Split out from Update so it can be tested without real key presses
    public void HandleInput(bool holdPressed, float horizontal, float vertical)
    {
        Setup();

        if (_suspended) holdPressed = false;

        int x = horizontal > 0.1f ? 1 : horizontal < -0.1f ? -1 : 0;
        int y = vertical > 0.1f ? 1 : vertical < -0.1f ? -1 : 0;

        if (x != 0) _facing = x;

        if (holdPressed && !IsHolding) StartHolding();
        else if (!holdPressed && IsHolding) StopHolding();

        // No direction pressed: aim straight ahead the way Webb is facing.
        // Only up or down pressed: aim straight up or down.
        // Both pressed: aim diagonally.
        Vector2 dir = (x == 0 && y == 0) ? new Vector2(_facing, 0) : new Vector2(x, y);
        AimDirection = dir.normalized;

        if (IsHolding)
        {
            playerRb.velocity = Vector2.zero;
        }

        UpdateArrow();
    }

    private void StartHolding()
    {
        IsHolding = true;
        Sfx.Play(Sfx.Aim);
        _savedGravityScale = playerRb.gravityScale;
        playerRb.gravityScale = 0f;
        playerRb.velocity = Vector2.zero;

        // PlayerController sets velocity and adds extra gravity every physics step,
        // so it is paused while the player is locked in place
        if (playerController) playerController.enabled = false;
    }

    private void StopHolding()
    {
        IsHolding = false;
        playerRb.gravityScale = _savedGravityScale;
        if (playerController) playerController.enabled = true;
    }

    private void Setup()
    {
        if (_ready) return;
        _ready = true;

        if (!playerRb) playerRb = GetComponent<Rigidbody2D>();
        if (!playerController) playerController = GetComponent<PlayerController>();

        var arrowObject = new GameObject("AimArrow");
        arrowObject.transform.SetParent(transform, false);
        _arrow = arrowObject.AddComponent<LineRenderer>();
        _arrow.useWorldSpace = true;
        _arrow.positionCount = 2;
        _arrow.startWidth = arrowWidth;
        _arrow.endWidth = arrowWidth * 0.3f;
        _arrow.numCapVertices = 2;
        _arrow.sortingOrder = 10;

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (!shader) shader = Shader.Find("Sprites/Default");
        _arrow.material = new Material(shader);
        _arrow.startColor = arrowColor;
        _arrow.endColor = arrowColor;
        _arrow.enabled = false;
    }

    private void UpdateArrow()
    {
        bool show = IsHolding || showArrowWhenNotHolding;
        _arrow.enabled = show;
        if (!show) return;

        Vector3 start = transform.position;
        Vector3 end = start + (Vector3)(AimDirection * arrowLength);
        _arrow.SetPosition(0, start);
        _arrow.SetPosition(1, end);
    }
}
