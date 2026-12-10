using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class CharacterWalkVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodySprite;
    [SerializeField] private SpriteRenderer leftFoot;
    [SerializeField] private SpriteRenderer rightFoot;
    [SerializeField] private Transform walkVisualRoot;
    [SerializeField, Min(0.01f)] private float movementThreshold = 0.15f;
    [SerializeField, Min(0.1f)] private float distancePerCycle = 0.9f;

    private static readonly int Walking = Animator.StringToHash("Walking");
    private static readonly int WalkRate = Animator.StringToHash("WalkRate");
    private const float ReferenceClipDuration = 0.36f;

    private Animator animator;
    private Rigidbody2D body;
    private Vector2 previousPosition;
    private bool bodyRestFlip;
    private bool leftRestFlip;
    private bool rightRestFlip;
    private bool facingLeft;
    private bool walking;
    private float walkRate = 1f;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (walkVisualRoot != null)
            animator = walkVisualRoot.GetComponent<Animator>();

        if (animator == null || animator.runtimeAnimatorController == null ||
            bodySprite == null || leftFoot == null || rightFoot == null)
        {
            Debug.LogError("Assign Walk Visual Root with its Animator Controller and all three sprite renderers.", this);
            enabled = false;
            return;
        }

        bodyRestFlip = bodySprite.flipX;
        leftRestFlip = leftFoot.flipX;
        rightRestFlip = rightFoot.flipX;
    }

    private void OnEnable()
    {
        previousPosition = body.position;
    }

    private void FixedUpdate()
    {
        Vector2 position = body.position;
        Vector2 displacement = position - previousPosition;
        previousPosition = position;
        float distanceSquared = displacement.sqrMagnitude;
        float minimumDistance = movementThreshold * Time.fixedDeltaTime;
        // Ignore discontinuous movement such as initial spawn positioning.
        bool moving = distanceSquared >= minimumDistance * minimumDistance &&
            distanceSquared <= 1.25f * 1.25f;
        if (moving != walking)
        {
            walking = moving;
            animator.SetBool(Walking, walking);
        }

        if (!moving)
            return;

        float speed = Mathf.Sqrt(distanceSquared) / Time.fixedDeltaTime;
        float rate = Mathf.Clamp(speed * ReferenceClipDuration / distancePerCycle, 0.35f, 2.5f);
        if (!Mathf.Approximately(walkRate, rate))
        {
            walkRate = rate;
            animator.SetFloat(WalkRate, walkRate);
        }

        if (Mathf.Abs(displacement.x) >= minimumDistance)
            SetFacing(displacement.x < 0f);
    }

    private void OnDisable()
    {
        if (animator == null || bodySprite == null || leftFoot == null || rightFoot == null)
            return;

        if (walking && animator.isActiveAndEnabled)
            animator.SetBool(Walking, false);

        walking = false;
        SetFacing(false);
    }

    private void SetFacing(bool faceLeft)
    {
        if (faceLeft == facingLeft)
            return;

        facingLeft = faceLeft;
        bodySprite.flipX = bodyRestFlip ^ faceLeft;
        leftFoot.flipX = leftRestFlip ^ faceLeft;
        rightFoot.flipX = rightRestFlip ^ faceLeft;
    }
}
