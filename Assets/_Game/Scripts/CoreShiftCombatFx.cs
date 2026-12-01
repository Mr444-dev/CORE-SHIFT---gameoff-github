using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.UI;
using TMPro;

namespace CoreShift
{
    [DisallowMultipleComponent]
    public sealed class CoreShiftCombatFx : MonoBehaviour
    {
        private const int SparkPoolSize = 96;
        private const int RingPoolSize = 10;
        private const int RingSegments = 36;
        private const int TransferSegments = 24;
        private const int MotionTrailSlots = 64;

        [SerializeField, Range(64, 768)] private int particleCapacity = 384;
        [SerializeField, Min(0.03f)] private float motionTrailInterval = 0.11f;
        [SerializeField, Min(0.01f)] private float particleSize = 0.08f;

        private sealed class Spark
        {
            public LineRenderer Line;
            public Vector3 Origin;
            public Vector3 Velocity;
            public float Length;
            public float Age;
            public float Lifetime;
            public Color Color;
            public bool Active;
        }

        private sealed class PulseRing
        {
            public LineRenderer Line;
            public Vector3 Center;
            public float Age;
            public float Duration;
            public float MaximumRadius;
            public float Width;
            public Color Color;
            public bool Active;
        }

        private sealed class FloatingCallout
        {
            public TextMeshProUGUI Text;
            public Vector2 WorldPosition;
            public float Age;
            public float Lifetime;
            public Color Color;
            public bool Active;
        }

        private readonly Spark[] sparks = new Spark[SparkPoolSize];
        private readonly PulseRing[] rings = new PulseRing[RingPoolSize];
        private readonly FloatingCallout[] callouts = new FloatingCallout[12];
        private LineRenderer transferRibbon;
        private Vector2 transferFrom;
        private Vector2 transferTo;
        private float transferAge;
        private float transferDuration;
        private bool transferActive;
        private Camera targetCamera;
        private CinemachineImpulseSource cameraImpulseSource;
        private Vector3 cameraHome;
        private float cameraImpulse;
        private float cameraImpulseDuration;
        private float cameraImpulseAge;
        private bool reducedEffects;
        private ParticleSystem combatParticles;
        private Material combatParticleMaterial;
        private Canvas calloutCanvas;
        private RectTransform calloutCanvasRect;
        private readonly float[] nextMotionTrailAt = new float[MotionTrailSlots];

        public void Initialize(Transform parent, Camera camera, Material cyan, Material magenta, Material gold, CinemachineImpulseSource impulseSource = null)
        {
            cyanMaterial = cyan;
            magentaMaterial = magenta;
            goldMaterial = gold;
            targetCamera = camera;
            cameraImpulseSource = impulseSource;
            if (targetCamera != null)
                cameraHome = targetCamera.transform.position;

            CreateCombatParticleSystem(parent);
            CreateCalloutPool(parent);

            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = new Spark
                {
                    Line = CreateLine(parent, "Combat Spark " + i.ToString("00"), cyan, 2, false)
                };
            }

            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = new PulseRing
                {
                    Line = CreateLine(parent, "Combat Pulse " + i.ToString("00"), i % 2 == 0 ? cyan : magenta, RingSegments + 1, true)
                };
            }

            transferRibbon = CreateLine(parent, "CORE SHIFT Transfer Ribbon", cyan, TransferSegments, false);
            transferRibbon.sortingOrder = 25;
            transferRibbon.startWidth = 0.13f;
            transferRibbon.endWidth = 0.018f;
        }

        public void SetReducedEffects(bool value)
        {
            reducedEffects = value;
        }

        public void Muzzle(Vector2 position, Vector2 direction, CoreShiftTeam team, RobotBodyType bodyType, Material material, bool overdrive = false)
        {
            Vector2 aim = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
            int count = (bodyType == RobotBodyType.Heavy ? 6 : 3) + (overdrive ? 5 : 0);
            Color color = overdrive
                ? new Color(1f, 0.78f, 0.28f)
                : team == CoreShiftTeam.Player ? new Color(0.35f, 0.96f, 1f) : new Color(1f, 0.28f, 0.68f);
            Vector2 muzzlePosition = position + aim * 0.24f;
            EmitBurst(muzzlePosition, color, material, count, overdrive ? 2f : 1.4f, 0.11f, 0.28f);
            EmitParticles(muzzlePosition, color, (bodyType == RobotBodyType.Heavy ? 8 : 5) + (overdrive ? 8 : 0), overdrive ? 2.4f : 1.8f, particleSize, 0.22f);
        }

        public void Impact(Vector2 position, CoreShiftTeam targetTeam, bool strong)
        {
            Color color = targetTeam == CoreShiftTeam.Player ? new Color(1f, 0.25f, 0.55f) : new Color(0.25f, 0.92f, 1f);
            Material material = targetTeam == CoreShiftTeam.Player ? FindMaterial(false) : FindMaterial(true);
            int sparksToEmit = reducedEffects ? 4 : strong ? 12 : 8;
            EmitBurst(position, color, material, sparksToEmit, strong ? 3.2f : 2.3f, 0.18f, strong ? 0.34f : 0.26f);
            EmitParticles(position, color, reducedEffects ? 4 : strong ? 14 : 9, strong ? 3.1f : 2.25f, particleSize * 1.2f, strong ? 0.42f : 0.31f);
            EmitRing(position, color, material, strong ? 0.38f : 0.27f, strong ? 1.25f : 0.82f, strong ? 0.075f : 0.052f);
            if (targetTeam == CoreShiftTeam.Player)
                KickCamera(strong ? 0.13f : 0.085f, 0.18f);
        }

        public void BlastImpact(Vector2 position, float radius, CoreShiftTeam sourceTeam)
        {
            Color color = sourceTeam == CoreShiftTeam.Player
                ? new Color(1f, 0.78f, 0.28f, 0.92f)
                : new Color(1f, 0.22f, 0.58f, 0.9f);
            Material material = sourceTeam == CoreShiftTeam.Player ? goldMaterial : magentaMaterial;
            EmitBurst(position, color, material, reducedEffects ? 4 : 9, 2.8f, 0.2f, 0.28f);
            EmitParticles(position, color, reducedEffects ? 4 : 11, 2.5f, particleSize * 1.25f, 0.34f);
            EmitRing(position, color, material, 0.24f, Mathf.Max(0.55f, radius), 0.065f);
        }

        public void Shift(Vector2 position)
        {
            Shift(position, position);
        }

        public void Shift(Vector2 from, Vector2 to)
        {
            Color color = new Color(0.28f, 0.94f, 1f);
            Material material = FindMaterial(true);
            EmitBurst(to, color, material, reducedEffects ? 8 : 20, 3.6f, 0.24f, 0.48f);
            EmitParticles(to, color, reducedEffects ? 8 : 22, 3.4f, particleSize * 1.25f, 0.48f);
            EmitRing(to, color, material, 0.42f, reducedEffects ? 1.0f : 1.8f, 0.08f);
            if ((to - from).sqrMagnitude > 0.16f)
            {
                Color sourceColor = new Color(1f, 0.26f, 0.62f);
                EmitBurst(from, sourceColor, FindMaterial(false), reducedEffects ? 4 : 9, 2.4f, 0.18f, 0.3f);
                EmitParticles(from, sourceColor, reducedEffects ? 4 : 10, 2.5f, particleSize, 0.32f);
                EmitRing(from, sourceColor, FindMaterial(false), 0.28f, reducedEffects ? 0.55f : 0.78f, 0.045f);
                transferFrom = from;
                transferTo = to;
                transferAge = 0f;
                transferDuration = reducedEffects ? 0.24f : 0.36f;
                transferActive = true;
                transferRibbon.sharedMaterial = material;
                transferRibbon.enabled = true;
            }
            KickCamera(reducedEffects ? 0.035f : 0.08f, 0.22f);
        }

        public void Spawn(Vector2 position, CoreShiftTeam team = CoreShiftTeam.Enemy)
        {
            bool player = team == CoreShiftTeam.Player;
            Color color = player ? new Color(0.28f, 0.94f, 1f) : new Color(1f, 0.72f, 0.28f);
            Material material = player ? FindMaterial(true) : goldMaterial;
            EmitBurst(position, color, material, reducedEffects ? 4 : player ? 12 : 9, player ? 2.3f : 1.9f, 0.2f, 0.36f);
            EmitParticles(position, color, reducedEffects ? 4 : player ? 12 : 10, player ? 2.4f : 2f, particleSize * 1.1f, 0.38f);
            EmitRing(position, color, material, 0.42f, player ? 1.05f : 0.9f, 0.055f);
        }

        public void DestroyActor(Vector2 position, CoreShiftTeam team)
        {
            Color color = team == CoreShiftTeam.Player ? new Color(0.3f, 0.92f, 1f) : new Color(1f, 0.28f, 0.65f);
            Material material = team == CoreShiftTeam.Player ? FindMaterial(true) : FindMaterial(false);
            EmitBurst(position, color, material, reducedEffects ? 8 : 22, 4.1f, 0.28f, 0.5f);
            EmitParticles(position, color, reducedEffects ? 8 : 24, 4f, particleSize * 1.35f, 0.52f);
            EmitRing(position, color, material, 0.52f, reducedEffects ? 0.9f : 1.65f, 0.085f);
            KickCamera(reducedEffects ? 0.04f : 0.1f, 0.2f);
        }

        public void MovementTrail(int actorId, Vector2 position, Vector2 movement, CoreShiftTeam team, RobotBodyType bodyType)
        {
            if (combatParticles == null || movement.sqrMagnitude < 0.001f)
                return;

            int slot = actorId & (MotionTrailSlots - 1);
            float now = Time.time;
            if (now < nextMotionTrailAt[slot])
                return;

            nextMotionTrailAt[slot] = now + motionTrailInterval;
            Vector2 direction = movement.normalized;
            Vector2 exhaustPosition = position - direction * (bodyType == RobotBodyType.Heavy ? 0.58f : 0.42f);
            Color color = team == CoreShiftTeam.Player
                ? new Color(0.28f, 0.94f, 1f, 0.9f)
                : bodyType == RobotBodyType.Heavy
                    ? new Color(1f, 0.68f, 0.25f, 0.9f)
                    : new Color(1f, 0.24f, 0.62f, 0.9f);
            int count = reducedEffects ? 1 : bodyType == RobotBodyType.Heavy ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                Vector2 jitter = Random.insideUnitCircle * 0.11f;
                Vector2 exhaust = -direction * Random.Range(0.65f, 1.35f) + jitter;
                EmitParticle(exhaustPosition + jitter, exhaust, color, particleSize * (bodyType == RobotBodyType.Heavy ? 1.2f : 0.85f), 0.2f);
            }
        }

        public void ShowCallout(Vector2 position, string message, Color color, float lifetime = 1.15f)
        {
            if (string.IsNullOrEmpty(message) || targetCamera == null || calloutCanvas == null)
                return;

            FloatingCallout callout = null;
            for (int i = 0; i < callouts.Length; i++)
            {
                if (callouts[i] != null && !callouts[i].Active)
                {
                    callout = callouts[i];
                    break;
                }
            }

            if (callout == null)
            {
                float oldestProgress = -1f;
                for (int i = 0; i < callouts.Length; i++)
                {
                    if (callouts[i] == null)
                        continue;

                    float progress = callouts[i].Age / Mathf.Max(0.01f, callouts[i].Lifetime);
                    if (progress <= oldestProgress)
                        continue;

                    oldestProgress = progress;
                    callout = callouts[i];
                }
            }

            if (callout == null || callout.Text == null)
                return;

            callout.WorldPosition = position;
            callout.Age = 0f;
            callout.Lifetime = Mathf.Max(0.25f, lifetime);
            callout.Color = color;
            callout.Active = true;
            callout.Text.text = message;
            callout.Text.color = color;
            callout.Text.gameObject.SetActive(true);
        }

        private void CreateCalloutPool(Transform parent)
        {
            GameObject canvasObject = new GameObject("Combat Callouts Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(parent, false);
            calloutCanvas = canvasObject.GetComponent<Canvas>();
            calloutCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            calloutCanvas.overrideSorting = true;
            calloutCanvas.sortingOrder = 500;
            calloutCanvasRect = canvasObject.GetComponent<RectTransform>();

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            for (int i = 0; i < callouts.Length; i++)
            {
                GameObject textObject = new GameObject("Combat Callout " + (i + 1).ToString("00"), typeof(RectTransform));
                textObject.transform.SetParent(canvasObject.transform, false);
                RectTransform rect = textObject.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(680f, 112f);

                TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
                if (TMP_Settings.defaultFontAsset != null)
                    text.font = TMP_Settings.defaultFontAsset;
                if (text.font == null)
                    text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                text.fontSize = 42f;
                text.fontStyle = FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.characterSpacing = 1.2f;
                text.outlineWidth = 0.22f;
                text.outlineColor = new Color(0.015f, 0.025f, 0.04f, 1f);
                text.raycastTarget = false;
                textObject.SetActive(false);

                callouts[i] = new FloatingCallout { Text = text };
            }
        }

        private Material cyanMaterial;
        private Material magentaMaterial;
        private Material goldMaterial;

        private void Awake()
        {
            // Materials are assigned by Initialize after the runtime pools are created.
        }

        private void OnDestroy()
        {
            if (combatParticleMaterial != null)
                Destroy(combatParticleMaterial);
        }

        private Material FindMaterial(bool cyan)
        {
            return cyan ? cyanMaterial : magentaMaterial;
        }

        private void CreateCombatParticleSystem(Transform parent)
        {
            GameObject particleObject = new GameObject("Combat Particle System");
            particleObject.transform.SetParent(parent, false);
            combatParticles = particleObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = combatParticles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Clamp(particleCapacity, 64, 768);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.52f);
            main.startSpeed = 0f;
            main.startSize = particleSize;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = combatParticles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = combatParticles.shape;
            shape.enabled = false;

            Gradient fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = combatParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.55f),
                new Keyframe(0.18f, 1f),
                new Keyframe(1f, 0f));
            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = combatParticles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            ParticleSystemRenderer particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.sortingOrder = 19;
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null)
                particleShader = Shader.Find("Sprites/Default");
            if (particleShader != null)
            {
                combatParticleMaterial = new Material(particleShader)
                {
                    name = "CORE SHIFT Runtime Particles"
                };
                particleRenderer.sharedMaterial = combatParticleMaterial;
            }
            else
            {
                particleRenderer.enabled = false;
            }

            combatParticles.Play(true);
        }

        private void EmitParticles(Vector2 position, Color color, int requestedCount, float speed, float size, float lifetime)
        {
            if (combatParticles == null)
                return;

            int count = reducedEffects ? Mathf.Max(2, requestedCount / 2) : requestedCount;
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                EmitParticle(
                    position,
                    direction * Random.Range(speed * 0.55f, speed),
                    color,
                    Random.Range(size * 0.7f, size * 1.25f),
                    Random.Range(lifetime * 0.72f, lifetime));
            }
        }

        private void EmitParticle(Vector2 position, Vector2 velocity, Color color, float size, float lifetime)
        {
            if (combatParticles == null)
                return;

            ParticleSystem.EmitParams particle = new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, -0.095f),
                velocity = new Vector3(velocity.x, velocity.y, 0f),
                startColor = color,
                startSize = size,
                startLifetime = lifetime
            };
            combatParticles.Emit(particle, 1);
        }

        private void LateUpdate()
        {
            float delta = Time.deltaTime;
            for (int i = 0; i < sparks.Length; i++)
            {
                Spark spark = sparks[i];
                if (spark == null || !spark.Active)
                    continue;

                spark.Age += delta;
                float t = Mathf.Clamp01(spark.Age / spark.Lifetime);
                Vector3 head = spark.Origin + spark.Velocity * spark.Age;
                Vector3 tail = head - spark.Velocity.normalized * spark.Length * (1f - t * 0.65f);
                spark.Line.SetPosition(0, new Vector3(tail.x, tail.y, -0.11f));
                spark.Line.SetPosition(1, new Vector3(head.x, head.y, -0.11f));
                Color tint = spark.Color;
                tint.a = 1f - t;
                spark.Line.startColor = tint;
                spark.Line.endColor = tint;
                spark.Line.startWidth = Mathf.Lerp(0.016f, 0.004f, t);
                spark.Line.endWidth = 0.004f;

                if (t >= 1f)
                {
                    spark.Active = false;
                    spark.Line.enabled = false;
                }
            }

            for (int i = 0; i < rings.Length; i++)
            {
                PulseRing ring = rings[i];
                if (ring == null || !ring.Active)
                    continue;

                ring.Age += delta;
                float t = Mathf.Clamp01(ring.Age / ring.Duration);
                float eased = 1f - (1f - t) * (1f - t);
                float radius = Mathf.Lerp(0.12f, ring.MaximumRadius, eased);
                Color tint = ring.Color;
                tint.a = (1f - t) * 0.9f;
                ring.Line.startColor = tint;
                ring.Line.endColor = tint;
                ring.Line.startWidth = Mathf.Lerp(ring.Width, 0.008f, t);
                ring.Line.endWidth = ring.Line.startWidth;

                for (int point = 0; point <= RingSegments; point++)
                {
                    float angle = point * Mathf.PI * 2f / RingSegments;
                    ring.Line.SetPosition(point, new Vector3(
                        ring.Center.x + Mathf.Cos(angle) * radius,
                        ring.Center.y + Mathf.Sin(angle) * radius,
                        -0.105f));
                }

                if (t >= 1f)
                {
                    ring.Active = false;
                    ring.Line.enabled = false;
                }
            }

            UpdateTransferRibbon(delta);
            UpdateCameraImpulse();
            UpdateFloatingCallouts(Time.unscaledDeltaTime);
        }

        private void UpdateFloatingCallouts(float delta)
        {
            if (calloutCanvasRect == null || targetCamera == null)
                return;

            for (int i = 0; i < callouts.Length; i++)
            {
                FloatingCallout callout = callouts[i];
                if (callout == null || !callout.Active)
                    continue;

                callout.Age += delta;
                if (callout.Age >= callout.Lifetime)
                {
                    callout.Active = false;
                    callout.Text.gameObject.SetActive(false);
                    continue;
                }

                float t = Mathf.Clamp01(callout.Age / callout.Lifetime);
                Vector3 worldPosition = callout.WorldPosition + Vector2.up * (1.05f + 0.72f * t);
                Vector3 screenPosition = targetCamera.WorldToScreenPoint(worldPosition);
                if (screenPosition.z <= 0f)
                {
                    callout.Text.gameObject.SetActive(false);
                    continue;
                }

                if (!callout.Text.gameObject.activeSelf)
                    callout.Text.gameObject.SetActive(true);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        calloutCanvasRect, screenPosition, null, out Vector2 localPosition))
                    callout.Text.rectTransform.anchoredPosition = localPosition;

                Color tint = callout.Color;
                float fadeIn = Mathf.Clamp01(callout.Age / 0.07f);
                float fadeOut = Mathf.Clamp01((callout.Lifetime - callout.Age) / 0.24f);
                tint.a *= Mathf.Min(fadeIn, fadeOut);
                callout.Text.color = tint;
                float scale = Mathf.Lerp(0.82f, 1f, Mathf.Clamp01(callout.Age / 0.14f));
                callout.Text.rectTransform.localScale = Vector3.one * scale;
            }
        }

        private void UpdateTransferRibbon(float delta)
        {
            if (!transferActive || transferRibbon == null)
                return;

            transferAge += delta;
            float t = Mathf.Clamp01(transferAge / Mathf.Max(0.01f, transferDuration));
            float head = Mathf.Clamp01(t * 1.24f);
            float tail = Mathf.Max(0f, head - 0.34f);
            Vector2 direction = transferTo - transferFrom;
            Vector2 normal = direction.sqrMagnitude > 0.001f
                ? new Vector2(-direction.normalized.y, direction.normalized.x)
                : Vector2.up;
            int pointCount = transferRibbon.positionCount;
            float widthScale = reducedEffects ? 0.68f : 1f;
            for (int i = 0; i < pointCount; i++)
            {
                float segment = pointCount <= 1 ? 0f : i / (float)(pointCount - 1);
                float along = Mathf.Lerp(tail, head, segment);
                Vector2 center = Vector2.Lerp(transferFrom, transferTo, along);
                float envelope = Mathf.Sin(along * Mathf.PI);
                float wave = Mathf.Sin(along * 9f - t * 9f) * 0.2f * envelope;
                Vector2 point = center + normal * wave;
                transferRibbon.SetPosition(i, new Vector3(point.x, point.y, -0.085f));
            }

            Color tint = new Color(0.34f, 0.95f, 1f, 1f - t);
            transferRibbon.startColor = tint;
            transferRibbon.endColor = new Color(1f, 0.3f, 0.72f, (1f - t) * 0.22f);
            transferRibbon.startWidth = Mathf.Lerp(0.13f, 0.045f, t) * widthScale;
            transferRibbon.endWidth = 0.018f * widthScale;
            if (t >= 1f)
            {
                transferActive = false;
                transferRibbon.enabled = false;
            }
        }

        private void UpdateCameraImpulse()
        {
            if (targetCamera == null || cameraImpulseSource != null)
                return;

            if (cameraImpulseAge >= cameraImpulseDuration || cameraImpulseDuration <= 0f)
            {
                targetCamera.transform.position = cameraHome;
                return;
            }

            cameraImpulseAge += Time.unscaledDeltaTime;
            float remaining = 1f - Mathf.Clamp01(cameraImpulseAge / cameraImpulseDuration);
            float amplitude = cameraImpulse * remaining;
            float time = Time.unscaledTime;
            Vector3 offset = new Vector3(Mathf.Sin(time * 73f), Mathf.Sin(time * 97f + 1.7f), 0f) * amplitude;
            targetCamera.transform.position = cameraHome + offset;
        }

        private void KickCamera(float strength, float duration)
        {
            if (reducedEffects)
                strength *= 0.35f;

            if (cameraImpulseSource != null)
            {
                Vector2 direction = Random.insideUnitCircle;
                if (direction.sqrMagnitude < 0.001f)
                    direction = Vector2.up;
                direction.Normalize();
                cameraImpulseSource.GenerateImpulseWithVelocity(new Vector3(direction.x, direction.y, 0f) * strength);
                return;
            }

            cameraImpulse = Mathf.Max(cameraImpulse, strength);
            cameraImpulseDuration = Mathf.Max(cameraImpulseDuration, duration);
            cameraImpulseAge = 0f;
        }

        private void EmitBurst(Vector2 position, Color color, Material material, int count, float speed, float lifetime, float length)
        {
            if (reducedEffects)
                count = Mathf.Max(2, count / 2);

            for (int i = 0; i < count; i++)
            {
                Spark spark = FindFreeSpark();
                if (spark == null)
                    return;

                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                spark.Origin = new Vector3(position.x, position.y, -0.11f);
                spark.Velocity = new Vector3(direction.x, direction.y, 0f) * Random.Range(speed * 0.55f, speed);
                spark.Length = Random.Range(length * 0.6f, length);
                spark.Age = 0f;
                spark.Lifetime = Random.Range(lifetime * 0.7f, lifetime);
                spark.Color = color;
                spark.Line.sharedMaterial = material;
                spark.Line.startWidth = 0.02f;
                spark.Line.endWidth = 0.004f;
                spark.Line.startColor = color;
                spark.Line.endColor = color;
                spark.Line.enabled = true;
                spark.Active = true;
            }
        }

        private void EmitRing(Vector2 position, Color color, Material material, float duration, float radius, float width)
        {
            if (reducedEffects && radius > 1f)
                radius = 0.9f;

            for (int i = 0; i < rings.Length; i++)
            {
                PulseRing ring = rings[i];
                if (ring.Active)
                    continue;

                ring.Center = new Vector3(position.x, position.y, -0.105f);
                ring.Age = 0f;
                ring.Duration = duration;
                ring.MaximumRadius = radius;
                ring.Width = width;
                ring.Color = color;
                ring.Line.sharedMaterial = material;
                ring.Line.startColor = color;
                ring.Line.endColor = color;
                ring.Line.enabled = true;
                ring.Active = true;
                return;
            }
        }

        private Spark FindFreeSpark()
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                if (!sparks[i].Active)
                    return sparks[i];
            }

            return null;
        }

        private static LineRenderer CreateLine(Transform parent, string name, Material material, int points, bool loop)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = loop;
            line.positionCount = points;
            line.startWidth = 0.02f;
            line.endWidth = 0.004f;
            line.sharedMaterial = material;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sortingOrder = 24;
            line.enabled = false;
            return line;
        }
    }
}
