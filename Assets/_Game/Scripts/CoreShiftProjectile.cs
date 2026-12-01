using UnityEngine;

namespace CoreShift
{
    [DisallowMultipleComponent]
    public sealed class CoreShiftProjectile : MonoBehaviour
    {
        public bool IsActive { get; private set; }
        public bool PendingReturn { get; private set; }
        public int HitActorId { get; private set; }
        public int OriginActorId { get; private set; }
        public CoreShiftTeam TeamAtFire { get; private set; }
        public float Damage { get; private set; }
        public float SplashRadius { get; private set; }
        public float SplashDamageMultiplier { get; private set; }
        public float Speed { get; private set; }
        public double ExpiresAt { get; private set; }
        public long ShotId { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Direction { get; private set; }

        private MeshRenderer meshRenderer;
        private MeshFilter meshFilter;
        private Material playerMaterial;
        private Material enemyMaterial;
        private TrailRenderer trail;
        private Material playerTrailMaterial;
        private Material enemyTrailMaterial;

        public void Initialize(Mesh shape, Material playerTint, Material enemyTint, Material playerTrail, Material enemyTrail)
        {
            meshFilter = gameObject.AddComponent<MeshFilter>();
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = shape;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.sortingOrder = 12;
            playerMaterial = playerTint;
            enemyMaterial = enemyTint;
            playerTrailMaterial = playerTrail;
            enemyTrailMaterial = enemyTrail;
            trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.16f;
            trail.startWidth = 0.14f;
            trail.endWidth = 0.008f;
            trail.minVertexDistance = 0.025f;
            trail.numCapVertices = 2;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.sortingOrder = 8;
            trail.enabled = false;
            gameObject.SetActive(false);
        }

        public void Fire(int originActorId, CoreShiftTeam team, Vector2 position, Vector2 direction, float damage, float speed, double expiresAt, long shotId, float splashRadius = 0f, float splashDamageMultiplier = 0f)
        {
            OriginActorId = originActorId;
            TeamAtFire = team;
            Position = position;
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
            Damage = damage;
            SplashRadius = Mathf.Max(0f, splashRadius);
            SplashDamageMultiplier = Mathf.Max(0f, splashDamageMultiplier);
            Speed = speed;
            ExpiresAt = expiresAt;
            ShotId = shotId;
            HitActorId = 0;
            PendingReturn = false;
            IsActive = true;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg - 90f);
            meshRenderer.sharedMaterial = team == CoreShiftTeam.Player ? playerMaterial : enemyMaterial;
            trail.sharedMaterial = team == CoreShiftTeam.Player ? playerTrailMaterial : enemyTrailMaterial;
            Color trailColor = team == CoreShiftTeam.Player ? new Color(0.28f, 0.94f, 1f, 0.92f) : new Color(1f, 0.22f, 0.58f, 0.9f);
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(trailColor, 0f), new GradientColorKey(trailColor, 1f) },
                new[] { new GradientAlphaKey(trailColor.a, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.Clear();
            trail.enabled = true;
            gameObject.SetActive(true);
        }

        public void SetPosition(Vector2 position)
        {
            Position = position;
            transform.position = position;
        }

        public void MarkForReturn(int hitActorId)
        {
            PendingReturn = true;
            HitActorId = hitActorId;
        }

        public void ReturnToPool()
        {
            IsActive = false;
            PendingReturn = false;
            HitActorId = 0;
            OriginActorId = 0;
            Damage = 0f;
            SplashRadius = 0f;
            SplashDamageMultiplier = 0f;
            Speed = 0f;
            ExpiresAt = 0d;
            ShotId = 0;
            if (trail != null)
            {
                trail.Clear();
                trail.enabled = false;
            }
            gameObject.SetActive(false);
        }
    }
}
