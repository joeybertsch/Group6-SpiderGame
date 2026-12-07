using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class NewSpiderController : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float rotationSpeed = 720f;
    public float jumpHeight = 1.5f;
    public float gravity = -20f;
    //public float modelWidth = 1.8f;
    public float modelYaw = 0f;
    public Animator animator;
    //private CharacterController controller;
    private Transform cameraTransform;
    private float verticalVelocity;
    private bool dead, attacking, attackEntered;

    public bool cueAnimWalking;
    public bool cueAnimEndWalking;
    public bool cueAnimJumping;
    public bool cueAnimAttacking;
    public bool cueAnimDying;

    void Start()
    {
        cueAnimWalking = false;
        cueAnimEndWalking = false;
        cueAnimJumping = false;
        cueAnimAttacking = false;
        cueAnimDying = false;

        //controller = GetComponent<CharacterController>();

        if (!animator) {
            animator = GetComponentInChildren<Animator>();
        }

        if (Camera.main) {
            cameraTransform = Camera.main.transform;
        }

        if (!animator || !animator.runtimeAnimatorController)
        {
            Debug.LogError("Spider Animator or controller is missing.", this);
            enabled = false;
            return;
        }

        animator.applyRootMotion = false;
        Transform visual = animator.transform;

        if (visual != transform)
        {
            visual.localRotation = Quaternion.Euler(0, modelYaw, 0);
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;

                foreach (Renderer r in renderers) {
                    bounds.Encapsulate(r.bounds);
                }

                float width = Mathf.Max(bounds.size.x, bounds.size.z);

                //if (width > 0.001f) {
                //    visual.localScale *= modelWidth / width;
                //}

                bounds = renderers[0].bounds;

                foreach (Renderer r in renderers) {
                    bounds.Encapsulate(r.bounds);
                }

                visual.position += Vector3.up * (transform.position.y - bounds.min.y);
            }
        }
    }

    void Update()
    {
        Vector2 input = Vector2.zero;
        bool jump = false;
        bool attack = false;
        bool die = false;

        if (cueAnimWalking)
        {
            input = new Vector2(0, 1);
        }

        if (cueAnimEndWalking)
        {
            input = new Vector2(0, 0);
            cueAnimWalking = false;
            cueAnimEndWalking = false;
        }

        if (cueAnimJumping && !attacking)
        {
            jump = true;
            cueAnimJumping = false;
        }

        if (cueAnimAttacking)
        {
            attack = true;
            cueAnimAttacking = false;
        }

        if (cueAnimDying)
        {
            die = true;
            cueAnimDying = false;
        }

#if ENABLE_INPUT_SYSTEM

        //var keys = Keyboard.current;

        //if (keys != null)
        //{
        //    input.x = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
        //    input.y = (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0);
        //    jump = keys.spaceKey.wasPressedThisFrame;
        //    die = keys.kKey.wasPressedThisFrame;
        //}

        //attack = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER

        //input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        //jump = Input.GetKeyDown(KeyCode.Space);
        //attack = Input.GetMouseButtonDown(0);
        //die = Input.GetKeyDown(KeyCode.K);
        //For just testing purposes, "K" plays the death animation and left mouse click plays the attack animation

#endif
        
        if (die) {
            Die();
        }

        //bool grounded = controller.isGrounded;
        bool grounded = true;

        if (grounded && verticalVelocity < 0) {
            verticalVelocity = -2f;
        }

        bool inAttack = animator.GetCurrentAnimatorStateInfo(0).IsName("Attack") || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName("Attack"));

        if (attacking && inAttack) {
            attackEntered = true;
        }

        if (attacking && attackEntered && !inAttack) {
            attacking = false;
        }

        bool inJump = animator.GetCurrentAnimatorStateInfo(0).IsName("Jump") || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName("Jump"));

        if (animator.GetCurrentAnimatorStateInfo(0).IsName("Jump") && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 0.8f)
        {
            inJump = false;
        }

        if (inJump)
        {
            grounded = false;
        }

        if (!dead && !attacking && grounded && !inJump && attack)
        {
            attacking = true;
            attackEntered = false;
            animator.SetTrigger("Attack");
        }

        Vector3 forward = cameraTransform ? cameraTransform.forward : Vector3.forward;
        forward.y = 0;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 direction = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1);

        if (dead || attacking) {
            direction = Vector3.zero;
        }

        if (direction.sqrMagnitude > 0.01f){
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
        }

        if (!dead && !attacking && grounded && !inJump && jump)
        {
            //verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            animator.SetTrigger("Jump");
        }

        //verticalVelocity += gravity * Time.deltaTime;
        //CollisionFlags flags = controller.Move((direction * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);

        //if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0) {
        //    verticalVelocity = 0;
        //}

        animator.SetFloat("Speed", direction.magnitude);
        //animator.SetBool("IsGrounded", controller.isGrounded && verticalVelocity <= 0);
        animator.SetBool("IsGrounded", grounded);
    }

    public void Die()
    {
        if (dead) {
            return;
        }
        
        dead = true;
        animator.ResetTrigger("Jump");
        animator.ResetTrigger("Attack");
        animator.SetTrigger("Die");
    }
}
