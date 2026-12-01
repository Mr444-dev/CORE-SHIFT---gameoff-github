using UnityEngine;
using DG.Tweening;

namespace CoreShift
{
    public enum RobotBodyType
    {
        Light,
        Heavy
    }

    public enum CoreShiftTeam
    {
        Player,
        Enemy
    }

    [DisallowMultipleComponent]
    public sealed class CoreShiftActor : MonoBehaviour
    {
        public int ActorId { get; private set; }
        public RobotBodyType BodyType { get; private set; }
        public CoreShiftTeam Team { get; private set; }
        public float Energy { get; private set; }
        public float MaxEnergy { get; private set; }
        public double NextFireAt { get; set; }
        public double NextAiAttackAt { get; set; }
        public double AiFireAt { get; set; }
        public Vector2 AiAimDirection { get; private set; } = Vector2.up;
        public bool IsAlive { get; private set; }
        public bool IsTelegraphing { get; private set; }
        public Vector2 Facing { get; private set; } = Vector2.up;
        public Vector2 Position => transform.position;

        private MeshFilter bodyFilter;
        private MeshRenderer bodyRenderer;
        private LineRenderer outline;
        private LineRenderer controlRing;
        private LineRenderer attackTelegraph;
        private LineRenderer attackTelegraphGlow;
        private LineRenderer attackTelegraphSpreadLeft;
        private LineRenderer attackTelegraphSpreadRight;
        private LineRenderer attackTelegraphReticle;
        private LineRenderer energyBackplate;
        private LineRenderer energyFill;
        private LineRenderer[] weaponBarrels;
        private SpriteRenderer bodySpriteRenderer;
        private SpriteRenderer silhouetteOutlineRenderer;
        private Transform bodyVisual;
        private Mesh lightMesh;
        private Mesh heavyMesh;
        private Sprite lightSprite;
        private Sprite heavySprite;
        private Material spriteMaterial;
        private Material playerMaterial;
        private Material enemyMaterial;
        private Material cyanLineMaterial;
        private Material goldLineMaterial;
        private Material magentaLineMaterial;
        private Material whiteLineMaterial;
        private Material telegraphMaterial;
        private Vector3[] lightOutlinePoints;
        private Vector3[] heavyOutlinePoints;
        private MaterialPropertyBlock spriteProperties;
        private MaterialPropertyBlock outlineProperties;
        private Tween shiftPulseTween;
        private Tween hitFlashTween;
        private Tween teamBlendTween;
        private Vector3 lastWorldPosition;
        private Vector3 visualScale = Vector3.one;
        private Vector3 telegraphTargetPosition;
        private Color teamTintFrom = Color.white;
        private Color teamTintTo = Color.white;
        private Color teamGlowFrom = Color.cyan;
        private Color teamGlowTo = Color.cyan;
        private float teamBlend = 1f;
        private float telegraphDistance = 10f;
        private float animationPhase;
        private float recoil;
        private float hitFlash;
        private float shiftPulse;
        private float spawnScale;
        private float spawnReveal;
        private float spawnFlash;
        private float spawnAngle;
        private bool reducedEffects;
        private bool controlled;
        private bool targetable;
        private bool bracing;

        public void Initialize(
            Mesh lightShape,
            Mesh heavyShape,
            Sprite lightRobotSprite,
            Sprite heavyRobotSprite,
            Material robotSpriteMaterial,
            Vector3[] lightPoints,
            Vector3[] heavyPoints,
            Material playerFill,
            Material enemyFill,
            Material cyanLine,
            Material goldLine,
            Material magentaLine,
            Material whiteLine,
            Material attackLine)
        {
            lightMesh = lightShape;
            heavyMesh = heavyShape;
            lightSprite = lightRobotSprite;
            heavySprite = heavyRobotSprite;
            spriteMaterial = robotSpriteMaterial;
            lightOutlinePoints = lightPoints;
            heavyOutlinePoints = heavyPoints;
            playerMaterial = playerFill;
            enemyMaterial = enemyFill;
            cyanLineMaterial = cyanLine;
            goldLineMaterial = goldLine;
            magentaLineMaterial = magentaLine;
            whiteLineMaterial = whiteLine;
            telegraphMaterial = attackLine;

            bodyFilter = gameObject.AddComponent<MeshFilter>();
            bodyRenderer = gameObject.AddComponent<MeshRenderer>();
            bodyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bodyRenderer.receiveShadows = false;

            GameObject artworkObject = new GameObject("Robot Sprite Artwork");
            artworkObject.transform.SetParent(transform, false);
            artworkObject.transform.localPosition = new Vector3(0f, 0f, -0.005f);
            bodyVisual = artworkObject.transform;
            bodySpriteRenderer = artworkObject.AddComponent<SpriteRenderer>();
            bodySpriteRenderer.sharedMaterial = spriteMaterial;
            bodySpriteRenderer.sortingOrder = 10;
            bodySpriteRenderer.enabled = lightSprite != null;
            spriteProperties = new MaterialPropertyBlock();
            outlineProperties = new MaterialPropertyBlock();

            GameObject outlineObject = new GameObject("Robot Silhouette Outline");
            outlineObject.transform.SetParent(bodyVisual, false);
            outlineObject.transform.localScale = Vector3.one * 1.1f;
            silhouetteOutlineRenderer = outlineObject.AddComponent<SpriteRenderer>();
            silhouetteOutlineRenderer.sharedMaterial = spriteMaterial;
            silhouetteOutlineRenderer.sortingOrder = 9;
            silhouetteOutlineRenderer.enabled = false;

            outline = CreateLineRenderer("Silhouette");
            controlRing = CreateLineRenderer("Control Ring");
            attackTelegraph = CreateLineRenderer("Attack Telegraph");
            attackTelegraphGlow = CreateLineRenderer("Attack Telegraph Glow");
            attackTelegraphReticle = CreateLineRenderer("Attack Telegraph Target Reticle");
            energyBackplate = CreateLineRenderer("Enemy Energy Backplate");
            energyFill = CreateLineRenderer("Enemy Energy Fill");
            weaponBarrels = new LineRenderer[3];
            for (int i = 0; i < weaponBarrels.Length; i++)
                weaponBarrels[i] = CreateLineRenderer("Weapon Barrel " + (i + 1));
            ConfigureRing();
            attackTelegraph.sharedMaterial = telegraphMaterial;
            attackTelegraph.useWorldSpace = true;
            attackTelegraph.positionCount = 2;
            attackTelegraph.sortingOrder = 34;
            attackTelegraph.startWidth = 0.14f;
            attackTelegraph.endWidth = 0.14f;
            attackTelegraphGlow.sharedMaterial = telegraphMaterial;
            attackTelegraphGlow.useWorldSpace = true;
            attackTelegraphGlow.positionCount = 2;
            attackTelegraphGlow.sortingOrder = 30;
            attackTelegraphGlow.startWidth = 0.34f;
            attackTelegraphGlow.endWidth = 0.34f;
            attackTelegraphSpreadLeft = CreateLineRenderer("Attack Telegraph Spread Left");
            attackTelegraphSpreadRight = CreateLineRenderer("Attack Telegraph Spread Right");
            ConfigureSpreadTelegraph(attackTelegraphSpreadLeft);
            ConfigureSpreadTelegraph(attackTelegraphSpreadRight);
            attackTelegraphReticle.sharedMaterial = telegraphMaterial;
            attackTelegraphReticle.useWorldSpace = true;
            attackTelegraphReticle.loop = true;
            attackTelegraphReticle.positionCount = 32;
            attackTelegraphReticle.sortingOrder = 36;
            attackTelegraphReticle.startWidth = 0.095f;
            attackTelegraphReticle.endWidth = 0.095f;
            controlRing.sortingOrder = 4;
            ConfigureEnergyBar();
            ConfigureWeaponBarrels();
            SetTelegraph(false, Vector2.up);
            gameObject.SetActive(false);
        }

        public void BeginLife(int actorId, RobotBodyType bodyType, CoreShiftTeam team, Vector2 position, float maxEnergy, double nextFireAt)
        {
            ActorId = actorId;
            BodyType = bodyType;
            Team = team;
            Color teamTint = GetTeamTint(team);
            Color teamGlow = GetTeamGlow(team);
            teamTintFrom = teamTintTo = teamTint;
            teamGlowFrom = teamGlowTo = teamGlow;
            teamBlend = 1f;
            teamBlendTween?.Kill();
            shiftPulseTween?.Kill();
            hitFlashTween?.Kill();
            MaxEnergy = maxEnergy;
            Energy = maxEnergy;
            NextFireAt = nextFireAt;
            NextAiAttackAt = 0d;
            AiFireAt = 0d;
            AiAimDirection = Vector2.up;
            IsTelegraphing = false;
            IsAlive = true;
            controlled = false;
            targetable = false;
            bracing = false;
            Facing = Vector2.up;
            transform.position = position;
            transform.rotation = Quaternion.identity;
            lastWorldPosition = transform.position;
            animationPhase = Random.Range(0f, Mathf.PI * 2f);
            recoil = 0f;
            hitFlash = 0f;
            shiftPulse = 0f;
            spawnScale = reducedEffects ? 1f : 0f;
            spawnReveal = reducedEffects ? 1f : 0f;
            spawnFlash = reducedEffects ? 0f : 1f;
            spawnAngle = Random.Range(-20f, 20f);
            bodyFilter.sharedMesh = BodyType == RobotBodyType.Light ? lightMesh : heavyMesh;
            gameObject.SetActive(true);
            UpdateBodySprite();
            if (bodyVisual != null && !reducedEffects)
            {
                bodyVisual.localScale = visualScale * 0.015f;
                bodyVisual.localRotation = Quaternion.Euler(0f, 0f, spawnAngle);
                bodyVisual.localPosition = new Vector3(0f, 0.16f, -0.005f);
            }
            ApplyAppearance();
            UpdateEnergyVisual();
            SetTelegraph(false, Facing);
        }

        public void SetPoolBodyType(RobotBodyType bodyType)
        {
            BodyType = bodyType;
            if (bodyFilter != null)
                bodyFilter.sharedMesh = bodyType == RobotBodyType.Light ? lightMesh : heavyMesh;
            UpdateBodySprite();
            UpdateWeaponVisual();
            UpdateEnergyVisual();
        }

        public void ChangeTeam(CoreShiftTeam team)
        {
            if (Team == team)
                return;

            Color currentTint = Color.Lerp(teamTintFrom, teamTintTo, teamBlend);
            Color currentGlow = Color.Lerp(teamGlowFrom, teamGlowTo, teamBlend);
            Team = team;
            teamTintFrom = currentTint;
            teamGlowFrom = currentGlow;
            teamTintTo = GetTeamTint(team);
            teamGlowTo = GetTeamGlow(team);
            teamBlend = 0f;
            teamBlendTween?.Kill();
            teamBlendTween = DOTween.To(() => teamBlend, value => teamBlend = value, 1f, 0.34f)
                .SetEase(Ease.InOutSine)
                .SetTarget(this);
            ApplyAppearance();
        }

        public void SetReducedEffects(bool value)
        {
            reducedEffects = value;
            if (value)
            {
                spawnScale = 1f;
                spawnReveal = 1f;
                spawnFlash = 0f;
            }
        }

        public void SetEnergy(float value)
        {
            Energy = Mathf.Max(0f, value);
            UpdateEnergyVisual();
        }

        public void ApplyDamage(float amount)
        {
            Energy = Mathf.Max(0f, Energy - amount);
            PulseHitFlash(1f, 0.34f);
            recoil = Mathf.Max(recoil, 0.055f);
            UpdateEnergyVisual();
        }

        public void TriggerShot()
        {
            recoil = BodyType == RobotBodyType.Heavy ? 0.16f : 0.105f;
            PulseHitFlash(Mathf.Max(hitFlash, 0.55f), 0.16f);
        }

        public void TriggerShift()
        {
            shiftPulseTween?.Kill();
            shiftPulse = 1f;
            shiftPulseTween = DOTween.To(() => shiftPulse, value => shiftPulse = value, 0f, 0.52f)
                .SetEase(Ease.OutCubic)
                .SetTarget(this);
            PulseHitFlash(0.9f, 0.28f);
        }

        public void SetFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
                Facing = direction.normalized;

            float angle = Mathf.Atan2(Facing.y, Facing.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void SetVisualState(bool isControlled, bool isTargetable)
        {
            if (controlled == isControlled && targetable == isTargetable)
                return;

            controlled = isControlled;
            targetable = isTargetable;
            ApplyAppearance();
            UpdateEnergyVisual();
        }

        public void SetBracing(bool value)
        {
            if (bracing == value)
                return;

            bracing = value;
            UpdateSilhouetteOutline(IsTelegraphing ? 1f : 0f);
        }

        public void SetTelegraph(bool active, Vector2 direction, float aimDistance = 10f)
        {
            bool changed = IsTelegraphing != active;
            if (active && !IsTelegraphing)
            {
                AiAimDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Facing;
                telegraphDistance = Mathf.Clamp(aimDistance, 1f, 16f);
                PulseHitFlash(0.52f, 0.24f);
            }

            IsTelegraphing = active;
            if (attackTelegraph == null)
                return;

            attackTelegraph.enabled = active;
            attackTelegraphGlow.enabled = active;
            bool showSpread = active && BodyType == RobotBodyType.Heavy;
            attackTelegraphSpreadLeft.enabled = showSpread;
            attackTelegraphSpreadRight.enabled = showSpread;
            attackTelegraphReticle.enabled = active;
            if (!active)
            {
                if (changed)
                    ApplyAppearance();
                return;
            }

            Vector2 aim = AiAimDirection.sqrMagnitude > 0.0001f ? AiAimDirection : Facing;
            Vector3 origin = transform.position;
            Vector3 start = origin + new Vector3(aim.x, aim.y, 0f) * 0.52f;
            Vector3 end = origin + new Vector3(aim.x, aim.y, 0f) * telegraphDistance;
            start.z = end.z = origin.z - 0.18f;
            telegraphTargetPosition = end;
            attackTelegraph.SetPosition(0, start);
            attackTelegraph.SetPosition(1, end);
            attackTelegraphGlow.SetPosition(0, start);
            attackTelegraphGlow.SetPosition(1, end);
            if (showSpread)
            {
                Vector2 spreadLeft = RotateDirection(aim, -CoreShiftBalance.HeavySpreadAngleDegrees);
                Vector2 spreadRight = RotateDirection(aim, CoreShiftBalance.HeavySpreadAngleDegrees);
                Vector3 leftEnd = origin + new Vector3(spreadLeft.x, spreadLeft.y, 0f) * telegraphDistance;
                Vector3 rightEnd = origin + new Vector3(spreadRight.x, spreadRight.y, 0f) * telegraphDistance;
                Vector3 leftStart = origin + new Vector3(spreadLeft.x, spreadLeft.y, 0f) * 0.52f;
                Vector3 rightStart = origin + new Vector3(spreadRight.x, spreadRight.y, 0f) * 0.52f;
                leftStart.z = leftEnd.z = rightStart.z = rightEnd.z = origin.z - 0.17f;
                attackTelegraphSpreadLeft.SetPosition(0, leftStart);
                attackTelegraphSpreadLeft.SetPosition(1, leftEnd);
                attackTelegraphSpreadRight.SetPosition(0, rightStart);
                attackTelegraphSpreadRight.SetPosition(1, rightEnd);
            }
            UpdateTelegraphReticle(0.48f);

            if (changed)
                ApplyAppearance();
        }

        public void ReturnToPool()
        {
            IsAlive = false;
            IsTelegraphing = false;
            controlled = false;
            targetable = false;
            bracing = false;
            Energy = 0f;
            NextFireAt = 0d;
            NextAiAttackAt = 0d;
            AiFireAt = 0d;
            AiAimDirection = Vector2.up;
            if (attackTelegraph != null)
                attackTelegraph.enabled = false;
            if (attackTelegraphGlow != null)
                attackTelegraphGlow.enabled = false;
            if (attackTelegraphReticle != null)
                attackTelegraphReticle.enabled = false;
            if (controlRing != null)
                controlRing.enabled = false;
            if (silhouetteOutlineRenderer != null)
                silhouetteOutlineRenderer.enabled = false;
            shiftPulseTween?.Kill();
            hitFlashTween?.Kill();
            teamBlendTween?.Kill();
            recoil = 0f;
            hitFlash = 0f;
            shiftPulse = 0f;
            spawnReveal = 1f;
            spawnFlash = 0f;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsAlive || bodyVisual == null)
                return;

            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;

            float speed = Vector3.Distance(transform.position, lastWorldPosition) / delta;
            lastWorldPosition = transform.position;
            float movement = Mathf.Clamp01(speed / 5.5f);
            float motionScale = reducedEffects ? 0.42f : 1f;
            animationPhase += delta * (4.2f + movement * 8f) * motionScale;
            recoil = Mathf.MoveTowards(recoil, 0f, delta * 1.7f);
            spawnScale = Mathf.MoveTowards(spawnScale, 1f, delta * 2.8f);
            spawnReveal = Mathf.MoveTowards(spawnReveal, 1f, delta * 2.8f);
            spawnFlash = Mathf.MoveTowards(spawnFlash, 0f, delta * 2.7f);

            float warningPulse = IsTelegraphing ? 0.5f + 0.5f * Mathf.Sin(Time.time * 18f) : 0f;
            float stride = Mathf.Sin(animationPhase * 2.2f) * movement;
            float bob = Mathf.Sin(animationPhase) * (0.018f + movement * 0.065f) * motionScale;
            float breathing = Mathf.Sin(animationPhase * 0.7f) * 0.018f * motionScale;
            float shiftKick = shiftPulse * 0.2f * motionScale;
            float drivePulse = stride * (reducedEffects ? 0.012f : 0.028f);
            float spawnProgress = reducedEffects ? 1f : Mathf.Clamp01(spawnScale);
            float backT = spawnProgress - 1f;
            float popIn = reducedEffects ? 1f : 1f + 2.70158f * backT * backT * backT + 1.70158f * backT * backT;
            float squash = hitFlash * (reducedEffects ? 0.035f : 0.095f);
            float telegraphCharge = warningPulse * (reducedEffects ? 0.035f : 0.075f);
            float visibilityScale = Team == CoreShiftTeam.Enemy ? 1.2f : 1f;
            bodyVisual.localPosition = new Vector3(0f, bob - recoil * motionScale + (1f - spawnProgress) * 0.16f, -0.005f);
            bodyVisual.localScale = new Vector3(
                visualScale.x * visibilityScale * popIn * (1f + breathing + shiftKick + squash + telegraphCharge - drivePulse * 0.45f),
                visualScale.y * visibilityScale * popIn * (1f + breathing + shiftKick - squash * 0.55f + telegraphCharge * 0.35f + drivePulse),
                visualScale.z);
            float idleLean = Mathf.Sin(animationPhase * 0.45f) * (0.6f + movement * 2.4f) * motionScale;
            float travelLean = movement * Mathf.Sin(animationPhase * 1.1f) * (reducedEffects ? 1.8f : 4.6f);
            float shiftTwist = Mathf.Sin(shiftPulse * Mathf.PI) * 8f * motionScale;
            float warningLean = IsTelegraphing ? Mathf.Sin(Time.time * 12f) * warningPulse * 1.8f : 0f;
            bodyVisual.localRotation = Quaternion.Euler(0f, 0f,
                Mathf.Lerp(spawnAngle, 0f, Mathf.SmoothStep(0f, 1f, spawnProgress)) + idleLean + travelLean + shiftTwist + warningLean);

            if (bodySpriteRenderer != null && bodySpriteRenderer.enabled)
            {
                Color teamGlow = Color.Lerp(teamGlowFrom, teamGlowTo, teamBlend);
                bodySpriteRenderer.color = Color.Lerp(teamTintFrom, teamTintTo, teamBlend);
                bodySpriteRenderer.GetPropertyBlock(spriteProperties);
                spriteProperties.SetColor("_GlowColor", teamGlow);
                spriteProperties.SetFloat("_HitFlash", Mathf.Max(hitFlash * (reducedEffects ? 0.45f : 1f), spawnFlash * 0.36f));
                spriteProperties.SetFloat("_SpawnReveal", reducedEffects ? 1f : spawnReveal);
                spriteProperties.SetFloat("_SpawnFlash", reducedEffects ? 0f : spawnFlash);
                spriteProperties.SetColor("_SpawnColor", teamGlow);
                bodySpriteRenderer.SetPropertyBlock(spriteProperties);
            }

            UpdateSilhouetteOutline(warningPulse);

            if (IsTelegraphing && attackTelegraph != null)
            {
                Color warningColor = new Color(1f, 0.11f, 0.34f, 0.7f + warningPulse * 0.3f);
                Color glowColor = new Color(1f, 0.04f, 0.24f, 0.15f + warningPulse * 0.22f);
                attackTelegraph.startColor = warningColor;
                attackTelegraph.endColor = warningColor;
                attackTelegraph.startWidth = 0.12f + warningPulse * 0.055f;
                attackTelegraph.endWidth = attackTelegraph.startWidth;
                Color spreadColor = warningColor;
                spreadColor.a *= 0.78f;
                attackTelegraphSpreadLeft.startColor = spreadColor;
                attackTelegraphSpreadLeft.endColor = spreadColor;
                attackTelegraphSpreadRight.startColor = spreadColor;
                attackTelegraphSpreadRight.endColor = spreadColor;
                attackTelegraphSpreadLeft.startWidth = 0.075f + warningPulse * 0.035f;
                attackTelegraphSpreadLeft.endWidth = attackTelegraphSpreadLeft.startWidth;
                attackTelegraphSpreadRight.startWidth = attackTelegraphSpreadLeft.startWidth;
                attackTelegraphSpreadRight.endWidth = attackTelegraphSpreadRight.startWidth;
                attackTelegraphGlow.startColor = glowColor;
                attackTelegraphGlow.endColor = glowColor;
                attackTelegraphGlow.startWidth = 0.3f + warningPulse * 0.12f;
                attackTelegraphGlow.endWidth = attackTelegraphGlow.startWidth;
                attackTelegraphReticle.startColor = warningColor;
                attackTelegraphReticle.endColor = warningColor;
                attackTelegraphReticle.startWidth = 0.095f + warningPulse * 0.045f;
                attackTelegraphReticle.endWidth = attackTelegraphReticle.startWidth;
                UpdateTelegraphReticle(0.44f + warningPulse * 0.08f);
            }
        }

        private LineRenderer CreateLineRenderer(string childName)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            LineRenderer line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = false;
            line.numCapVertices = 0;
            line.numCornerVertices = 0;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void ConfigureSpreadTelegraph(LineRenderer line)
        {
            line.sharedMaterial = telegraphMaterial;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sortingOrder = 32;
            line.startWidth = 0.09f;
            line.endWidth = 0.09f;
            line.enabled = false;
        }

        private static Vector2 RotateDirection(Vector2 direction, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float sine = Mathf.Sin(radians);
            float cosine = Mathf.Cos(radians);
            return new Vector2(direction.x * cosine - direction.y * sine, direction.x * sine + direction.y * cosine);
        }

        private void ConfigureRing()
        {
            const int segments = 32;
            controlRing.positionCount = segments + 1;
            controlRing.startWidth = 0.055f;
            controlRing.endWidth = 0.055f;
            controlRing.sharedMaterial = cyanLineMaterial;
            controlRing.enabled = false;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                controlRing.SetPosition(i, new Vector3(Mathf.Cos(angle) * 0.72f, Mathf.Sin(angle) * 0.72f, -0.03f));
            }
        }

        private void ConfigureEnergyBar()
        {
            energyBackplate.positionCount = 2;
            energyBackplate.sharedMaterial = whiteLineMaterial;
            energyBackplate.sortingOrder = 24;
            energyBackplate.startWidth = 0.13f;
            energyBackplate.endWidth = 0.13f;
            energyBackplate.startColor = new Color(0.015f, 0.035f, 0.055f, 0.98f);
            energyBackplate.endColor = energyBackplate.startColor;

            energyFill.positionCount = 2;
            energyFill.sharedMaterial = whiteLineMaterial;
            energyFill.sortingOrder = 25;
            energyFill.startWidth = 0.075f;
            energyFill.endWidth = 0.075f;
            energyFill.startColor = HexColor("00F0FF");
            energyFill.endColor = energyFill.startColor;
            energyBackplate.enabled = false;
            energyFill.enabled = false;
        }

        private void ConfigureWeaponBarrels()
        {
            for (int i = 0; i < weaponBarrels.Length; i++)
            {
                LineRenderer barrel = weaponBarrels[i];
                barrel.positionCount = 2;
                barrel.sortingOrder = 15;
                barrel.startWidth = 0.075f;
                barrel.endWidth = 0.075f;
                barrel.enabled = false;
            }
        }

        private void UpdateEnergyVisual()
        {
            if (energyBackplate == null || energyFill == null)
                return;

            bool show = IsAlive && (Team == CoreShiftTeam.Enemy || controlled);
            energyBackplate.enabled = show;
            energyFill.enabled = show;
            if (!show)
                return;

            float length = controlled ? 1.08f : BodyType == RobotBodyType.Heavy ? 0.94f : 0.80f;
            float height = controlled ? 1.08f : BodyType == RobotBodyType.Heavy ? 0.72f : 0.66f;
            float left = -length * 0.5f;
            float right = left + length;
            float ratio = MaxEnergy > 0f ? Mathf.Clamp01(Energy / MaxEnergy) : 0f;
            float fillRight = Mathf.Lerp(left, right, ratio);
            const float z = -0.12f;

            energyBackplate.SetPosition(0, new Vector3(left, height, z));
            energyBackplate.SetPosition(1, new Vector3(right, height, z));
            energyFill.SetPosition(0, new Vector3(left, height, z - 0.005f));
            energyFill.SetPosition(1, new Vector3(fillRight, height, z - 0.005f));

            Color color = controlled
                ? (ratio > 0.25f
                    ? Color.Lerp(HexColor("FFC85A"), HexColor("53F1D0"), (ratio - 0.25f) / 0.75f)
                    : Color.Lerp(HexColor("FF3366"), HexColor("FFC85A"), ratio / 0.25f))
                : ratio > 0.25f
                    ? Color.Lerp(HexColor("FFD166"), HexColor("00F0FF"), (ratio - 0.25f) / 0.75f)
                    : Color.Lerp(HexColor("FF3366"), HexColor("FFD166"), ratio / 0.25f);
            energyFill.startColor = color;
            energyFill.endColor = color;
        }

        private void UpdateWeaponVisual()
        {
            if (weaponBarrels == null)
                return;

            bool visible = IsAlive;
            int barrelCount = BodyType == RobotBodyType.Heavy ? 3 : 1;
            float startY = BodyType == RobotBodyType.Heavy ? 0.22f : 0.26f;
            float endY = BodyType == RobotBodyType.Heavy ? 0.67f : 0.58f;
            Material material = Team == CoreShiftTeam.Player ? cyanLineMaterial : telegraphMaterial;

            for (int i = 0; i < weaponBarrels.Length; i++)
            {
                LineRenderer barrel = weaponBarrels[i];
                bool enabled = visible && i < barrelCount;
                barrel.enabled = enabled;
                if (!enabled)
                    continue;

                float x = BodyType == RobotBodyType.Heavy ? (i - 1) * 0.23f : 0f;
                float z = -0.05f;
                barrel.sharedMaterial = material;
                barrel.SetPosition(0, new Vector3(x, startY, z));
                barrel.SetPosition(1, new Vector3(x, endY, z));
            }
        }

        private void ApplyAppearance()
        {
            if (bodyRenderer == null)
                return;

            bodyRenderer.sharedMaterial = Team == CoreShiftTeam.Player ? playerMaterial : enemyMaterial;
            bodyRenderer.enabled = bodySpriteRenderer == null || !bodySpriteRenderer.enabled;
            if (bodySpriteRenderer != null && bodySpriteRenderer.enabled)
            {
                bodySpriteRenderer.color = Color.Lerp(teamTintFrom, teamTintTo, teamBlend);
                bodySpriteRenderer.GetPropertyBlock(spriteProperties);
                spriteProperties.SetColor("_GlowColor", Color.Lerp(teamGlowFrom, teamGlowTo, teamBlend));
                spriteProperties.SetFloat("_HitFlash", hitFlash);
                spriteProperties.SetFloat("_SpawnReveal", reducedEffects ? 1f : spawnReveal);
                spriteProperties.SetFloat("_SpawnFlash", reducedEffects ? 0f : spawnFlash);
                spriteProperties.SetColor("_SpawnColor", Color.Lerp(teamGlowFrom, teamGlowTo, teamBlend));
                bodySpriteRenderer.SetPropertyBlock(spriteProperties);
            }
            Vector3[] points = BodyType == RobotBodyType.Light ? lightOutlinePoints : heavyOutlinePoints;
            if (outline != null && points != null)
            {
                outline.enabled = bodySpriteRenderer == null || !bodySpriteRenderer.enabled;
                outline.positionCount = points.Length;
                outline.startWidth = controlled ? 0.105f : targetable ? 0.09f : 0.035f;
                outline.endWidth = outline.startWidth;
                outline.sortingOrder = 14;
                outline.sharedMaterial = controlled ? whiteLineMaterial : targetable ? goldLineMaterial : Team == CoreShiftTeam.Player ? cyanLineMaterial : magentaLineMaterial;
                for (int i = 0; i < points.Length; i++)
                    outline.SetPosition(i, points[i]);
            }

            if (controlRing != null)
                controlRing.enabled = controlled;

            UpdateSilhouetteOutline(0f);
            UpdateWeaponVisual();
            UpdateEnergyVisual();
        }

        private void UpdateBodySprite()
        {
            if (bodySpriteRenderer == null)
                return;

            Sprite selectedSprite = BodyType == RobotBodyType.Light ? lightSprite : heavySprite;
            bodySpriteRenderer.sprite = selectedSprite;
            bodySpriteRenderer.enabled = selectedSprite != null;
            if (silhouetteOutlineRenderer != null)
                silhouetteOutlineRenderer.sprite = selectedSprite;
            visualScale = BodyType == RobotBodyType.Heavy ? Vector3.one * 1.18f : Vector3.one;
            bodySpriteRenderer.sharedMaterial = spriteMaterial;
            if (bodyVisual != null)
                bodyVisual.localScale = visualScale;
        }

        private void PulseHitFlash(float strength, float duration)
        {
            hitFlashTween?.Kill();
            hitFlash = strength;
            hitFlashTween = DOTween.To(() => hitFlash, value => hitFlash = value, 0f, duration)
                .SetEase(Ease.OutCubic)
                .SetTarget(this);
        }

        private void UpdateSilhouetteOutline(float warningPulse)
        {
            if (silhouetteOutlineRenderer == null)
                return;

            bool hasSprite = bodySpriteRenderer != null && bodySpriteRenderer.enabled && bodySpriteRenderer.sprite != null;
            silhouetteOutlineRenderer.sprite = hasSprite ? bodySpriteRenderer.sprite : null;
            bool show = hasSprite && (controlled || targetable || IsTelegraphing || bracing || Team == CoreShiftTeam.Enemy);
            silhouetteOutlineRenderer.enabled = show;
            if (!show)
                return;

            Color color = IsTelegraphing
                ? HexColor("FF376F")
                : bracing || targetable ? HexColor("FFD166")
                : controlled ? HexColor("43F7FF")
                : Team == CoreShiftTeam.Enemy ? HexColor("FF4FAD") : HexColor("43F7FF");
            float pulse = IsTelegraphing ? 0.78f + warningPulse * 0.22f : 1f;
            color *= pulse;
            color.a = reducedEffects ? 0.78f : 1f;
            silhouetteOutlineRenderer.color = color;
            float outlineScale = targetable ? 1.38f : IsTelegraphing || bracing ? 1.34f : controlled ? 1.27f : 1.2f;
            silhouetteOutlineRenderer.transform.localScale = Vector3.one * (reducedEffects ? outlineScale - 0.1f : outlineScale);
            outlineProperties.Clear();
            outlineProperties.SetColor("_GlowColor", color);
            outlineProperties.SetColor("_SpawnColor", color);
            outlineProperties.SetFloat("_EmissionStrength", reducedEffects ? 1.5f : 2.4f);
            outlineProperties.SetFloat("_HitFlash", hitFlash * 0.55f);
            outlineProperties.SetFloat("_SpawnReveal", 1f);
            outlineProperties.SetFloat("_SpawnFlash", 0f);
            silhouetteOutlineRenderer.SetPropertyBlock(outlineProperties);
        }

        private void UpdateTelegraphReticle(float radius)
        {
            if (attackTelegraphReticle == null)
                return;

            const int segments = 32;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                attackTelegraphReticle.SetPosition(i, new Vector3(
                    telegraphTargetPosition.x + Mathf.Cos(angle) * radius,
                    telegraphTargetPosition.y + Mathf.Sin(angle) * radius,
                    telegraphTargetPosition.z - 0.01f));
            }
        }

        private static Color GetTeamTint(CoreShiftTeam team)
        {
            return team == CoreShiftTeam.Player
                ? new Color(0.94f, 1f, 1f, 1f)
                : new Color(1f, 0.88f, 0.96f, 1f);
        }

        private static Color GetTeamGlow(CoreShiftTeam team)
        {
            return team == CoreShiftTeam.Player ? HexColor("43F7FF") : HexColor("FF4FAD");
        }

        private static Color HexColor(string value)
        {
            if (ColorUtility.TryParseHtmlString("#" + value, out Color color))
                return color;
            return Color.white;
        }
    }
}
