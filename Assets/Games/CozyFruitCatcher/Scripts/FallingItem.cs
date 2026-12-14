using UnityEngine;

namespace Multiverse.Games.CozyFruitCatcher
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public sealed class FallingItem : MonoBehaviour
    {
        internal enum Kind { Apple, Orange, Grapes, StarFruit, Bomb }

        private Rigidbody2D body;
        private SpriteRenderer art;
        private FruitCatcherManager owner;
        private float previousY, previousX, spawnX, age, amplitude;

        internal Kind Type { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            art = GetComponent<SpriteRenderer>();
        }

        internal void Launch(FruitCatcherManager manager, Kind type, Sprite sprite, Vector2 position,
            float gravity, float starAmplitude)
        {
            owner = manager;
            Type = type;
            spawnX = previousX = position.x;
            previousY = position.y;
            age = 0f;
            amplitude = starAmplitude;
            gameObject.SetActive(true);
            transform.position = position;
            body.position = position;
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.gravityScale = gravity;
            art.sprite = sprite;
        }

        private void FixedUpdate()
        {
            previousX = body.position.x;
            previousY = body.position.y;
            if (Type != Kind.StarFruit) return;

            float dt = Time.fixedDeltaTime;
            age += dt;
            float nextX = spawnX + Mathf.Sin(age * 5.1f) * amplitude;
            body.velocity = new Vector2((nextX - body.position.x) / dt, body.velocity.y);
        }

        private void OnTriggerEnter2D(Collider2D other) => CheckTrigger(other);
        private void OnTriggerStay2D(Collider2D other) => CheckTrigger(other);

        private void CheckTrigger(Collider2D other)
        {
            if (!isActiveAndEnabled || owner == null || !owner.IsPlaying) return;
            if (other == owner.MissZone)
            {
                owner.Resolve(this, false);
                return;
            }
            if (other != owner.Mouth || body.velocity.y >= 0f) return;

            Bounds mouth = other.bounds;
            float y = body.position.y;
            if (previousY <= mouth.center.y || y > mouth.center.y) return;

            // Evaluate the fruit's X exactly where its center crossed the mouth height.
            float crossing = (previousY - mouth.center.y) / (previousY - y);
            float x = Mathf.Lerp(previousX, body.position.x, crossing);
            if (x >= mouth.min.x && x <= mouth.max.x) owner.Resolve(this, true);
        }
    }
}

