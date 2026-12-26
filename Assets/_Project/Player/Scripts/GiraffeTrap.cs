using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Only in the autumn wood: a giraffe that wants to eat its leaves in peace. Like everybody in these woods it listens:
    // when Pip walks or runs near it, it turns to him, lowers its head and spits something at him.
    // A sneaking Pip is too quiet for it. A red mark over it warns him, so he can run or hop away.
    // Grazing -> Aiming -> Falling -> Resting -> Grazing. A hit makes Pip stumble, and the thump is loud:
    // Hazel and the badger come to look.
    public sealed class GiraffeTrap : MonoBehaviour
    {
        private enum Step { Grazing, Aiming, Falling, Resting }

        private const string SheetName = "giraffe_sheet";
        private const string SnowEnding = "_snow";
        private const string BonkName = "giraffe_bonk";
        private const string PenguinName = "Penguin";
        private const float ChestHeight = 1.2f;
        private const float GiveUp = 1.4f;       // Pip is this much farther away than it can see: it forgets him
        private const float MovingSpeed = 1f;    // squared
        private const float StrollSpeed = 0.45f;
        private const float StrollWidth = 0.9f;  // never farther from its place than this
        private const float BodyWidth = 0.75f;
        private const float DropSize = 0.4f;     // about as big as the acorns Pip collects

        [SerializeField] private PipMotor pip;
        [SerializeField] private NoiseEventChannel onNoise;
        [SerializeField, Tooltip("It hears every step this near, except when Pip sneaks")] private float sight = 4.2f;
        [SerializeField, Tooltip("How long the head goes down before it spits")] private float headDownTime = 0.3f;
        [SerializeField, Tooltip("Time to get out of the way")] private float flyTime = 0.95f;
        [SerializeField, Tooltip("Pip has this long to walk on before it can hear him again")] private float pauseTime = 2.8f;
        [SerializeField] private float hitRadius = 0.7f;
        [SerializeField] private float noiseRadius = 8f;
        [SerializeField, Tooltip("It aims a little ahead of a running Pip")] private float lead = 0.35f;

        [SerializeField, Tooltip("Only in the snow: where the second penguin starts")] private Vector2 secondPenguin = new Vector2(-4f, -4f);

        [Header("Pictures")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField, Tooltip("For the editor; its name also tells if this is the snow level")] private Sprite headUp;
        [SerializeField] private Transform mouth;
        [SerializeField] private SpriteRenderer drop;
        [SerializeField, Tooltip("The red mark over it: it has noticed Pip")] private SpriteRenderer alert;
        [SerializeField] private Sprite puff;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip landClip;

        private GiraffeLook look;
        private AudioClip bonk; // on Pip's head
        private Step step = Step.Grazing;
        private float timer;
        private Vector2 target;
        private Vector2 mouthHome; // where the lowered mouth is when it looks to the left
        private float homeX;
        private float strollTo;
        private float strollAt;    // the next time it walks a few steps
        private bool heardPip;
        private bool hit;

        private bool LooksRight => body.flipX;

        private void Awake()
        {
            if (headUp != null && headUp.name.EndsWith(SnowEnding))
            {
                // No giraffes in the snow: lost little penguins live here, one at this place and one in the middle of the map.
                GameObject penguin = Resources.Load<GameObject>(PenguinName);
                if (penguin != null)
                {
                    Instantiate(penguin, transform.position, Quaternion.identity);
                    Instantiate(penguin, secondPenguin, Quaternion.identity);
                }
                gameObject.SetActive(false);
                return;
            }
            look = new GiraffeLook(Resources.Load<Texture2D>(SheetName));
            bonk = Resources.Load<AudioClip>(BonkName);
            mouthHome = mouth.localPosition;
            drop.transform.localScale = Vector3.one * DropSize;
            homeX = strollTo = transform.position.x;
            strollAt = Time.time + Random.Range(2f, 5f);
        }

        private void OnEnable()
        {
            if (onNoise != null)
                onNoise.Raised += OnNoise;
        }

        private void OnDisable()
        {
            if (onNoise != null)
                onNoise.Raised -= OnNoise;
        }

        private void Start() => Hide();

        // Every step near it is enough. Only sneaking is safe.
        private void OnNoise(NoiseEvent noise)
        {
            if (step == Step.Grazing && !pip.Locked && pip.State != PipState.Sneak && noise.Source == pip.gameObject
                && Vector2.Distance(noise.Position, Chest) <= sight)
                heardPip = true;
        }

        // It does not wait for his next step: a Pip who walks near it is noticed at once.
        private bool NoticesPip => !pip.Locked && pip.State != PipState.Sneak && pip.Velocity.sqrMagnitude > MovingSpeed
            && Vector2.Distance(pip.transform.position, Chest) <= sight;

        private Vector2 Chest => (Vector2)transform.position + Vector2.up * ChestHeight;

        private void Update()
        {
            timer += Time.deltaTime;
            switch (step)
            {
                case Step.Grazing: Graze(); break;
                case Step.Aiming: Aim(); break;
                case Step.Falling: Fall(); break;
                case Step.Resting: Rest(); break;
            }
        }

        private void Graze()
        {
            if (heardPip || NoticesPip)
            {
                Turn(pip.transform.position.x > transform.position.x);
                alert.enabled = true;
                Begin(Step.Aiming);
                return;
            }

            float x = transform.position.x;
            if (Mathf.Abs(strollTo - x) < 0.02f)
            {
                body.sprite = look.Get(GiraffeLook.Clip.Graze, timer);
                if (Time.time >= strollAt)
                    ChooseStroll();
                return;
            }

            if (!IsFree(Mathf.Sign(strollTo - x)))
            {
                strollTo = x; // something stands in the way: eat here
                timer = 0f;
                return;
            }
            transform.position += Vector3.right * (Mathf.MoveTowards(x, strollTo, StrollSpeed * Time.deltaTime) - x);
            body.sprite = look.Get(GiraffeLook.Clip.Walk, timer);
        }

        private void ChooseStroll()
        {
            strollAt = Time.time + Random.Range(5f, 9f);
            strollTo = homeX + Random.Range(-StrollWidth, StrollWidth);
            Turn(strollTo > transform.position.x);
            timer = 0f;
        }

        private bool IsFree(float way)
        {
            Vector2 front = (Vector2)transform.position + new Vector2(way * BodyWidth, 0.35f);
            foreach (Collider2D other in Physics2D.OverlapCircleAll(front, 0.3f))
                if (!other.isTrigger && other.gameObject != gameObject)
                    return false;
            return true;
        }

        private void Aim()
        {
            Turn(pip.transform.position.x > transform.position.x);
            float down = GiraffeLook.Length(GiraffeLook.Clip.HeadDown);
            body.sprite = timer < down ? look.Get(GiraffeLook.Clip.HeadDown, timer) : look.Get(GiraffeLook.Clip.Aim, timer);
            if (timer < headDownTime)
                return;

            if (pip.Locked || Vector2.Distance(pip.transform.position, Chest) > sight + GiveUp)
            {
                hit = false;
                Hide();
                Begin(Step.Resting); // he is gone, back to the leaves
                return;
            }
            target = (Vector2)pip.transform.position + pip.Velocity * lead;
            drop.enabled = true;
            Begin(Step.Falling);
            MoveDrop(0f);
            SnowPuff.Spawn(mouth.position, puff, 6, 1.6f); // the spit itself
        }

        private void Fall()
        {
            body.sprite = look.Get(GiraffeLook.Clip.Spit, timer);
            float t = Mathf.Clamp01(timer / flyTime);
            MoveDrop(t);
            if (t >= 1f)
                Land();
        }

        // After a hit it laughs first. Then the head goes up again and it eats on.
        private void Rest()
        {
            float laugh = hit ? GiraffeLook.Length(GiraffeLook.Clip.Laugh) * 3f : 0f;
            float up = timer - laugh;
            if (up >= 0f && NoticesPip)
                Turn(pip.transform.position.x > transform.position.x); // it keeps an eye on him
            if (up < 0f)
                body.sprite = look.Get(GiraffeLook.Clip.Laugh, timer);
            else if (up < GiraffeLook.Length(GiraffeLook.Clip.HeadDown))
                body.sprite = look.Get(GiraffeLook.Clip.HeadDown, up, true);
            else
                body.sprite = look.Get(GiraffeLook.Clip.Graze, up);
            if (timer >= pauseTime)
                Begin(Step.Grazing);
        }

        private void Begin(Step next)
        {
            step = next;
            timer = 0f;
            heardPip = false;
            strollTo = transform.position.x;
        }

        private void Turn(bool right)
        {
            body.flipX = right;
            mouth.localPosition = new Vector3(right ? -mouthHome.x : mouthHome.x, mouthHome.y, 0f);
        }

        private void MoveDrop(float t)
        {
            Vector2 way = Vector2.Lerp(mouth.position, target, t);
            way.y += Mathf.Sin(t * Mathf.PI) * 1.1f; // a small arc out of the mouth
            drop.transform.SetPositionAndRotation(way, Quaternion.Euler(0f, 0f, (LooksRight ? -400f : 400f) * t));
        }

        private void Land()
        {
            Hide();
            SnowPuff.Spawn(target, puff, 9, 2.4f);
            if (onNoise != null)
                onNoise.Raise(new NoiseEvent(target, noiseRadius, NoiseKind.AcornLand, gameObject));

            Vector2 paws = pip.transform.position;
            hit = !pip.IsAirborne && !pip.Locked && Vector2.Distance(paws, target) <= hitRadius;
            AudioClip sound = hit && bonk != null ? bonk : landClip;
            if (audioSource != null && sound != null)
                audioSource.PlayOneShot(sound);
            if (hit)
                pip.Bump(-pip.Facing * 4f, target, pip.Data.hardHitSpeed);
            Begin(Step.Resting);
        }

        private void Hide()
        {
            drop.enabled = false;
            alert.enabled = false;
        }
    }
}
