using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal; 

[RequireComponent(typeof(Rigidbody2D), typeof(TouchingDirections), typeof(Damageable))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 4f;
    public float runSpeed = 6f;
    public float crouchSpeed = 1.8f;
    public float airWalkSpeed = 3f;
    public float jumpImpulse = 6f;

    [Header("SES Tool Upgrades")]
    public float dashSpeed = 13f;
    public float dashDuration = 0.18f;
    public float dashCooldown = 1.1f;

    private bool canDoubleJump = false;
    private bool hasUsedAirAttackHang = false;
    private bool isDashing = false;
    private float dashTimer = 0f;
    private float dashCooldownTimer = 0f;

    public Light2D torchLight;
    public AudioSource torchAudioSource;
    public AudioClip toggleTorchSound;
    //private bool torchOn = false;
    Vector2 moveInput;
    TouchingDirections touchingDirections;
    Damageable damageable;

    void Start()
    {
        if (torchLight != null)
            torchLight.enabled = false;

        // Apply Anti-Virus Blade damage boost when unlocked (Level 5 Digital Realm!)
        if (PlayerTools.HasTool(SESToolType.AntiVirusBlade))
        {
            foreach (var atk in GetComponentsInChildren<Attack>(true))
                atk.damageAmount = Mathf.RoundToInt(atk.damageAmount * 1.5f);
        }
    }


    public float CurrentMoveSpeed {
        get {
            if (CanMove) {
                if (IsMoving && !touchingDirections.IsOnWall) {
                    if (touchingDirections.IsGrounded) {
                        if (IsCrouching) return crouchSpeed;
                        return IsRunning ? runSpeed : walkSpeed;
                    } else {
                        return airWalkSpeed;
                    }
                } else {
                    return 0;
                }
            } else {
                return 0;
            }
        }
    }

    [SerializeField] private bool _isMoving = false;
    public bool IsMoving {
        get => _isMoving;
        private set {
            _isMoving = value;
            animator.SetBool(AnimationStrings.isMoving, value);
        }
    }

    [SerializeField] private bool _isRunning = false;
    public bool IsRunning {
        get => _isRunning;
        set {
            _isRunning = value;
            animator.SetBool(AnimationStrings.isRunning, value);
        }
    }

    [SerializeField] private bool _isCrouching = false;
    public bool IsCrouching {
        get => _isCrouching;
        private set {
            if (_isCrouching == value) return;
            _isCrouching = value;
            animator.SetBool(AnimationStrings.isCrouching, value);
            ApplyCrouchCollider(value);
        }
    }

    private CapsuleCollider2D playerCollider;
    private Vector2 standingColliderSize;
    private Vector2 standingColliderOffset;

    public bool _isFacingRight = true;
    public bool IsFacingRight {
        get => _isFacingRight;
        private set {
            _isFacingRight = value;
        }
    }

    public bool CanMove => animator.GetBool(AnimationStrings.canMove);
    public bool IsAlive => animator.GetBool(AnimationStrings.isAlive);

    Rigidbody2D rb;
    Animator animator;

    // === FLIP SOLUTIONS ===

    // Option A: If using SpriteRenderer
    // private SpriteRenderer spriteRenderer;

    // Option B: If using SkinnedMeshRenderer and bone rig
    public Transform rootBone; // Assign this manually in Inspector

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        touchingDirections = GetComponent<TouchingDirections>();
        damageable = GetComponent<Damageable>();
        playerCollider = GetComponent<CapsuleCollider2D>();
        if (playerCollider != null)
        {
            standingColliderSize = playerCollider.size;
            standingColliderOffset = playerCollider.offset;
        }

        // Auto-bind bone_1 so facing flip works in every level (even if rootBone wasn't manually assigned in Inspector)
        if (rootBone == null)
            rootBone = transform.Find("bone_1");

        // spriteRenderer = GetComponent<SpriteRenderer>(); // Uncomment if using SpriteRenderer
    }

    private void FixedUpdate()
    {
        if (touchingDirections.IsGrounded)
        {
            canDoubleJump = true;
            hasUsedAirAttackHang = false;
        }

        // Update Crouch state (hold S / Down Arrow / C / Left Ctrl while grounded)
        bool wantsCrouch = moveInput.y < -0.5f ||
            (Keyboard.current != null && (Keyboard.current.cKey.isPressed || Keyboard.current.leftCtrlKey.isPressed));
        IsCrouching = wantsCrouch && touchingDirections.IsGrounded && IsAlive && CanMove && !isDashing && !IsBlockedByUIOrDialogue();

        if (dashCooldownTimer > 0f)
            dashCooldownTimer -= Time.fixedDeltaTime;

        if (isDashing)
        {
            dashTimer -= Time.fixedDeltaTime;
            float dir = IsFacingRight ? 1f : -1f;
            rb.velocity = new Vector2(dir * dashSpeed, 0f);
            if (dashTimer <= 0f)
                isDashing = false;
            animator.SetFloat(AnimationStrings.yVelocity, rb.velocity.y);
            return;
        }

        if (!damageable.LockVelocity)
            rb.velocity = new Vector2(moveInput.x * CurrentMoveSpeed, rb.velocity.y);

        animator.SetFloat(AnimationStrings.yVelocity, rb.velocity.y);
    }

    public void onMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();

        if (IsAlive)
        {
            IsMoving = Mathf.Abs(moveInput.x) > 0.05f;
            SetFacingDirection(moveInput);
        }
        else
        {
            IsMoving = false;
        }
    }

    private void SetFacingDirection(Vector2 moveInput)
    {
        if (Mathf.Abs(moveInput.x) > 0.05f)
        {
            bool facingRight = moveInput.x > 0;
            _isFacingRight = facingRight;

            // Flip the root Player transform on X so all SpriteSkin meshes, bones, Attack hitbox, and lights mirror cleanly
            Vector3 rootScale = transform.localScale;
            float oldScaleX = rootScale.x;
            float newScaleX = Mathf.Abs(oldScaleX) * (facingRight ? 1f : -1f);

            if (!Mathf.Approximately(oldScaleX, newScaleX))
            {
                // Compensate for the off-center pivot/collider offset so Kapila rotates in place without jumping sideways
                if (playerCollider != null && Mathf.Abs(standingColliderOffset.x) > 0.001f)
                {
                    float pivotShiftX = (oldScaleX - newScaleX) * standingColliderOffset.x;
                    Vector3 pos = transform.position;
                    pos.x += pivotShiftX;
                    transform.position = pos;
                    if (rb != null)
                        rb.position = new Vector2(pos.x, rb.position.y);
                }

                rootScale.x = newScaleX;
                transform.localScale = rootScale;
            }

            // Keep bone_1 scale positive so we never double-flip or invert bone rotations
            if (rootBone != null && rootBone.localScale.y < 0f)
            {
                Vector3 boneScale = rootBone.localScale;
                boneScale.y = Mathf.Abs(boneScale.y);
                rootBone.localScale = boneScale;
            }
        }
    }

    private void FlipTorchLight()
    {
        // Root transform.localScale.x already flips child torchLight cleanly
    }


    public void onRun(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            IsRunning = true;

            // Trigger Plasma Dash when unlocked (Level 4+ tool from SES Teammate #3!)
            if (PlayerTools.HasTool(SESToolType.PlasmaDash) && !isDashing && dashCooldownTimer <= 0f && CanMove && !IsBlockedByUIOrDialogue())
            {
                isDashing = true;
                dashTimer = dashDuration;
                dashCooldownTimer = dashCooldown;
                damageable.TriggerInvincibility();
            }
        }
        else if (context.canceled)
        {
            IsRunning = false;
        }
    }

    public void onJump(InputAction.CallbackContext context)
    {
        if (!context.started || !CanMove) return;

        if (touchingDirections.IsGrounded)
        {
            animator.SetTrigger(AnimationStrings.jumpTrigger);
            rb.velocity = new Vector2(rb.velocity.x, jumpImpulse);
        }
        else if (canDoubleJump && PlayerTools.HasTool(SESToolType.DoubleJumpBoots))
        {
            canDoubleJump = false;
            animator.SetTrigger(AnimationStrings.jumpTrigger);
            rb.velocity = new Vector2(rb.velocity.x, jumpImpulse * 0.95f);
        }
    }

    private void ApplyCrouchCollider(bool crouching)
    {
        if (playerCollider == null) return;

        if (crouching)
        {
            float crouchedHeight = standingColliderSize.y * 0.6f;
            float heightDelta = standingColliderSize.y - crouchedHeight;
            playerCollider.size = new Vector2(standingColliderSize.x, crouchedHeight);
            playerCollider.offset = new Vector2(standingColliderOffset.x, standingColliderOffset.y - heightDelta * 0.5f);
        }
        else
        {
            playerCollider.size = standingColliderSize;
            playerCollider.offset = standingColliderOffset;
        }
    }

    private bool IsBlockedByUIOrDialogue()
    {
        if (PauseMenu.gameIsPaused) return true;
        if (DialogueManager.Instance != null && DialogueManager.Instance.isDialogueActive) return true;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return true;
        return false;
    }

    public void onAttack(InputAction.CallbackContext context)
    {
        if (context.started && !IsBlockedByUIOrDialogue())
        {
            animator.SetTrigger(AnimationStrings.attackTrigger);

            // Subtle once-per-jump mid-air hang for crisp flying attacks against aerial enemies
            if (!touchingDirections.IsGrounded && !hasUsedAirAttackHang && rb != null && !damageable.LockVelocity)
            {
                hasUsedAirAttackHang = true;
                if (rb.velocity.y < 2.2f)
                    rb.velocity = new Vector2(rb.velocity.x, 2.2f);
            }
        }
    }

    public void OnRangedAttack(InputAction.CallbackContext context)
    {
        if (context.started && !IsBlockedByUIOrDialogue())
        {
            animator.SetTrigger(AnimationStrings.rangedAttackTrigger);
        }
    }

    public void onTorchOn(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            if (torchLight != null)
            {
                torchLight.enabled = !torchLight.enabled;
            }

            if (torchAudioSource != null && toggleTorchSound != null)
            {
                torchAudioSource.PlayOneShot(toggleTorchSound);
            }
        }
    }


    void OnCollisionEnter2D(Collision2D coll)
    {
        if (coll.gameObject.tag == "elevator")
        {
            transform.parent = coll.gameObject.transform;
        }
    }

    void OnCollisionExit2D(Collision2D coll)
    {
        if (coll.gameObject.tag == "elevator")
        {
            transform.parent = null;
        }
    }
}
