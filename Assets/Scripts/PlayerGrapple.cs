using UnityEngine;

// Web-grapple. Press Z to shoot the web in the direction PlayerAim is aiming
// (hold C to lock in place and pick a direction first, or just press Z to shoot ahead).
//
// 1. The web tip flies out, speeding up as it goes.
// 2. If it misses (flies out to max range without hitting anything), it comes back to Webb.
// 3. If it sticks to a wall (anything on the Ground layer):
//    - Shot sideways, straight up or down: the web pulls Webb toward that spot,
//      faster and faster, until Webb hits the wall. Press Z to let go early.
//      If he hits a wall or ceiling, he clings there on the web: press Space to
//      jump off it (an extra jump), or Z to let go and drop.
//    - Shot diagonally upward: Webb swings from the web like a pendulum, along a
//      circular arc under the anchor point, back and forth. Press Z or Jump to let go;
//      Webb keeps the speed and direction he had at that moment.
// 4. If it hits a boost orb (white circle, see BoostOrb), the web pulls Webb into the orb.
//    When he reaches it his speed is cancelled and he is launched straight up,
//    much higher than a normal jump. Press Z to let go early.
[DefaultExecutionOrder(100)] // run after PlayerAim so this frame's aim direction is used
public class PlayerGrapple : MonoBehaviour
{
    private enum State { Ready, Shooting, Returning, Pulling, Swinging, Clinging, OrbPulling }

    [SerializeField] private Rigidbody2D playerRb;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerAim playerAim;
    [Tooltip("What the web can stick to. Left empty, it uses the Ground layer.")]
    [SerializeField] private LayerMask grappleLayer;
    [SerializeField] private KeyCode fireKey = KeyCode.Z;

    [Header("Shooting the web")]
    [SerializeField] private float shootStartSpeed = 20f;
    [SerializeField] private float shootAcceleration = 150f;
    [SerializeField] private float shootMaxSpeed = 80f;
    [SerializeField] private float maxRange = 10f;

    [Header("Web coming back after a miss")]
    [SerializeField] private float returnStartSpeed = 20f;
    [SerializeField] private float returnAcceleration = 150f;
    [SerializeField] private float returnMaxSpeed = 80f;

    [Header("Pulling Webb to the wall")]
    [SerializeField] private float pullStartSpeed = 8f;
    [SerializeField] private float pullAcceleration = 90f;
    [SerializeField] private float pullMaxSpeed = 35f;
    [Tooltip("Safety limit: stop pulling after this many seconds even if Webb never touches the wall.")]
    [SerializeField] private float maxPullTime = 2f;

    [Header("Swinging (diagonal shots)")]
    [Tooltip("Gravity used for the swing. 49 matches Webb's normal falling (9.81 x PlayerController's gravity multiplier of 5).")]
    [SerializeField] private float swingGravity = 49f;
    [Tooltip("If the web sticks closer than this, Webb is pulled in instead of swinging.")]
    [SerializeField] private float minSwingLength = 1.5f;

    [Header("Boost orbs")]
    [Tooltip("How close to the orb's centre Webb has to get before it launches him.")]
    [SerializeField] private float orbArriveDistance = 0.3f;

    [Header("Web line")]
    [SerializeField] private float webWidth = 0.12f;
    [SerializeField] private Color webColor = new Color(0.9f, 0.9f, 0.9f, 0.9f);

    // True whenever the web is out (flying, coming back, pulling or swinging).
    public bool IsBusy => _state != State.Ready;
    // True while the web is stuck to a wall and pulling Webb.
    public bool IsPulling => _state == State.Pulling;
    // True while Webb is swinging from the web.
    public bool IsSwinging => _state == State.Swinging;
    // True while Webb is clinging to a wall at the end of a pull.
    public bool IsClinging => _state == State.Clinging;
    // True while the web is pulling Webb into a boost orb.
    public bool IsOrbPulling => _state == State.OrbPulling;

    private State _state = State.Ready;
    private Vector2 _tip;          // where the end of the web is right now (the anchor once it sticks)
    private Vector2 _shootDir;     // direction the web was shot in
    private float _tipSpeed;
    private float _pullSpeed;
    private float _pullTimer;
    private float _ropeLength;     // swing: fixed distance from the anchor to Webb
    private float _swingAngle;     // swing: angle from straight down, in radians (positive = right of the anchor)
    private float _swingSpeed;     // swing: angular speed, radians per second
    private float _savedGravityScale;
    private Collider2D _collider;
    private LineRenderer _web;
    private BoostOrb _orb;         // the boost orb being pulled to, if any

    void Awake()
    {
        if (!playerRb) playerRb = GetComponent<Rigidbody2D>();
        if (!playerController) playerController = GetComponent<PlayerController>();
        if (!playerAim) playerAim = GetComponent<PlayerAim>();
        if (grappleLayer.value == 0) grappleLayer = LayerMask.GetMask("Ground");
        _collider = GetComponent<Collider2D>();
        BuildWebLine();
    }

    void Update()
    {
        bool firePressed = Input.GetKeyDown(fireKey);

        if (_state == State.Ready && firePressed) Shoot();
        else if ((_state == State.Pulling || _state == State.OrbPulling) && firePressed) StopPulling(false);
        else if (_state == State.Swinging && (firePressed || Input.GetButtonDown("Jump"))) StopSwinging(true);
        else if (_state == State.Clinging && Input.GetButtonDown("Jump")) JumpOffWall();
        else if (_state == State.Clinging && firePressed) StopClinging();

        if (_state == State.Shooting) MoveTipOut(Time.deltaTime);
        else if (_state == State.Returning) MoveTipBack(Time.deltaTime);

        UpdateWebLine();
    }

    void FixedUpdate()
    {
        if (_state == State.Pulling) PullStep(Time.fixedDeltaTime);
        else if (_state == State.Swinging) SwingStep(Time.fixedDeltaTime);
        else if (_state == State.OrbPulling) OrbPullStep(Time.fixedDeltaTime);
        else if (_state == State.Clinging) playerRb.velocity = Vector2.zero; // stay stuck to the wall
    }

    void OnCollisionEnter2D(Collision2D collision) => CheckHitWall(collision);
    void OnCollisionStay2D(Collision2D collision) => CheckHitWall(collision);

    void OnDisable()
    {
        if (_state == State.Pulling || _state == State.Swinging || _state == State.Clinging || _state == State.OrbPulling) GiveBackMovement();
        _orb = null;
        _state = State.Ready;
        if (_web) _web.enabled = false;
    }

    private Vector2 Center => _collider ? _collider.bounds.center : (Vector2)transform.position;

    // ---------- Shooting and missing ----------

    private void Shoot()
    {
        _shootDir = playerAim ? playerAim.AimDirection : Vector2.right;
        _tip = Center;
        _tipSpeed = shootStartSpeed;
        _state = State.Shooting;
        Sfx.Play(Sfx.GrappleShot);
    }

    private void MoveTipOut(float dt)
    {
        _tipSpeed = Mathf.Min(_tipSpeed + shootAcceleration * dt, shootMaxSpeed);
        float step = _tipSpeed * dt;

        // Check the stretch the tip covers this frame so it can't skip through a thin wall
        RaycastHit2D hit = Physics2D.Raycast(_tip, _shootDir, step, grappleLayer);

        // A boost orb counts if the tip reaches it before (or without) hitting a wall
        BoostOrb orb = BoostOrb.FindHit(_tip, _shootDir, hit ? hit.distance : step, out _);
        if (orb)
        {
            AttachToOrb(orb);
            return;
        }

        if (hit)
        {
            _tip = hit.point;
            Attach();
            return;
        }

        _tip += _shootDir * step;

        // Missed: start bringing the web back
        if (Vector2.Distance(_tip, Center) >= maxRange)
        {
            _state = State.Returning;
            _tipSpeed = returnStartSpeed;
        }
    }

    private void MoveTipBack(float dt)
    {
        _tipSpeed = Mathf.Min(_tipSpeed + returnAcceleration * dt, returnMaxSpeed);
        float step = _tipSpeed * dt;
        Vector2 toPlayer = Center - _tip;

        if (toPlayer.magnitude <= step)
        {
            _state = State.Ready; // web is back, can shoot again
            return;
        }

        _tip += toPlayer.normalized * step;
    }

    // The web just stuck to a wall: swing for diagonal-up shots, pull for everything else
    private void Attach()
    {
        Sfx.Play(Sfx.GrappleHit);

        bool diagonalUp = Mathf.Abs(_shootDir.x) > 0.1f && _shootDir.y > 0.1f;
        float length = Vector2.Distance(Center, _tip);

        if (diagonalUp && length >= minSwingLength) StartSwinging(length);
        else StartPulling();
    }

    // ---------- Taking over movement while the web is stuck ----------

    private void TakeOverMovement()
    {
        // Let go of the C lock first: it restores normal gravity and movement,
        // which are then saved and paused here
        if (playerAim) playerAim.Suspended = true;

        _savedGravityScale = playerRb.gravityScale;
        playerRb.gravityScale = 0f;

        // PlayerController sets velocity and adds extra gravity every physics step,
        // so it is paused while the web moves Webb
        if (playerController) playerController.enabled = false;
    }

    private void GiveBackMovement()
    {
        playerRb.gravityScale = _savedGravityScale;
        if (playerController) playerController.enabled = true;
        if (playerAim) playerAim.Suspended = false;
    }

    // ---------- Pulling (sideways, straight up, straight down) ----------

    private void StartPulling()
    {
        _state = State.Pulling;
        TakeOverMovement();

        Vector2 pullDir = (_tip - Center).normalized;
        _pullSpeed = Mathf.Max(pullStartSpeed, Vector2.Dot(playerRb.velocity, pullDir));
        _pullTimer = 0f;
    }

    private void PullStep(float dt)
    {
        _pullTimer += dt;
        Vector2 toTip = _tip - Center;

        // Reached the anchor point
        if (toTip.magnitude < 0.25f)
        {
            ReachedWall();
            return;
        }

        // Something stopped Webb from getting there
        if (_pullTimer > maxPullTime)
        {
            StopPulling(true);
            return;
        }

        // Speed up toward the wall every physics step
        _pullSpeed = Mathf.Min(_pullSpeed + pullAcceleration * dt, pullMaxSpeed);
        playerRb.velocity = toTip.normalized * _pullSpeed;
    }

    // The pull brought Webb to the wall. Cling to walls and ceilings;
    // a pull straight down onto the floor just lands normally.
    private void ReachedWall()
    {
        Vector2 pullDir = (_tip - Center).normalized;
        if (pullDir.y < -0.5f) StopPulling(true);
        else StartClinging();
    }

    private void StopPulling(bool hitWall)
    {
        _state = State.Ready;
        _orb = null;
        if (hitWall) playerRb.velocity = Vector2.zero;
        GiveBackMovement();
    }

    // ---------- Boost orbs ----------
    // Like a pull, but toward the orb's centre. On arrival Webb's speed is
    // cancelled and the orb launches him straight up.

    private void AttachToOrb(BoostOrb orb)
    {
        Sfx.Play(Sfx.GrappleHit);
        _orb = orb;
        _tip = orb.Position;
        _state = State.OrbPulling;
        TakeOverMovement();

        Vector2 pullDir = (_tip - Center).normalized;
        _pullSpeed = Mathf.Max(pullStartSpeed, Vector2.Dot(playerRb.velocity, pullDir));
        _pullTimer = 0f;
    }

    private void OrbPullStep(float dt)
    {
        if (!_orb || !_orb.isActiveAndEnabled)
        {
            StopPulling(false);
            return;
        }

        _pullTimer += dt;
        _tip = _orb.Position;
        Vector2 toOrb = _tip - Center;

        // Close enough, or would reach it this step: snap onto the orb and launch
        if (toOrb.magnitude <= Mathf.Max(orbArriveDistance, _pullSpeed * dt))
        {
            playerRb.position += toOrb;
            LaunchFromOrb();
            return;
        }

        // Something stopped Webb from getting there
        if (_pullTimer > maxPullTime)
        {
            StopPulling(true);
            return;
        }

        _pullSpeed = Mathf.Min(_pullSpeed + pullAcceleration * dt, pullMaxSpeed);
        playerRb.velocity = toOrb.normalized * _pullSpeed;
    }

    private void LaunchFromOrb()
    {
        BoostOrb orb = _orb;
        _state = State.Ready;
        _orb = null;
        GiveBackMovement();

        // Cancel all speed (including leftover swing momentum), then launch straight up
        if (playerController) playerController.CancelMomentum();
        playerRb.velocity = new Vector2(0f, orb.launchSpeed);
        orb.Used();
        Sfx.Play(Sfx.Jump);
    }

    // ---------- Clinging to the wall after a pull ----------
    // Movement stays paused (no gravity, PlayerController off) and the web stays
    // attached, so Webb hangs on the wall until he jumps or lets go.

    private void StartClinging()
    {
        _state = State.Clinging;
        playerRb.velocity = Vector2.zero;
    }

    // Extra jump: Space while clinging launches Webb straight up with a normal jump.
    // Arrow keys steer him in the air as usual.
    private void JumpOffWall()
    {
        _state = State.Ready;
        GiveBackMovement();
        float jumpSpeed = playerController ? playerController.jumpHeight : 20f;
        playerRb.velocity = new Vector2(0f, jumpSpeed);
        Sfx.Play(Sfx.Jump);
    }

    // Z while clinging: let go of the web and drop.
    private void StopClinging()
    {
        _state = State.Ready;
        playerRb.velocity = Vector2.zero;
        GiveBackMovement();
    }

    // ---------- Swinging (diagonal-up shots) ----------
    // Webb is kept exactly _ropeLength from the anchor, so he moves along a circle
    // around it. Gravity speeds him up toward the bottom and slows him on the way
    // up the other side, like a pendulum. No energy is lost, so he keeps swinging
    // back and forth to the same height until he lets go.

    private void StartSwinging(float length)
    {
        _state = State.Swinging;
        TakeOverMovement();

        _ropeLength = length;
        _swingAngle = AngleFromAnchor();

        // Keep whatever speed Webb already had along the direction of the swing
        _swingSpeed = Vector2.Dot(playerRb.velocity, SwingTangent(_swingAngle)) / _ropeLength;
    }

    private void SwingStep(float dt)
    {
        // Re-read the angle from where Webb really is, in case something nudged him
        _swingAngle = AngleFromAnchor();

        // Pendulum: angular acceleration = -(g / L) * sin(angle)
        _swingSpeed += -(swingGravity / _ropeLength) * Mathf.Sin(_swingAngle) * dt;
        float nextAngle = _swingAngle + _swingSpeed * dt;

        // Move Webb to the next point on the circle. Setting velocity (instead of
        // teleporting) lets walls and floors still block him.
        Vector2 target = _tip + _ropeLength * new Vector2(Mathf.Sin(nextAngle), -Mathf.Cos(nextAngle));
        playerRb.velocity = (target - Center) / dt;
    }

    // Let go of the web. keepMomentum: fly off with the swing's speed and direction.
    private void StopSwinging(bool keepMomentum)
    {
        _state = State.Ready;
        Vector2 swingVelocity = SwingTangent(_swingAngle) * (_swingSpeed * _ropeLength);
        GiveBackMovement();

        if (keepMomentum && playerController) playerController.LaunchWithMomentum(swingVelocity);
        else playerRb.velocity = keepMomentum ? swingVelocity : Vector2.zero;
    }

    // Angle of Webb around the anchor, measured from straight down (positive = to the right)
    private float AngleFromAnchor()
    {
        Vector2 fromAnchor = Center - _tip;
        return Mathf.Atan2(fromAnchor.x, -fromAnchor.y);
    }

    // Direction Webb moves along the circle when the angle increases
    private static Vector2 SwingTangent(float angle)
    {
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    // ---------- Running into walls ----------

    // Pulling: stop when Webb runs into a wall in the direction he is being pulled.
    // Swinging: let go (and stop) when Webb swings into a wall.
    // Brushing the floor or a wall at a right angle to the movement does not count.
    private void CheckHitWall(Collision2D collision)
    {
        if (_state != State.Pulling && _state != State.Swinging && _state != State.OrbPulling) return;
        if ((grappleLayer.value & (1 << collision.gameObject.layer)) == 0) return;

        Vector2 moveDir = _state == State.Pulling || _state == State.OrbPulling
            ? (_tip - Center).normalized
            : SwingTangent(_swingAngle) * Mathf.Sign(_swingSpeed);

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (Mathf.Abs(Vector2.Dot(collision.GetContact(i).normal, moveDir)) > 0.5f)
            {
                if (_state == State.OrbPulling) StopPulling(true);
                else if (_state == State.Pulling) ReachedWall();
                else StopSwinging(false);
                return;
            }
        }
    }

    // ---------- Web line ----------

    private void BuildWebLine()
    {
        var webObject = new GameObject("Web");
        webObject.transform.SetParent(transform, false);
        _web = webObject.AddComponent<LineRenderer>();
        _web.useWorldSpace = true;
        _web.positionCount = 2;
        _web.startWidth = webWidth;
        _web.endWidth = webWidth;
        _web.sortingOrder = 9;

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (!shader) shader = Shader.Find("Sprites/Default");
        _web.material = new Material(shader);
        _web.startColor = webColor;
        _web.endColor = webColor;
        _web.enabled = false;
    }

    private void UpdateWebLine()
    {
        _web.enabled = _state != State.Ready;
        if (!_web.enabled) return;
        _web.SetPosition(0, Center);
        _web.SetPosition(1, _tip);
    }
}
