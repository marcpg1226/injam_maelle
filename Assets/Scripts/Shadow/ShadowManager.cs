using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class ShadowManager : MonoBehaviour
{
    private struct Snapshot
    {
        public Vector2 position;
        public bool flipX;
        public float time;
        public float velocityY;
    }

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
    private static readonly int SpawnHash = Animator.StringToHash("Spawn");
    private Vector2 prevFramePos;

    [Header("Referencias")]
    public Transform target;
    public SpriteRenderer targetSprite;
    [SerializeField] private ShadowBubble bubble;

    [Header("Ajustes")]
    [SerializeField] private float delaySeconds = 3f;     // only used for the first appearance
    [SerializeField] private float shadowSpeed = 6f;      // keep >= player speed or it never catches up
    [SerializeField] private float minRecordDistance = 0.02f;

    [Header("Spawn")]
    [SerializeField] private float spawnDuration = 1f;

    private readonly Queue<Snapshot> buffer = new Queue<Snapshot>();
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;
    private Collider2D[] cols;
    private bool appeared;
    private bool spawning;
    private bool facingFlipX;
    private float spawnEndTime;
    private bool hasLastRecorded;
    private Vector2 lastRecorded;
    public AudioClip DeatchAudio;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        cols = GetComponentsInChildren<Collider2D>(true);
        SetCollidersEnabled(false);

        sr.enabled = false;

    }

    private void SetCollidersEnabled(bool on)
    {
        foreach (Collider2D c in cols)
            if (c != null) c.enabled = on;
    }

    private void BeginSpawn()
    {
        spawning = true;
        spawnEndTime = Time.time + spawnDuration;
        if (anim != null) anim.SetTrigger(SpawnHash);
    }

    void FixedUpdate()
    {
        Record();

        // Spawn animation: stay put and harmless
        if (spawning)
        {
            if (Time.time < spawnEndTime) return;
            spawning = false;
            SetCollidersEnabled(true);
        }

        // First appearance: wait until the oldest snapshot is delaySeconds old
        if (!appeared)
        {
            if (buffer.Count == 0) return;
            if (Time.fixedTime - buffer.Peek().time < delaySeconds) return;

            Snapshot first = buffer.Dequeue();
            appeared = true;
            facingFlipX = first.flipX;
            rb.position = first.position;
            transform.position = first.position;
            sr.enabled = true;
            BeginSpawn();
            return;
        }

        Vector2 startPos = rb.position;
        Vector2 newPos = FollowPath(startPos);

        rb.MovePosition(newPos);
        UpdateAnimator((newPos - startPos) / Time.fixedDeltaTime);
    }
    private void LateUpdate()
    {
        if (sr.enabled) sr.flipX = facingFlipX;
    }

    // Only stores a waypoint when the player has actually moved,
    // so standing still doesn't fill the queue with duplicates
    private void Record()
    {
        Vector2 p = target.position;
        bool playerFlipped = targetSprite.flipX ^ (targetSprite.transform.lossyScale.x < 0f);

        // vertical speed measured frame to frame, not between stored waypoints
        float velocityY = Mathf.Abs(p.y - prevFramePos.y) / Time.fixedDeltaTime;
        prevFramePos = p;

        if (hasLastRecorded && (p - lastRecorded).sqrMagnitude < minRecordDistance * minRecordDistance)
            return;

        hasLastRecorded = true;
        lastRecorded = p;
        buffer.Enqueue(new Snapshot
        {
            position = p,
            flipX = playerFlipped,
            time = Time.fixedTime,
            velocityY = velocityY
        });
    }

    // X advances at shadowSpeed, Y at the speed the player had, so gravity is preserved
    private Vector2 FollowPath(Vector2 pos)
    {
        float timeLeft = Time.fixedDeltaTime;

        while (timeLeft > 0f && buffer.Count > 0)
        {
            Snapshot s = buffer.Peek();
            float dx = Mathf.Abs(s.position.x - pos.x);
            float dy = Mathf.Abs(s.position.y - pos.y);

            float timeX = dx / shadowSpeed;
            float timeY = s.velocityY > 0.01f ? dy / s.velocityY : 0f;
            float need = Mathf.Max(timeX, timeY);

            if (need <= timeLeft)
            {
                pos = s.position;
                timeLeft -= need;
                facingFlipX = s.flipX;
                buffer.Dequeue();
            }
            else
            {
                pos = Vector2.Lerp(pos, s.position, timeLeft / need);
                timeLeft = 0f;
            }
        }
        return pos;
    }

    private void UpdateAnimator(Vector2 velocity)
    {
        if (anim == null) return;
        anim.SetFloat(SpeedHash, Mathf.Abs(velocity.x));
        anim.SetFloat(VerticalSpeedHash, velocity.y);
    }

    void OnTriggerEnter2D(Collider2D other) => TryKill(other);
    void OnTriggerStay2D(Collider2D other) => TryKill(other);

    private void TryKill(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (!sr.enabled || spawning) return;

        AudioManager.Instance.PlaySFX(DeatchAudio, 1, true);
        GameManager.Instance.RestartLevel();
    }
}