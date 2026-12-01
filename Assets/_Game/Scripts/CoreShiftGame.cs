using Unity.Cinemachine;
using TMPro;
using DG.Tweening;
using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;

namespace CoreShift
{
    public enum CoreShiftGameState
    {
        Title,
        Tutorial,
        Running,
        Paused,
        Results
    }

    [DisallowMultipleComponent]
    public sealed class CoreShiftGame : MonoBehaviour
    {
        private const int HitBufferCapacity = 192;
        private const int SpawnPointCount = 12;
        private const int ArenaEventMarkerSegments = 48;
        private const float PointerTieEpsilon = 0.0001f;
        private const string ReducedEffectsPreference = "CoreShift.ReducedEffects";
        private const string BestScorePreference = "CoreShift.BestScore";
        private const string PostFxPreference = "CoreShift.PostFxIntensity";
        private const string RenderScalePreference = "CoreShift.RenderScale";
        private const string GraphicsPresetPreference = "CoreShift.GraphicsPreset";
        private const string FullscreenPreference = "CoreShift.Fullscreen";
        private const string LightFrameArtResource = "CORE_SHIFT_Art/CORE SHIFT Light Interceptor v2";
        private const string HeavyFrameArtResource = "CORE_SHIFT_Art/CORE SHIFT Heavy Tank v2";
        private static readonly Color UiInk = new Color32(11, 16, 32, 255);
        private static readonly Color UiRaised = new Color32(15, 27, 45, 255);
        private static readonly Color UiPaper = new Color32(239, 248, 255, 255);
        private static readonly Color UiLime = new Color32(0, 240, 255, 255);
        private static readonly Color UiCoral = new Color32(255, 51, 102, 255);
        private static readonly Color UiViolet = new Color32(154, 107, 255, 255);
        private static readonly Color UiGold = new Color32(255, 209, 102, 255);
        private static readonly Color UiMuted = new Color32(128, 151, 177, 255);

        [SerializeField] private CoreShiftBalance balance;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private ViewportFitter viewportFitter;
        [SerializeField] private TMP_FontAsset uiDisplayFont;
        [SerializeField] private Sprite uiBurstSprite;
        [SerializeField] private Material uiBurstMaterial;
        [SerializeField] private Material neonLineMaterialTemplate;
        [SerializeField] private Material screenOverlayMaterialTemplate;
        [SerializeField] private Material spriteMaterialTemplate;
        [SerializeField] private Sprite lightRobotSprite;
        [SerializeField] private Sprite heavyRobotSprite;
        [SerializeField] private Sprite arenaFloorSprite;
        [SerializeField] private Volume postProcessingVolume;

        private struct HitRecord
        {
            public long ShotId;
            public int ProjectileIndex;
            public int TargetActorId;
        }

        private enum UiAction
        {
            Start,
            Pause,
            Resume,
            Retry,
            MainMenu,
            Settings,
            ToggleReducedEffects
        }

        private enum ArenaEventType
        {
            None,
            GridSurge,
            EnergyRelay,
            WeaponCache
        }

        private enum ArenaEventPhase
        {
            Waiting,
            Warning,
            Active
        }

        private struct ButtonEntry
        {
            public RectTransform Rect;
            public GameObject Parent;
            public Image Background;
            public UiAction Action;
            public bool Hovered;
        }

        private CoreShiftGameState gameState = CoreShiftGameState.Title;
        private CoreShiftActor[] actors;
        private CoreShiftActor[] lightActorPool;
        private CoreShiftActor[] heavyActorPool;
        private CoreShiftProjectile[] projectiles;
        private HitRecord[] hitRecords;
        private ButtonEntry[] buttons = new ButtonEntry[12];
        private int buttonCount;
        private int nextActorId = 1;
        private long nextShotId = 1;

        private CoreShiftActor controlledActor;
        private int selectedActorId;
        private int pendingShiftActorId;
        private Vector2 controlledMove;
        private Vector2 pointerWorld;
        private bool pointerValid;
        private bool fireHeld;
        private bool inputArmed = true;
        private double activeTime;
        private double nextPossessionAt;
        private double playerProtectedUntil;
        private double nextSpawnAt;
        private double nextSpawnAllowedAt;
        private double pendingSpawnEndsAt;
        private double nextFrameAbilityAt;
        private double frameDashEndsAt;
        private double frameBraceEndsAt;
        private double nextArenaEventAt;
        private double arenaEventPhaseEndsAt;
        private double weaponOverdriveUntil;
        private double statusMessageUntil;
        private double nextHudRefreshAt;
        private float pendingSpawnX;
        private float pendingSpawnY;
        private RobotBodyType pendingSpawnType;
        private bool hasPendingSpawn;
        private int spawnPatternIndex;
        private int spawnPointCursor;
        private Vector2[] spawnPoints;
        private int score;
        private int eliminations;
        private int possessions;
        private int countershifts;
        private int dashActorId;
        private int bracedActorId;
        private int bestScore;
        private bool newBestScore;
        private bool reducedEffects;
        private float postFxIntensity = 0.82f;
        private int graphicsPreset = 1;
        private int[] reservedFireSlots = new int[3];
        private bool roundCompleted;
        private bool tutorialCompletedThisSession;
        private bool guidedRunTips;
        private bool arenaSurgeResolved;
        private Vector2 frameDashDirection;
        private Vector2 arenaEventPosition;
        private ArenaEventType arenaEventType;
        private ArenaEventPhase arenaEventPhase;
        private string statusMessage = string.Empty;

        private Camera gameCamera;
        private Canvas gameCanvas;
        private RectTransform canvasRect;
        private GameObject runtimeRoot;
        private GameObject titlePanel;
        private GameObject tutorialPanel;
        private GameObject hudPanel;
        private GameObject pausePanel;
        private GameObject resultsPanel;
        private GameObject countershiftImpactRoot;
        private Image screenOverlayImage;
        private CoreShiftSettingsPanel settingsPanel;
        private CinemachineCamera cinematicCamera;
        private Transform cinematicTargetTransform;
        private CinemachineImpulseSource cameraImpulseSource;
        private VolumeProfile runtimeVolumeProfile;
        private Bloom runtimeBloom;
        private Vignette runtimeVignette;
        private ChromaticAberration runtimeChromatic;
        private FilmGrain runtimeFilmGrain;
        private LensDistortion runtimeLensDistortion;
        private Tonemapping runtimeTonemapping;
        private ColorAdjustments runtimeColorAdjustments;
        private WhiteBalance runtimeWhiteBalance;
        private Vector3 cinematicCameraHome;
        private Vector3 cinematicCameraVelocity;
        private Color screenPulseColor = Color.white;
        private float screenPulseStrength;
        private CanvasGroup countershiftImpactGroup;
        private RectTransform countershiftImpactRect;
        private TMP_Text countershiftImpactText;
        private MMF_Player countershiftFeelPlayer;
        private CoreShiftCombatFx combatFx;
        private Material runtimeUiBurstMaterial;
        private Material runtimeScreenOverlayMaterial;
        private Material runtimeSpriteMaterial;
        private float countershiftImpactExpiresAt;
        private TMP_Text timerText;
        private TMP_Text energyText;
        private TMP_Text bodyText;
        private TMP_Text scoreText;
        private TMP_Text countershiftText;
        private TMP_Text targetText;
        private TMP_Text abilityText;
        private TMP_Text hintText;
        private TMP_Text tutorialText;
        private TMP_Text threatText;
        private TMP_Text arenaEventText;
        private TMP_Text resultTitleText;
        private TMP_Text resultStatsText;
        private TMP_Text lowEnergyText;
        private Image energyFill;
        private GameObject targetingHudPanel;
        private GameObject takeoverHudPanel;
        private CoreShiftAudio audioSystem;
        private RectTransform volumeSliderRect;
        private Image volumeSliderFill;
        private TMP_Text volumeValueText;
        private TMP_Text reducedEffectsButtonText;
        private TMP_Text titleCoreText;
        private TMP_Text titleShiftText;
        private TMP_Text titleStealText;
        private TMP_Text titleShotText;
        private readonly RectTransform[] titleFramePreviewRects = new RectTransform[2];
        private readonly CanvasGroup[] titleFramePreviewGroups = new CanvasGroup[2];
        private readonly Vector2[] titleFramePreviewHomePositions = new Vector2[2];
        private bool titleFramePreviewIdleActive;
        private bool volumeSliderDragging;
        private LineRenderer pendingSpawnMarker;
        private LineRenderer arenaEventMarker;
        private GameObject arenaEventPanel;
        private LineRenderer[] arenaLines;

        private Mesh lightMesh;
        private Mesh heavyMesh;
        private Mesh projectileMesh;
        private Material playerFillMaterial;
        private Material enemyFillMaterial;
        private Material projectilePlayerMaterial;
        private Material projectileEnemyMaterial;
        private Material cyanLineMaterial;
        private Material goldLineMaterial;
        private Material magentaLineMaterial;
        private Material whiteLineMaterial;
        private Material orangeLineMaterial;
        private Material gridLineMaterial;
        private Material borderLineMaterial;

        private static readonly RobotBodyType[] SpawnPattern =
        {
            RobotBodyType.Light,
            RobotBodyType.Light,
            RobotBodyType.Heavy
        };

        public CoreShiftGameState State => gameState;

        public void Configure(CoreShiftBalance runBalance, Camera cameraToUse, ViewportFitter fitter)
        {
            balance = runBalance;
            worldCamera = cameraToUse;
            viewportFitter = fitter;
        }

        public void ConfigureUiAssets(TMP_FontAsset displayFont, Sprite burstSprite, Material burstMaterial)
        {
            uiDisplayFont = displayFont;
            uiBurstSprite = burstSprite;
            uiBurstMaterial = burstMaterial;
        }

        public void ConfigureCyberpunkAssets(Material neonLineMaterial, Material screenOverlayMaterial, Volume volume)
        {
            neonLineMaterialTemplate = neonLineMaterial;
            screenOverlayMaterialTemplate = screenOverlayMaterial;
            postProcessingVolume = volume;
        }

        public void ConfigureGeneratedArt(Sprite lightSprite, Sprite heavySprite, Sprite arenaSprite, Material spriteMaterial)
        {
            lightRobotSprite = lightSprite;
            heavyRobotSprite = heavySprite;
            arenaFloorSprite = arenaSprite;
            spriteMaterialTemplate = spriteMaterial;
        }

        private void LoadGeneratedArtOverrides()
        {
            Sprite lightFrame = Resources.Load<Sprite>(LightFrameArtResource);
            Sprite heavyFrame = Resources.Load<Sprite>(HeavyFrameArtResource);
            if (lightFrame != null)
                lightRobotSprite = lightFrame;
            if (heavyFrame != null)
                heavyRobotSprite = heavyFrame;
        }

        public void ConfigureCinemachine(CinemachineCamera virtualCamera, Transform followTarget, CinemachineImpulseSource impulseSource)
        {
            cinematicCamera = virtualCamera;
            cinematicTargetTransform = followTarget;
            cameraImpulseSource = impulseSource;
        }

        private void Start()
        {
            reducedEffects = PlayerPrefs.GetInt(ReducedEffectsPreference, 0) != 0;
            bestScore = Mathf.Max(0, PlayerPrefs.GetInt(BestScorePreference, 0));
            postFxIntensity = Mathf.Clamp01(PlayerPrefs.GetFloat(PostFxPreference, 0.82f));
            graphicsPreset = Mathf.Clamp(PlayerPrefs.GetInt(GraphicsPresetPreference, 1), 0, 2);
            if (QualitySettings.names.Length > 0)
                QualitySettings.SetQualityLevel(Mathf.Clamp(graphicsPreset + 1, 0, QualitySettings.names.Length - 1), true);

            if (balance == null)
                balance = ScriptableObject.CreateInstance<CoreShiftBalance>();

            audioSystem = GetComponent<CoreShiftAudio>();
            if (audioSystem == null)
                audioSystem = gameObject.AddComponent<CoreShiftAudio>();

            EnsureSceneReferences();
            LoadGeneratedArtOverrides();
            if (PlayerPrefs.HasKey(RenderScalePreference))
                SetRenderScale(PlayerPrefs.GetFloat(RenderScalePreference, 1f));
            if (PlayerPrefs.HasKey(FullscreenPreference))
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenPreference, 0) != 0;
            EnsureRuntimeVolumeProfile();
            CreateMaterialsAndMeshes();
            CreateRuntimeRoot();
            CreateArena();
            CreateCombatEffects();
            CreateActorPools();
            CreateProjectilePool();
            CreateSpawnMarker();
            CreateArenaEventMarker();
            CreateInterface();
            CreateSettingsPanel();
            ApplyVisualOptions();
            SetState(CoreShiftGameState.Title);
            UpdateHud(true);
            Time.timeScale = 1f;
        }

        private void Update()
        {
            UpdateCountershiftImpact();
            UpdateScreenPulse();
            UpdateTitleFramePreviewIdle();

            if (settingsPanel != null && settingsPanel.IsOpen)
            {
                if (WasPressedThisFrame(Key.Escape))
                    settingsPanel.Close();
                return;
            }

            if (gameState == CoreShiftGameState.Title)
            {
                UpdateButtonHover();
                UpdateVolumeSlider();
                if (WasPressedThisFrame(Key.Enter) || WasPressedThisFrame(Key.NumpadEnter))
                    StartFromTitle();
                else
                    HandleUiButtonPress();
                return;
            }

            if (gameState == CoreShiftGameState.Results)
            {
                UpdateButtonHover();
                if (WasPressedThisFrame(Key.R) || WasPressedThisFrame(Key.Enter))
                    StartFreshRound();
                else
                    HandleUiButtonPress();
                return;
            }

            if (gameState == CoreShiftGameState.Paused)
            {
                UpdateButtonHover();
                if (WasPressedThisFrame(Key.P) || WasPressedThisFrame(Key.Escape) || WasPressedThisFrame(Key.Enter))
                    ResumeGame();
                else
                    HandleUiButtonPress();
                return;
            }

            UpdatePointerAndSelection();
            UpdateButtonHover();

            if (HandleUiButtonPress())
                return;

            if (WasPressedThisFrame(Key.P) || WasPressedThisFrame(Key.Escape))
            {
                PauseGame();
                return;
            }

            if (!inputArmed)
            {
                if (GameplayInputsAreReleased())
                    inputArmed = true;
                controlledMove = Vector2.zero;
                fireHeld = false;
                return;
            }

            ReadGameplayInput();
            UpdateActorVisualStates();
            UpdateHud(false);
        }

        private void LateUpdate()
        {
            UpdateCinematicCamera();
        }

        private void FixedUpdate()
        {
            if (gameState != CoreShiftGameState.Running && gameState != CoreShiftGameState.Tutorial)
                return;

            float dt = Time.fixedDeltaTime;
            if (gameState == CoreShiftGameState.Tutorial)
            {
                MoveActor(controlledActor, controlledMove, dt);
                if (pendingShiftActorId != 0)
                {
                    int requestedId = pendingShiftActorId;
                    pendingShiftActorId = 0;
                    TryTutorialPossession(requestedId);
                }

                UpdateActorVisualStates();
                UpdateHud(false);
                return;
            }

            if (activeTime >= balance.roundSeconds)
            {
                FinishRound(true);
                return;
            }

            float step = Mathf.Min(dt, balance.roundSeconds - (float)activeTime);
            double stepEnd = activeTime + step;
            SimulateExistingProjectiles(step, stepEnd);
            ApplyProjectileHits(stepEnd);

            if (controlledActor == null || !controlledActor.IsAlive)
            {
                FinishRound(false);
                return;
            }

            CoreShiftActor bodyAtStepStart = controlledActor;
            if (bodyAtStepStart != null && bodyAtStepStart.IsAlive)
            {
                bodyAtStepStart.SetEnergy(bodyAtStepStart.Energy - balance.controlledDrainPerSecond * step);
                if (bodyAtStepStart.Energy <= 0f)
                {
                    bodyAtStepStart.ReturnToPool();
                    controlledActor = null;
                    FinishRound(false);
                    return;
                }
            }

            activeTime = stepEnd;
            if (activeTime >= balance.roundSeconds)
            {
                FinishRound(true);
                return;
            }

            if (pendingShiftActorId != 0)
            {
                int requestedId = pendingShiftActorId;
                pendingShiftActorId = 0;
                TryRunningPossession(requestedId, activeTime);
            }

            if (gameState != CoreShiftGameState.Running || controlledActor == null)
                return;

            UpdateFrameAbilityState(activeTime);
            MoveActor(controlledActor, controlledMove, step);
            UpdateEnemyBrains(step, activeTime);

            if (fireHeld && pointerValid)
                FireFrom(controlledActor, pointerWorld - controlledActor.Position, activeTime);

            UpdateSpawning(activeTime);
            UpdateArenaEvent(activeTime);
            if (controlledActor == null || !controlledActor.IsAlive)
            {
                FinishRound(false);
                return;
            }
            UpdateActorVisualStates();
            UpdateHud(false);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && (gameState == CoreShiftGameState.Running || gameState == CoreShiftGameState.Tutorial))
                PauseGame();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (countershiftImpactGroup != null)
                DOTween.Kill(countershiftImpactGroup);
            for (int i = 0; i < buttonCount; i++)
            {
                if (buttons[i].Rect != null)
                    DOTween.Kill(buttons[i].Rect);
                if (buttons[i].Background != null)
                    DOTween.Kill(buttons[i].Background);
            }
            for (int i = 0; i < titleFramePreviewRects.Length; i++)
            {
                if (titleFramePreviewRects[i] != null)
                    DOTween.Kill(titleFramePreviewRects[i]);
                if (titleFramePreviewGroups[i] != null)
                    DOTween.Kill(titleFramePreviewGroups[i]);
            }
            DestroyRuntimeResources();
            if (runtimeUiBurstMaterial != null)
                Destroy(runtimeUiBurstMaterial);
            if (runtimeScreenOverlayMaterial != null)
                Destroy(runtimeScreenOverlayMaterial);
            if (runtimeVolumeProfile != null)
            {
                if (postProcessingVolume != null)
                    postProcessingVolume.profile = postProcessingVolume.sharedProfile;
                Destroy(runtimeVolumeProfile);
            }
        }

        private void EnsureSceneReferences()
        {
            gameCamera = worldCamera != null ? worldCamera : Camera.main;
            if (gameCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                gameCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            gameCamera.transform.position = new Vector3(0f, 0f, -10f);
            gameCamera.transform.rotation = Quaternion.identity;
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = balance.cameraHeight * 0.5f;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = UiInk;

            viewportFitter = viewportFitter != null ? viewportFitter : gameCamera.GetComponent<ViewportFitter>();
            if (viewportFitter == null)
                viewportFitter = gameCamera.gameObject.AddComponent<ViewportFitter>();
            viewportFitter.Configure(gameCamera, balance.arenaWidth + 2f, balance.arenaHeight + 2f);

            UniversalAdditionalCameraData cameraData = gameCamera.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData == null)
                cameraData = gameCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            if (postProcessingVolume != null)
                cameraData.volumeLayerMask |= 1 << postProcessingVolume.gameObject.layer;

            if (gameCamera.GetComponent<AudioListener>() == null)
                gameCamera.gameObject.AddComponent<AudioListener>();

            EnsureCinemachineRig();

            UnityEngine.Cursor.visible = true;
        }

        private void EnsureCinemachineRig()
        {
            CinemachineBrain brain = gameCamera.GetComponent<CinemachineBrain>();
            if (brain == null)
                brain = gameCamera.gameObject.AddComponent<CinemachineBrain>();
            brain.IgnoreTimeScale = true;

            CinemachineExternalImpulseListener listener = gameCamera.GetComponent<CinemachineExternalImpulseListener>();
            if (listener == null)
                listener = gameCamera.gameObject.AddComponent<CinemachineExternalImpulseListener>();
            listener.Gain = 1.15f;
            listener.Use2DDistance = true;

            if (cameraImpulseSource == null)
                cameraImpulseSource = gameCamera.GetComponent<CinemachineImpulseSource>();
            if (cameraImpulseSource == null)
                cameraImpulseSource = gameCamera.gameObject.AddComponent<CinemachineImpulseSource>();

            if (cinematicCamera == null)
            {
                GameObject cameraRig = new GameObject("CORE SHIFT | Cinemachine Main Camera");
                cameraRig.transform.SetParent(transform, false);
                cinematicCamera = cameraRig.AddComponent<CinemachineCamera>();
                LensSettings lens = cinematicCamera.Lens;
                lens.OrthographicSize = gameCamera.orthographicSize;
                cinematicCamera.Lens = lens;
            }

            if (cinematicTargetTransform == null)
                cinematicTargetTransform = cinematicCamera.Follow;
            if (cinematicTargetTransform == null)
            {
                GameObject targetObject = new GameObject("CORE SHIFT | Cinemachine Tracking Target");
                targetObject.transform.SetParent(transform, false);
                cinematicTargetTransform = targetObject.transform;
                cinematicCamera.Follow = cinematicTargetTransform;
            }

            CinemachineFollow follow = cinematicCamera.GetComponent<CinemachineFollow>();
            if (follow == null)
                follow = cinematicCamera.gameObject.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 0f, -10f);
            follow.TrackerSettings.PositionDamping = new Vector3(0.32f, 0.32f, 0f);

            cinematicTargetTransform.position = new Vector3(0f, 0f, 0f);
            cinematicCameraHome = cinematicTargetTransform.position;
        }

        private void EnsureRuntimeVolumeProfile()
        {
            if (postProcessingVolume == null || postProcessingVolume.sharedProfile == null)
                return;

            runtimeVolumeProfile = Instantiate(postProcessingVolume.sharedProfile);
            runtimeVolumeProfile.name = "CORE SHIFT Runtime Volume Profile";
            postProcessingVolume.profile = runtimeVolumeProfile;
            runtimeBloom = GetOrAddRuntimeVolumeComponent<Bloom>();
            runtimeVignette = GetOrAddRuntimeVolumeComponent<Vignette>();
            runtimeChromatic = GetOrAddRuntimeVolumeComponent<ChromaticAberration>();
            runtimeFilmGrain = GetOrAddRuntimeVolumeComponent<FilmGrain>();
            runtimeLensDistortion = GetOrAddRuntimeVolumeComponent<LensDistortion>();
            runtimeTonemapping = GetOrAddRuntimeVolumeComponent<Tonemapping>();
            runtimeColorAdjustments = GetOrAddRuntimeVolumeComponent<ColorAdjustments>();
            runtimeWhiteBalance = GetOrAddRuntimeVolumeComponent<WhiteBalance>();
        }

        private T GetOrAddRuntimeVolumeComponent<T>() where T : VolumeComponent
        {
            if (runtimeVolumeProfile.TryGet(out T component))
                return component;
            return runtimeVolumeProfile.Add<T>(true);
        }

        private void CreateRuntimeRoot()
        {
            runtimeRoot = new GameObject("CORE SHIFT Runtime");
            runtimeRoot.transform.SetParent(transform, false);
        }

        private void CreateMaterialsAndMeshes()
        {
            playerFillMaterial = CreateMaterial(UiLime);
            enemyFillMaterial = CreateMaterial(UiCoral);
            projectilePlayerMaterial = CreateMaterial(UiPaper);
            projectileEnemyMaterial = CreateMaterial(UiViolet);
            cyanLineMaterial = CreateLineMaterial(UiLime, 1.8f, 1.35f, 0.08f);
            goldLineMaterial = CreateLineMaterial(UiGold, 1.45f, 1.1f, 0.05f);
            magentaLineMaterial = CreateLineMaterial(UiCoral, 1.45f, 1.55f, 0.07f);
            whiteLineMaterial = CreateLineMaterial(UiPaper, 1.25f, 1.2f, 0.04f);
            orangeLineMaterial = CreateLineMaterial(UiCoral, 1.3f, 1.8f, 0.1f);
            gridLineMaterial = CreateLineMaterial(new Color32(18, 36, 58, 255), 0.45f, 0f, 0f);
            borderLineMaterial = CreateLineMaterial(new Color32(27, 94, 122, 255), 1.05f, 0.8f, 0.03f);
            if (spriteMaterialTemplate != null)
            {
                runtimeSpriteMaterial = new Material(spriteMaterialTemplate)
                {
                    name = "CORE SHIFT / Runtime Sprite Emission"
                };
            }

            Vector2[] lightPoints =
            {
                new Vector2(-0.36f, -0.34f), new Vector2(0f, -0.45f), new Vector2(0.36f, -0.34f),
                new Vector2(0.30f, 0.10f), new Vector2(0f, 0.52f), new Vector2(-0.30f, 0.10f)
            };
            Vector2[] heavyPoints =
            {
                new Vector2(-0.36f, -0.47f), new Vector2(0.36f, -0.47f), new Vector2(0.50f, -0.30f),
                new Vector2(0.50f, 0.27f), new Vector2(0.28f, 0.48f), new Vector2(-0.28f, 0.48f),
                new Vector2(-0.50f, 0.27f), new Vector2(-0.50f, -0.30f)
            };
            lightMesh = CreatePolygonMesh("Light Drone Shape", lightPoints);
            heavyMesh = CreatePolygonMesh("Heavy Chassis Shape", heavyPoints);
            projectileMesh = CreatePolygonMesh("Projectile Shape", new[]
            {
                new Vector2(0f, 0.16f), new Vector2(0.055f, -0.09f), new Vector2(-0.055f, -0.09f)
            });

            lightPoints = ClosePolygon(lightPoints);
            heavyPoints = ClosePolygon(heavyPoints);
            _lightOutlineCache = ToVector3(lightPoints, -0.015f);
            _heavyOutlineCache = ToVector3(heavyPoints, -0.015f);
        }

        private Vector3[] _lightOutlineCache;
        private Vector3[] _heavyOutlineCache;

        private void CreateArena()
        {
            GameObject arenaRoot = new GameObject("Arena Grid");
            arenaRoot.transform.SetParent(runtimeRoot.transform, false);

            if (arenaFloorSprite != null)
            {
                GameObject floorObject = new GameObject("Generated Cyberpunk Arena Floor");
                floorObject.transform.SetParent(arenaRoot.transform, false);
                floorObject.transform.position = new Vector3(0f, 0f, 1.1f);
                SpriteRenderer floorRenderer = floorObject.AddComponent<SpriteRenderer>();
                floorRenderer.sprite = arenaFloorSprite;
                floorRenderer.sharedMaterial = runtimeSpriteMaterial;
                floorRenderer.sortingOrder = -100;
                Vector2 floorSize = arenaFloorSprite.bounds.size;
                floorObject.transform.localScale = new Vector3(
                    (balance.arenaWidth + 2f) / Mathf.Max(0.01f, floorSize.x),
                    (balance.arenaHeight + 2f) / Mathf.Max(0.01f, floorSize.y),
                    1f);
            }

            float halfViewWidth = (balance.arenaWidth + 2f) * 0.5f;
            float halfViewHeight = (balance.arenaHeight + 2f) * 0.5f;
            float halfArenaWidth = balance.arenaWidth * 0.5f;
            float halfArenaHeight = balance.arenaHeight * 0.5f;

            for (int x = Mathf.CeilToInt(-halfViewWidth); x <= Mathf.FloorToInt(halfViewWidth); x++)
                CreateWorldLine(arenaRoot.transform, new Vector2(x, -halfViewHeight), new Vector2(x, halfViewHeight), gridLineMaterial, 0.012f, 0.7f);

            for (int y = Mathf.CeilToInt(-halfViewHeight); y <= Mathf.FloorToInt(halfViewHeight); y++)
                CreateWorldLine(arenaRoot.transform, new Vector2(-halfViewWidth, y), new Vector2(halfViewWidth, y), gridLineMaterial, 0.012f, 0.7f);

            CreateWorldLine(arenaRoot.transform, new Vector2(-halfArenaWidth, -halfArenaHeight), new Vector2(halfArenaWidth, -halfArenaHeight), borderLineMaterial, 0.06f, 0.5f);
            CreateWorldLine(arenaRoot.transform, new Vector2(halfArenaWidth, -halfArenaHeight), new Vector2(halfArenaWidth, halfArenaHeight), borderLineMaterial, 0.06f, 0.5f);
            CreateWorldLine(arenaRoot.transform, new Vector2(halfArenaWidth, halfArenaHeight), new Vector2(-halfArenaWidth, halfArenaHeight), borderLineMaterial, 0.06f, 0.5f);
            CreateWorldLine(arenaRoot.transform, new Vector2(-halfArenaWidth, halfArenaHeight), new Vector2(-halfArenaWidth, -halfArenaHeight), borderLineMaterial, 0.06f, 0.5f);
            arenaLines = arenaRoot.GetComponentsInChildren<LineRenderer>(true);
        }

        private void CreateCombatEffects()
        {
            GameObject effectsObject = new GameObject("Combat FX Pool");
            effectsObject.transform.SetParent(runtimeRoot.transform, false);
            combatFx = effectsObject.AddComponent<CoreShiftCombatFx>();
            combatFx.Initialize(effectsObject.transform, gameCamera, cyanLineMaterial, magentaLineMaterial, goldLineMaterial, cameraImpulseSource);
        }

        private void CreateActorPools()
        {
            int perType = Mathf.Max(1, balance.actorPoolPerType);
            lightActorPool = new CoreShiftActor[perType];
            heavyActorPool = new CoreShiftActor[perType];
            actors = new CoreShiftActor[perType * 2];
            int actorIndex = 0;

            for (int i = 0; i < perType; i++)
            {
                lightActorPool[i] = CreateActorPoolItem("Light", i);
                actors[actorIndex++] = lightActorPool[i];
            }

            for (int i = 0; i < perType; i++)
            {
                heavyActorPool[i] = CreateActorPoolItem("Heavy", i);
                actors[actorIndex++] = heavyActorPool[i];
            }
        }

        private CoreShiftActor CreateActorPoolItem(string poolName, int index)
        {
            GameObject actorObject = new GameObject(poolName + " Actor Pool " + (index + 1).ToString("00"));
            actorObject.transform.SetParent(runtimeRoot.transform, false);
            CoreShiftActor actor = actorObject.AddComponent<CoreShiftActor>();
            actor.Initialize(lightMesh, heavyMesh, lightRobotSprite, heavyRobotSprite, runtimeSpriteMaterial,
                _lightOutlineCache, _heavyOutlineCache,
                playerFillMaterial, enemyFillMaterial, cyanLineMaterial, goldLineMaterial,
                magentaLineMaterial, whiteLineMaterial, orangeLineMaterial);
            actor.SetPoolBodyType(poolName == "Heavy" ? RobotBodyType.Heavy : RobotBodyType.Light);
            return actor;
        }

        private void CreateProjectilePool()
        {
            int capacity = Mathf.Clamp(balance.projectilePoolSize, 1, HitBufferCapacity);
            projectiles = new CoreShiftProjectile[capacity];
            hitRecords = new HitRecord[capacity];

            for (int i = 0; i < capacity; i++)
            {
                GameObject projectileObject = new GameObject("Projectile Pool " + (i + 1).ToString("000"));
                projectileObject.transform.SetParent(runtimeRoot.transform, false);
                CoreShiftProjectile projectile = projectileObject.AddComponent<CoreShiftProjectile>();
                projectile.Initialize(projectileMesh, projectilePlayerMaterial, projectileEnemyMaterial,
                    cyanLineMaterial, magentaLineMaterial);
                projectiles[i] = projectile;
            }
        }

        private void CreateSpawnMarker()
        {
            GameObject markerObject = new GameObject("Pending Spawn Marker");
            markerObject.transform.SetParent(runtimeRoot.transform, false);
            pendingSpawnMarker = markerObject.AddComponent<LineRenderer>();
            pendingSpawnMarker.useWorldSpace = true;
            pendingSpawnMarker.loop = true;
            pendingSpawnMarker.positionCount = 24;
            pendingSpawnMarker.startWidth = 0.06f;
            pendingSpawnMarker.endWidth = 0.06f;
            pendingSpawnMarker.sharedMaterial = goldLineMaterial;
            pendingSpawnMarker.sortingOrder = 7;
            pendingSpawnMarker.startColor = Color.white;
            pendingSpawnMarker.endColor = Color.white;
            pendingSpawnMarker.enabled = false;
        }

        private void CreateArenaEventMarker()
        {
            GameObject markerObject = new GameObject("Arena Signal Event Marker");
            markerObject.transform.SetParent(runtimeRoot.transform, false);
            arenaEventMarker = markerObject.AddComponent<LineRenderer>();
            arenaEventMarker.useWorldSpace = true;
            arenaEventMarker.loop = true;
            arenaEventMarker.positionCount = ArenaEventMarkerSegments;
            arenaEventMarker.startWidth = 0.11f;
            arenaEventMarker.endWidth = 0.11f;
            arenaEventMarker.sharedMaterial = goldLineMaterial;
            arenaEventMarker.sortingOrder = 6;
            arenaEventMarker.alignment = LineAlignment.View;
            arenaEventMarker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arenaEventMarker.receiveShadows = false;
            arenaEventMarker.enabled = false;
        }

        private void CreateInterface()
        {
            GameObject canvasObject = new GameObject("CORE SHIFT Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            gameCanvas = canvasObject.GetComponent<Canvas>();
            gameCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            gameCanvas.worldCamera = gameCamera;
            gameCanvas.planeDistance = 1f;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = canvasObject.GetComponent<RectTransform>();

            hudPanel = CreatePanel("HUD", canvasRect, new Color(0f, 0f, 0f, 0f), false);
            titlePanel = CreatePanel("Title Screen", canvasRect, new Color(UiInk.r, UiInk.g, UiInk.b, 0.78f), true);
            tutorialPanel = CreatePanel("Tutorial Overlay", canvasRect, new Color(0f, 0f, 0f, 0f), false);
            pausePanel = CreatePanel("Pause Screen", canvasRect, new Color(17f / 255f, 18f / 255f, 20f / 255f, 0.86f), false);
            resultsPanel = CreatePanel("Results Screen", canvasRect, new Color(17f / 255f, 18f / 255f, 20f / 255f, 0.90f), false);

            CreateHud();
            CreateTitlePanel();
            CreateTutorialPanel();
            CreatePausePanel();
            CreateResultsPanel();
            CreateCountershiftImpact();
            CreateScreenOverlay();

            Canvas.ForceUpdateCanvases();
            TMP_Text[] textElements = gameCanvas.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < textElements.Length; i++)
            {
                if (textElements[i] != null)
                    textElements[i].ForceMeshUpdate();
            }
        }

        private void CreateSettingsPanel()
        {
            PanelSettings panelSettings = Resources.Load<PanelSettings>("CORE_SHIFT_UI/CORE SHIFT Panel Settings");
            VisualTreeAsset visualTree = Resources.Load<VisualTreeAsset>("CORE_SHIFT_UI/CORE SHIFT Settings");
            StyleSheet styleSheet = Resources.Load<StyleSheet>("CORE_SHIFT_UI/CORE SHIFT Settings Styles");
            if (panelSettings == null || visualTree == null || styleSheet == null)
            {
                Debug.LogError("CORE SHIFT UI Toolkit settings assets could not be loaded from Resources/CORE_SHIFT_UI.");
                return;
            }

            settingsPanel = gameObject.AddComponent<CoreShiftSettingsPanel>();
            settingsPanel.Configure(panelSettings, visualTree, styleSheet);
            settingsPanel.Closed += SaveSettings;
            settingsPanel.MasterVolumeChanged += SetMasterVolumeFromSettings;
            settingsPanel.PostFxChanged += SetPostFxIntensity;
            settingsPanel.RenderScaleChanged += SetRenderScale;
            settingsPanel.GraphicsPresetChanged += SetGraphicsPreset;
            settingsPanel.ReducedMotionChanged += SetReducedEffects;
            settingsPanel.FullscreenChanged += SetFullscreen;

            UniversalRenderPipelineAsset pipeline = GetActiveUniversalRenderPipeline();
            float renderScale = PlayerPrefs.GetFloat(RenderScalePreference, pipeline != null ? pipeline.renderScale : 1f);
            settingsPanel.SetInitialValues(
                audioSystem != null ? audioSystem.MasterVolume : 0.72f,
                postFxIntensity,
                renderScale,
                graphicsPreset,
                reducedEffects,
                Screen.fullScreen);
        }

        private void CreateHud()
        {
            Color white = HexColor("EDF6F2");
            GameObject frame = CreateSurface("Core Link", hudPanel.transform, new Vector2(0f, 1f), new Vector2(158f, -60f), new Vector2(272f, 96f), new Color(13f / 255f, 28f / 255f, 36f / 255f, 0.92f), "53F1D0");
            CreateText("Frame Label", frame.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(238f, 14f), 9, TextAlignmentOptions.Left, HexColor("8AA3A8")).text = "ACTIVE FRAME";
            bodyText = CreateText("Controlled Body", frame.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -27f), new Vector2(238f, 22f), 16, TextAlignmentOptions.Left, HexColor("53F1D0"));
            energyText = CreateText("Energy", frame.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -51f), new Vector2(238f, 16f), 10, TextAlignmentOptions.Left, white);
            energyFill = CreateEnergyBar(frame.transform);
            lowEnergyText = CreateText("Low Energy", frame.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -83f), new Vector2(238f, 12f), 8, TextAlignmentOptions.Left, HexColor("FFC85A"));
            lowEnergyText.text = string.Empty;

            GameObject timer = CreateSurface("Round Timer", hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(156f, 76f), new Color(13f / 255f, 28f / 255f, 36f / 255f, 0.94f), "FFC85A");
            CreateText("Timer Label", timer.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(132f, 14f), 9, TextAlignmentOptions.Center, HexColor("8AA3A8")).text = "TIME LEFT";
            timerText = CreateText("Round Timer Value", timer.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -29f), new Vector2(140f, 36f), 27, TextAlignmentOptions.Center, white);
            threatText = CreateText("Threat Phase", timer.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(140f, 12f), 8, TextAlignmentOptions.Center, HexColor("53F1D0"));

            arenaEventPanel = CreateSurface("Arena Event Banner", hudPanel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(360f, 30f), HexColor("101D2D"), "FF3366");
            arenaEventText = CreateText("Arena Event Callout", arenaEventPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(336f, 20f), 9, TextAlignmentOptions.Center, HexColor("FF6B8C"));
            arenaEventPanel.SetActive(false);

            GameObject score = CreateSurface("Run Score", hudPanel.transform, new Vector2(1f, 1f), new Vector2(-128f, -53f), new Vector2(232f, 84f), new Color(13f / 255f, 28f / 255f, 36f / 255f, 0.94f), "53F1D0");
            CreateText("Score Label", score.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -11f), new Vector2(128f, 14f), 9, TextAlignmentOptions.Left, HexColor("8AA3A8")).text = "RUN SCORE";
            scoreText = CreateText("Score Value", score.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -29f), new Vector2(126f, 34f), 24, TextAlignmentOptions.Left, white);
            countershiftText = CreateText("Countershift Count", score.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -64f), new Vector2(140f, 14f), 9, TextAlignmentOptions.Left, HexColor("FFC85A"));
            CreateButton("Pause", score, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(46f, 30f), UiAction.Pause, "II");

            GameObject target = CreateSurface("Targeting Feed", hudPanel.transform, new Vector2(0f, 0f), new Vector2(176f, 100f), new Vector2(336f, 72f), new Color(13f / 255f, 28f / 255f, 36f / 255f, 0.84f), "FFC85A");
            targetingHudPanel = target;
            CreateText("Target Eyebrow", target.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -9f), new Vector2(306f, 12f), 8, TextAlignmentOptions.Left, HexColor("8AA3A8")).text = "ENEMY TARGET";
            targetText = CreateText("Target", target.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -25f), new Vector2(306f, 38f), 10, TextAlignmentOptions.Left, HexColor("FFC85A"));
            targetingHudPanel.SetActive(false);

            GameObject takeover = CreateSurface("Takeover Status", hudPanel.transform, new Vector2(1f, 0f), new Vector2(-158f, 100f), new Vector2(300f, 54f), new Color(13f / 255f, 28f / 255f, 36f / 255f, 0.84f), "53F1D0");
            takeoverHudPanel = takeover;
            abilityText = CreateText("Possession Cooldown", takeover.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(276f, 22f), 11, TextAlignmentOptions.Center, HexColor("53F1D0"));
            takeoverHudPanel.SetActive(false);

            hintText = CreateText("Controls", hudPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(560f, 16f), 8, TextAlignmentOptions.Center, HexColor("A9C2CD"));
        }

        private void CreateTitlePanel()
        {
            CreateText("Title Eyebrow", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(78f, -108f), new Vector2(600f, 20f), 11, TextAlignmentOptions.Left, UiLime).text = "CORE // SHIFT     /     ARCADE PROTOCOL";
            titleCoreText = CreateText("Title Core", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(78f, -174f), new Vector2(620f, 86f), 72, TextAlignmentOptions.Left, UiPaper);
            titleCoreText.text = "TAKE THEIR";
            titleShiftText = CreateText("Title Shift", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(78f, -256f), new Vector2(620f, 86f), 72, TextAlignmentOptions.Left, UiPaper);
            titleShiftText.text = "FRAME.";
            titleStealText = CreateText("Title Steal", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(78f, -338f), new Vector2(620f, 86f), 72, TextAlignmentOptions.Left, UiLime);
            titleStealText.text = "STEAL THE";
            titleShotText = CreateText("Title Shot", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(78f, -420f), new Vector2(620f, 86f), 72, TextAlignmentOptions.Left, UiLime);
            titleShotText.text = "SHOT.";
            CreateText("Tagline", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -516f), new Vector2(610f, 24f), 14, TextAlignmentOptions.Left, UiPaper).text = "YOUR NEXT BODY IS YOUR NEXT WEAPON.";
            CreateText("Pitch", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -546f), new Vector2(610f, 28f), 12, TextAlignmentOptions.Left, UiCoral).text = "SHIFT OR SPACE TAKES CONTROL. STEAL THE SHOT ON TELEGRAPH.";
            CreateAccentRule("Hero Divider", titlePanel.transform, new Vector2(0f, 1f), new Vector2(80f, -590f), new Vector2(470f, 2f), UiCoral);
            CreateText("Hero Feature One", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -610f), new Vector2(540f, 18f), 10, TextAlignmentOptions.Left, UiPaper).text = "WASD / MOVE     ·     MOUSE / AIM + FIRE";
            CreateText("Hero Feature Two", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -632f), new Vector2(540f, 18f), 10, TextAlignmentOptions.Left, UiLime).text = "SHIFT / SPACE / CLAIM     ·     90 SECOND RUN";
            CreateText("Title Footer", titlePanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -680f), new Vector2(600f, 18f), 9, TextAlignmentOptions.Left, UiMuted).text = "GAME OFF 2026     /     SIGNAL HIJACK";

            GameObject protocol = CreateSurface("Run Protocol Panel", titlePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(345f, -20f), new Vector2(450f, 592f), HexColor("0D1C24"), "FFC85A");
            CreateText("Protocol Eyebrow", protocol.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -25f), new Vector2(386f, 18f), 10, TextAlignmentOptions.Left, HexColor("8AA3A8")).text = "RUN PROTOCOL   /   SOLO ARCADE";
            CreateText("Mission Headline", protocol.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -56f), new Vector2(386f, 38f), 26, TextAlignmentOptions.Left, HexColor("EDF6F2")).text = "SURVIVE THE SHIFT";
            CreateText("Mission Copy", protocol.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -101f), new Vector2(386f, 44f), 12, TextAlignmentOptions.Left, HexColor("B7C9C5")).text = "Survive 90 seconds. Light dashes; Heavy braces and fires a spread. Q triggers each frame's ability.";
            CreateText("Frame Roster Label", protocol.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -150f), new Vector2(386f, 14f), 9, TextAlignmentOptions.Left, HexColor("8AA3A8")).text = "AVAILABLE FRAMES   /   LIVE SIGNAL PREVIEW";
            CreateFramePreview(protocol.transform, 118f, "FRAME 01 / LIGHT", "INTERCEPTOR", lightRobotSprite, "53F1D0", 0, "Q DASH  /  RAPID FIRE");
            CreateFramePreview(protocol.transform, 324f, "FRAME 02 / HEAVY", "BASTION", heavyRobotSprite, "FFC85A", 1, "Q BRACE  /  SPREAD SHOT");

            CreateProtocolMetric(protocol.transform, "Run Duration", "90s", "DURATION", 91f, "53F1D0");
            CreateProtocolMetric(protocol.transform, "Frame Classes", "02", "FRAMES", 225f, "53F1D0");
            CreateProtocolMetric(protocol.transform, "Shift Bonus", "+50", "SHIFT BONUS", 359f, "FFC85A");

            CreateText("Objective Label", protocol.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -348f), new Vector2(386f, 18f), 9, TextAlignmentOptions.Left, HexColor("8AA3A8")).text = "CORE OBJECTIVE";
            CreateText("Objective Copy", protocol.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -370f), new Vector2(386f, 18f), 11, TextAlignmentOptions.Left, HexColor("EDF6F2")).text = "STEAL SHOTS. SURVIVE THE SHIFT.";
            CreateButton("Start Run", protocol, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -398f), new Vector2(386f, 58f), UiAction.Start, "START RUN    /    ENTER");

            CreateText("Settings Header", protocol.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -458f), new Vector2(386f, 16f), 9, TextAlignmentOptions.Left, HexColor("8AA3A8")).text = "ACCESSIBILITY + AUDIO";
            CreateMasterVolumeControl(protocol.transform);
            reducedEffectsButtonText = CreateButton("Reduced Visual Effects", protocol, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -532f), new Vector2(184f, 36f), UiAction.ToggleReducedEffects, "VISUALS: STANDARD");
            reducedEffectsButtonText.fontSize = 10;
            CreateButton("Advanced Settings", protocol, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(234f, -532f), new Vector2(184f, 36f), UiAction.Settings, "GRAPHICS + AUDIO");
        }

        private void CreateFramePreview(Transform parent, float centerX, string label, string frameName, Sprite art, string accentHex, int slot, string trait)
        {
            GameObject card = CreateSurface(frameName + " Frame Preview", parent, new Vector2(0f, 1f), new Vector2(centerX, -211f), new Vector2(184f, 106f), HexColor("142A32"), accentHex);
            CanvasGroup group = card.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;
            titleFramePreviewGroups[slot] = group;

            titleFramePreviewRects[slot] = card.GetComponent<RectTransform>();
            titleFramePreviewHomePositions[slot] = titleFramePreviewRects[slot].anchoredPosition;

            CreateText(frameName + " Preview Label", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(11f, -6f), new Vector2(160f, 14f), 8, TextAlignmentOptions.Left, HexColor("A9C2CD")).text = label;

            GameObject artworkObject = new GameObject(frameName + " Generated Artwork", typeof(RectTransform), typeof(Image));
            artworkObject.transform.SetParent(card.transform, false);
            RectTransform artworkRect = artworkObject.GetComponent<RectTransform>();
            artworkRect.anchorMin = new Vector2(0.5f, 0.5f);
            artworkRect.anchorMax = new Vector2(0.5f, 0.5f);
            artworkRect.pivot = new Vector2(0.5f, 0.5f);
            artworkRect.anchoredPosition = new Vector2(0f, 1f);
            artworkRect.sizeDelta = new Vector2(76f, 76f);
            Image artwork = artworkObject.GetComponent<Image>();
            artwork.sprite = art;
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;

            CreateText(frameName + " Preview Caption", card.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 5f), new Vector2(160f, 14f), 9, TextAlignmentOptions.Center, HexColor(accentHex)).text = frameName;
            CreateText(frameName + " Frame Trait", card.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(160f, 14f), 8, TextAlignmentOptions.Center, HexColor(accentHex)).text = trait;
        }

        private void AnimateTitleFramePreviews()
        {
            titleFramePreviewIdleActive = false;
            for (int i = 0; i < titleFramePreviewRects.Length; i++)
            {
                RectTransform preview = titleFramePreviewRects[i];
                CanvasGroup group = titleFramePreviewGroups[i];
                if (preview == null || group == null)
                    continue;

                DOTween.Kill(preview);
                DOTween.Kill(group);
                if (reducedEffects)
                {
                    preview.anchoredPosition = titleFramePreviewHomePositions[i];
                    preview.localRotation = Quaternion.identity;
                    preview.localScale = Vector3.one;
                    group.alpha = 1f;
                    titleFramePreviewIdleActive = true;
                    continue;
                }

                int slot = i;
                preview.anchoredPosition = titleFramePreviewHomePositions[i] + new Vector2(-18f, 0f);
                preview.localRotation = Quaternion.identity;
                preview.localScale = Vector3.one * 0.68f;
                group.alpha = 0f;
                Sequence entrance = DOTween.Sequence().SetUpdate(true);
                entrance.AppendInterval(i * 0.12f);
                entrance.Append(preview.DOAnchorPos(titleFramePreviewHomePositions[i], 0.42f).SetEase(Ease.OutCubic));
                entrance.Join(preview.DOScale(Vector3.one, 0.48f).SetEase(Ease.OutBack));
                entrance.Join(group.DOFade(1f, 0.3f));
                if (slot == titleFramePreviewRects.Length - 1)
                    entrance.OnComplete(() => titleFramePreviewIdleActive = true);
            }
        }

        private void UpdateTitleFramePreviewIdle()
        {
            if (!titleFramePreviewIdleActive || gameState != CoreShiftGameState.Title || reducedEffects)
                return;

            float time = Time.unscaledTime;
            for (int i = 0; i < titleFramePreviewRects.Length; i++)
            {
                RectTransform preview = titleFramePreviewRects[i];
                if (preview == null)
                    continue;

                float phase = time * 1.25f + i * 1.65f;
                preview.anchoredPosition = titleFramePreviewHomePositions[i] + new Vector2(0f, Mathf.Sin(phase) * 3.5f);
                preview.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 0.72f) * 1.15f);
            }
        }

        private Material GetRuntimeUiBurstMaterial()
        {
            if (runtimeUiBurstMaterial != null || uiBurstMaterial == null)
                return runtimeUiBurstMaterial;

            runtimeUiBurstMaterial = new Material(uiBurstMaterial)
            {
                name = "CORE SHIFT / Runtime Signal Shader"
            };
            if (runtimeUiBurstMaterial.HasProperty("_GlowColor"))
                runtimeUiBurstMaterial.SetColor("_GlowColor", UiCoral);
            if (runtimeUiBurstMaterial.HasProperty("_Glow"))
                runtimeUiBurstMaterial.SetFloat("_Glow", 1.8f);
            runtimeUiBurstMaterial.EnableKeyword("GLOW_ON");
            return runtimeUiBurstMaterial;
        }

        private Image CreateSignalSplat(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float alpha)
        {
            if (uiBurstSprite == null)
                return null;

            GameObject splatObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            splatObject.transform.SetParent(parent, false);
            RectTransform rect = splatObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = splatObject.GetComponent<Image>();
            image.sprite = uiBurstSprite;
            image.preserveAspect = true;
            image.color = new Color(UiCoral.r, UiCoral.g, UiCoral.b, alpha);
            image.material = GetRuntimeUiBurstMaterial();
            image.raycastTarget = false;
            return image;
        }

        private void CreateCountershiftImpact()
        {
            GameObject impact = new GameObject("Countershift Impact", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            impact.transform.SetParent(hudPanel.transform, false);
            countershiftImpactRoot = impact;
            countershiftImpactRect = impact.GetComponent<RectTransform>();
            countershiftImpactRect.anchorMin = new Vector2(0.5f, 0.5f);
            countershiftImpactRect.anchorMax = new Vector2(0.5f, 0.5f);
            countershiftImpactRect.pivot = new Vector2(0.5f, 0.5f);
            countershiftImpactRect.anchoredPosition = new Vector2(0f, 66f);
            countershiftImpactRect.sizeDelta = new Vector2(424f, 164f);

            Image image = impact.GetComponent<Image>();
            image.sprite = uiBurstSprite;
            image.preserveAspect = true;
            image.color = Color.white;
            image.material = GetRuntimeUiBurstMaterial();
            image.raycastTarget = false;
            countershiftImpactGroup = impact.GetComponent<CanvasGroup>();
            countershiftImpactGroup.blocksRaycasts = false;
            countershiftImpactGroup.interactable = false;

            countershiftImpactText = CreateText("Countershift Reward", impact.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 70f), 30f, TextAlignmentOptions.Center, UiInk);
            countershiftImpactText.text = "COUNTERSHIFT  /  +50";

            countershiftFeelPlayer = impact.AddComponent<MMF_Player>();
            if (countershiftFeelPlayer.Events == null)
            {
                countershiftFeelPlayer.Events = new MMFeedbacksEvents();
                countershiftFeelPlayer.Events.Initialization();
            }
            MMF_Scale scaleFeedback = (MMF_Scale)countershiftFeelPlayer.AddFeedback(typeof(MMF_Scale));
            scaleFeedback.AnimateScaleTarget = countershiftImpactText.transform;
            scaleFeedback.AnimateScaleDuration = 0.36f;
            scaleFeedback.RemapCurveZero = 0.68f;
            scaleFeedback.RemapCurveOne = 1.24f;
            countershiftFeelPlayer.Initialization();
            impact.SetActive(false);
        }

        private void CreateScreenOverlay()
        {
            if (screenOverlayMaterialTemplate == null)
                return;

            GameObject overlayObject = new GameObject("Cyberpunk Scanline Overlay", typeof(RectTransform), typeof(Image));
            overlayObject.transform.SetParent(canvasRect, false);
            overlayObject.transform.SetAsLastSibling();
            RectTransform rect = overlayObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            screenOverlayImage = overlayObject.GetComponent<Image>();
            screenOverlayImage.color = Color.white;
            screenOverlayImage.raycastTarget = false;
            runtimeScreenOverlayMaterial = new Material(screenOverlayMaterialTemplate)
            {
                name = "CORE SHIFT Runtime Screen Overlay"
            };
            screenOverlayImage.material = runtimeScreenOverlayMaterial;
        }

        private void ShowCountershiftImpact()
        {
            if (countershiftImpactRoot == null)
                return;

            TriggerScreenPulse(HexColor("53F1D0"), 0.72f);

            countershiftImpactRoot.SetActive(true);
            countershiftImpactGroup.DOKill();
            countershiftImpactGroup.alpha = 1f;
            countershiftImpactRect.localScale = reducedEffects ? Vector3.one : Vector3.one * 0.62f;
            if (!reducedEffects)
            {
                PrimeTween.Tween.Scale(countershiftImpactRect, Vector3.one, 0.32f, PrimeTween.Ease.OutBack, useUnscaledTime: true);
                countershiftFeelPlayer?.PlayFeedbacks();
                countershiftImpactGroup.DOFade(0f, 0.54f).SetDelay(0.25f).SetUpdate(true);
            }
            countershiftImpactExpiresAt = Time.unscaledTime + 0.86f;
        }

        private void UpdateCountershiftImpact()
        {
            if (countershiftImpactRoot != null && countershiftImpactRoot.activeSelf && Time.unscaledTime >= countershiftImpactExpiresAt)
                countershiftImpactRoot.SetActive(false);
        }

        private void CreateProtocolMetric(Transform parent, string name, string value, string label, float centerX, string accentHex)
        {
            GameObject metric = CreateSurface(name, parent, new Vector2(0f, 1f), new Vector2(centerX, -303f), new Vector2(116f, 72f), HexColor("142A32"), accentHex);
            CreateText(name + " Value", metric.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -9f), new Vector2(92f, 31f), 24, TextAlignmentOptions.Left, HexColor(accentHex)).text = value;
            CreateText(name + " Label", metric.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -43f), new Vector2(92f, 14f), 9, TextAlignmentOptions.Left, HexColor("A9C2CD")).text = label;
        }

        private void CreateMasterVolumeControl(Transform parent)
        {
            CreateText("Master Volume Label", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -476f), new Vector2(270f, 16f), 10, TextAlignmentOptions.Left, HexColor("A9C2CD")).text = "MASTER VOLUME";
            volumeValueText = CreateText("Master Volume Value", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(352f, -476f), new Vector2(66f, 16f), 10, TextAlignmentOptions.Right, HexColor("53F1D0"));
            GameObject trackObject = new GameObject("Master Volume Slider", typeof(RectTransform), typeof(Image));
            trackObject.transform.SetParent(parent, false);
            volumeSliderRect = trackObject.GetComponent<RectTransform>();
            volumeSliderRect.anchorMin = new Vector2(0f, 1f);
            volumeSliderRect.anchorMax = new Vector2(0f, 1f);
            volumeSliderRect.pivot = new Vector2(0f, 1f);
            volumeSliderRect.anchoredPosition = new Vector2(32f, -497f);
            volumeSliderRect.sizeDelta = new Vector2(386f, 7f);
            Image track = trackObject.GetComponent<Image>();
            track.color = new Color32(55, 55, 57, 255);
            track.raycastTarget = true;
            GameObject fillObject = new GameObject("Master Volume Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(trackObject.transform, false);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            volumeSliderFill = fillObject.GetComponent<Image>();
            volumeSliderFill.type = Image.Type.Filled;
            volumeSliderFill.fillMethod = Image.FillMethod.Horizontal;
            volumeSliderFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            volumeSliderFill.color = UiLime;
            volumeSliderFill.raycastTarget = false;
            UpdateVolumeDisplay(audioSystem != null ? audioSystem.MasterVolume : 0.72f);
        }

        private void CreateTutorialPanel()
        {
            tutorialPanel.GetComponent<Image>().color = new Color(UiInk.r, UiInk.g, UiInk.b, 0.12f);
            GameObject card = CreateSurface("Tutorial Briefing", tutorialPanel.transform, new Vector2(0f, 1f), new Vector2(288f, -158f), new Vector2(520f, 250f), HexColor("0D1C24"), "FFC85A");
            CreateText("Tutorial Eyebrow", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(476f, 14f), 9, TextAlignmentOptions.Left, HexColor("8AA3A8")).text = "FIELD TRAINING   /   LEARN THE SHIFT";
            CreateText("Tutorial Heading", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -39f), new Vector2(476f, 30f), 19, TextAlignmentOptions.Left, HexColor("EDF6F2")).text = "STEAL THE FRAME. STEAL THE SHOT.";
            tutorialText = CreateText("Tutorial Prompt", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(476f, 62f), 11, TextAlignmentOptions.Left, HexColor("FFC85A"));
            tutorialText.text = "SURVIVE 90 SECONDS BY STEALING FRESH FRAMES. AIM AT THE GOLD TARGET, THEN PRESS SHIFT / SPACE.\nTHE RED LINE IS ITS LOCKED SHOT: STEAL THAT FRAME TO FIRE A COUNTERSHOT.";
            CreateAccentRule("Tutorial Divider", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -19f), new Vector2(476f, 1f), HexColor("27434A"));
            CreateText("Frame Ability Lesson", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(476f, 24f), 10, TextAlignmentOptions.Left, HexColor("53F1D0")).text = "LIGHT: FAST SINGLE SHOTS + Q DASH   /   HEAVY: 3-WAY SPREAD + Q BRACE";
            CreateText("Tutorial Controls", card.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(476f, 14f), 8, TextAlignmentOptions.Center, HexColor("A9C2CD")).text = "WASD MOVE   •   MOUSE AIM   •   HOLD LMB FIRE   •   Q ABILITY IN RUN";
            GameObject key = CreateSurface("Takeover Keycap", card.transform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(150f, 28f), HexColor("142A32"), "53F1D0");
            CreateText("Takeover Keycap Label", key.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(136f, 18f), 8, TextAlignmentOptions.Center, HexColor("53F1D0")).text = "SHIFT  /  SPACE";
        }

        private void CreatePausePanel()
        {
            pausePanel.GetComponent<Image>().color = new Color(UiInk.r, UiInk.g, UiInk.b, 0.46f);
            GameObject card = CreateSurface("Pause Command Panel", pausePanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 430f), HexColor("0D1C24"), "53F1D0");
            CreateText("Pause Eyebrow", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(400f, 14f), 9, TextAlignmentOptions.Center, HexColor("8AA3A8")).text = "SYSTEM LINK   /   SUSPENDED";
            CreateText("Paused", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(400f, 50f), 32, TextAlignmentOptions.Center, HexColor("EDF6F2")).text = "PAUSED";
            CreateText("Pause Hint", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -101f), new Vector2(400f, 36f), 12, TextAlignmentOptions.Center, HexColor("B7C9C5")).text = "Arena frozen. Resume when you are ready.";
            CreateAccentRule("Pause Action Divider", card.transform, new Vector2(0.5f, 1f), new Vector2(-200f, -146f), new Vector2(400f, 1f), HexColor("27434A"));
            CreateButton("Resume", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 164f), new Vector2(400f, 48f), UiAction.Resume, "RESUME RUN    /    P");
            CreateButton("Retry", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 106f), new Vector2(400f, 48f), UiAction.Retry, "RESTART RUN");
            CreateButton("Pause settings", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-102f, 48f), new Vector2(184f, 42f), UiAction.Settings, "OPTIONS");
            CreateButton("Return to title", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(102f, 48f), new Vector2(184f, 42f), UiAction.MainMenu, "TITLE");
            CreateText("Pause Footnote", card.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(400f, 14f), 8, TextAlignmentOptions.Center, HexColor("728C98")).text = "PRESS P OR ESC TO RETURN TO THE ARENA";
        }

        private void CreateResultsPanel()
        {
            resultsPanel.GetComponent<Image>().color = new Color(UiInk.r, UiInk.g, UiInk.b, 0.48f);
            GameObject card = CreateSurface("Run Debrief Panel", resultsPanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 448f), new Color(13f / 255f, 28f / 255f, 36f / 255f, 0.92f), "FFC85A");
            CreateText("Results Eyebrow", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(430f, 14f), 9, TextAlignmentOptions.Center, HexColor("8AA3A8")).text = "RUN REPORT   /   CORE SHIFT";
            resultTitleText = CreateText("Result Title", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(430f, 52f), 32, TextAlignmentOptions.Center, HexColor("EDF6F2"));
            CreateAccentRule("Results Divider", card.transform, new Vector2(0.5f, 1f), new Vector2(-210f, -118f), new Vector2(420f, 1f), HexColor("27434A"));
            resultStatsText = CreateText("Result Stats", card.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -194f), new Vector2(420f, 152f), 14, TextAlignmentOptions.Center, HexColor("B7C9C5"));
            CreateButton("Retry Result", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(420f, 50f), UiAction.Retry, "PLAY AGAIN    /    ENTER");
            CreateButton("Title Result", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(420f, 44f), UiAction.MainMenu, "MAIN MENU");
        }

private TMP_Text CreateButton(string name, GameObject panel, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, UiAction action, string label)
{
    GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image));
    buttonObject.transform.SetParent(panel.transform, false);
    RectTransform rect = buttonObject.GetComponent<RectTransform>();
    rect.anchorMin = anchorMin;
    rect.anchorMax = anchorMax;
    rect.pivot = new Vector2(anchorMin.x, anchorMin.y);
    rect.anchoredPosition = position;
    rect.sizeDelta = size;

    bool primary = action == UiAction.Start || action == UiAction.Resume || action == UiAction.Retry;
    Image image = buttonObject.GetComponent<Image>();
    image.color = primary ? UiLime : UiRaised;
    Outline outlineEffect = buttonObject.AddComponent<Outline>();
    outlineEffect.effectColor = primary ? UiPaper : UiCoral;
    outlineEffect.effectDistance = new Vector2(2f, -2f);
    TMP_Text buttonText = CreateText(name + " Label", buttonObject.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(20f, 8f), Mathf.Min(16f, size.y * 0.38f), TextAlignmentOptions.Center, primary ? UiInk : UiPaper);
    buttonText.text = label;
    if (uiDisplayFont != null)
        buttonText.font = uiDisplayFont;
    buttonText.fontStyle = FontStyles.Bold;
    buttonText.characterSpacing = 1.1f;

    if (buttonCount < buttons.Length)
        buttons[buttonCount++] = new ButtonEntry { Rect = rect, Parent = panel, Background = image, Action = action, Hovered = false };
    return buttonText;
}

        private GameObject CreatePanel(string name, Transform parent, Color color, bool active)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = ApplyUiSurfaceColor(color);
            panel.GetComponent<Image>().raycastTarget = false;
            panel.SetActive(active);
            return panel;
        }

private GameObject CreateSurface(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color, string accentHex)
{
    GameObject surface = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
    surface.transform.SetParent(parent, false);
    RectTransform rect = surface.GetComponent<RectTransform>();
    rect.anchorMin = anchor;
    rect.anchorMax = anchor;
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.anchoredPosition = position;
    rect.sizeDelta = size;
    Image image = surface.GetComponent<Image>();
    image.color = ApplyUiSurfaceColor(color);
    image.raycastTarget = false;
    Outline outline = surface.GetComponent<Outline>();
    Color accent = ApplyUiTextColor(HexColor(accentHex));
    outline.effectColor = new Color(accent.r, accent.g, accent.b, 0.38f);
    outline.effectDistance = new Vector2(1f, -1f);
    CreateAccentRule(name + " Accent", surface.transform, new Vector2(0f, 1f), Vector2.zero, new Vector2(46f, 3f), accent);
    return surface;
}

private void CreateAccentRule(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
{
    GameObject rule = new GameObject(name, typeof(RectTransform), typeof(Image));
    rule.transform.SetParent(parent, false);
    RectTransform rect = rule.GetComponent<RectTransform>();
    rect.anchorMin = anchor;
    rect.anchorMax = anchor;
    rect.pivot = new Vector2(0f, 1f);
    rect.anchoredPosition = position;
    rect.sizeDelta = size;
    Image image = rule.GetComponent<Image>();
    image.color = ApplyUiTextColor(color);
    image.raycastTarget = false;
}


        private TMP_Text CreateText(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment, Color color)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null)
                text.font = TMP_Settings.defaultFontAsset;
            if (text.font == null)
                text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (uiDisplayFont != null && fontSize >= 22f)
            {
                text.font = uiDisplayFont;
                text.fontStyle = FontStyles.Bold;
                text.characterSpacing = 0.35f;
            }
            text.fontSize = fontSize;
            text.color = ApplyUiTextColor(color);
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

private Image CreateEnergyBar(Transform parent)
{
    GameObject backgroundObject = new GameObject("Energy Bar Background", typeof(RectTransform), typeof(Image));
    backgroundObject.transform.SetParent(parent, false);
    RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
    backgroundRect.anchorMin = new Vector2(0f, 1f);
    backgroundRect.anchorMax = new Vector2(0f, 1f);
    backgroundRect.pivot = new Vector2(0f, 1f);
            backgroundRect.anchoredPosition = new Vector2(16f, -70f);
            backgroundRect.sizeDelta = new Vector2(238f, 5f);
    backgroundObject.GetComponent<Image>().color = new Color32(55, 55, 57, 255);

    GameObject fillObject = new GameObject("Energy Bar Fill", typeof(RectTransform), typeof(Image));
    fillObject.transform.SetParent(backgroundObject.transform, false);
    RectTransform fillRect = fillObject.GetComponent<RectTransform>();
    fillRect.anchorMin = Vector2.zero;
    fillRect.anchorMax = Vector2.one;
    fillRect.offsetMin = Vector2.zero;
    fillRect.offsetMax = Vector2.zero;
    Image fill = fillObject.GetComponent<Image>();
    fill.type = Image.Type.Filled;
    fill.fillMethod = Image.FillMethod.Horizontal;
    fill.fillOrigin = (int)Image.OriginHorizontal.Left;
    fill.color = UiLime;
    fill.raycastTarget = false;
    return fill;
}

        private void StartTutorial()
        {
            ClearInput();
            inputArmed = false;
            audioSystem.PlayUIConfirm();
            audioSystem.PlayMusic();
            audioSystem.PlayTutorialVoice();
            audioSystem.SetLowEnergyState(false);
            ResetWorld();
            activeTime = 0d;
            nextPossessionAt = 0d;
            playerProtectedUntil = 0d;
            score = 0;
            eliminations = 0;
            possessions = 0;
            countershifts = 0;
            newBestScore = false;
            roundCompleted = false;
            statusMessage = string.Empty;
            guidedRunTips = false;

            controlledActor = SpawnActor(RobotBodyType.Light, CoreShiftTeam.Player, new Vector2(0f, -5f), 0d);
            CoreShiftActor tutorialTarget = SpawnActor(RobotBodyType.Light, CoreShiftTeam.Enemy, new Vector2(0f, 1f), 0d);
            if (tutorialTarget != null && controlledActor != null)
            {
                Vector2 tutorialAim = controlledActor.Position - tutorialTarget.Position;
                tutorialTarget.SetTelegraph(true, tutorialAim, tutorialAim.magnitude);
            }
            selectedActorId = 0;
            pendingShiftActorId = 0;
            SetState(CoreShiftGameState.Tutorial);
            UpdateHud(true);
        }

        private void StartFreshRound()
        {
            ClearInput();
            audioSystem.PlayUIConfirm();
            audioSystem.PlayMusic();
            audioSystem.PlayArenaStartVoice();
            audioSystem.SetLowEnergyState(false);
            ResetWorld();
            activeTime = 0d;
            nextPossessionAt = 0d;
            playerProtectedUntil = 0d;
            score = 0;
            eliminations = 0;
            possessions = 0;
            countershifts = 0;
            newBestScore = false;
            roundCompleted = false;
            statusMessage = string.Empty;
            guidedRunTips = false;
            controlledActor = SpawnActor(RobotBodyType.Light, CoreShiftTeam.Player, new Vector2(0f, -5f), 0d);
            InitializeRoundSpawns();
            SetState(CoreShiftGameState.Running);
            inputArmed = false;
            UpdateHud(true);
        }

        private void StartFromTitle()
        {
            if (tutorialCompletedThisSession)
                StartFreshRound();
            else
                StartTutorial();
        }

        private void BeginRoundFromTutorial(CoreShiftActor transferredActor, bool trainingCountershift, Vector2 trainingAim)
        {
            if (transferredActor == null || !transferredActor.IsAlive)
                return;

            ResetWorldExcept(transferredActor);
            tutorialCompletedThisSession = true;
            audioSystem.PlayArenaStartVoice();
            audioSystem.SetLowEnergyState(false);
            controlledActor = transferredActor;
            transferredActor.ChangeTeam(CoreShiftTeam.Player);
            transferredActor.SetEnergy(balance.maxEnergy);
            transferredActor.NextFireAt = 0d;
            transferredActor.NextAiAttackAt = 0d;
            transferredActor.AiFireAt = 0d;
            transferredActor.SetTelegraph(false, transferredActor.Facing);
            transferredActor.transform.position = new Vector2(0f, -5f);
            transferredActor.SetFacing(Vector2.up);

            activeTime = 0d;
            nextPossessionAt = 0d;
            playerProtectedUntil = 0d;
            score = 0;
            eliminations = 0;
            possessions = 0;
            countershifts = 0;
            newBestScore = false;
            roundCompleted = false;
            InitializeRoundSpawns();
            guidedRunTips = true;
            SetState(CoreShiftGameState.Running);
            inputArmed = false;
            statusMessage = string.Empty;
            statusMessageUntil = 0d;
            UpdateHud(true);

            if (trainingCountershift && FireFrom(transferredActor, trainingAim, activeTime))
            {
                audioSystem.PlayCountershift();
                ShowCountershiftImpact();
                combatFx?.ShowCallout(transferredActor.Position, "TRAINING COUNTERSHIFT", HexColor("53F1D0"));
                ShowStatus("COUNTERSHIFT TRAINING // +50 IN LIVE RUNS", 1.5d);
            }
            else
            {
                combatFx?.ShowCallout(transferredActor.Position, "CORE SHIFT", HexColor("53F1D0"));
                ShowStatus("FRAME CLAIMED // HOLD LMB TO FIRE", 1.2d);
            }
        }

        private void InitializeRoundSpawns()
        {
            controlledActor.SetEnergy(balance.maxEnergy);
            controlledActor.NextFireAt = 0d;
            controlledActor.transform.position = new Vector2(0f, -5f);
            controlledActor.SetFacing(Vector2.up);

            SpawnActor(RobotBodyType.Light, CoreShiftTeam.Enemy, new Vector2(-8f, 3f), balance.light.aiAttackPeriod);
            SpawnActor(RobotBodyType.Light, CoreShiftTeam.Enemy, new Vector2(8f, 3f), balance.light.aiAttackPeriod);
            SpawnActor(RobotBodyType.Heavy, CoreShiftTeam.Enemy, new Vector2(0f, 6f), balance.heavy.aiAttackPeriod);

            spawnPatternIndex = 0;
            spawnPointCursor = 0;
            hasPendingSpawn = false;
            nextSpawnAt = 3d;
            nextSpawnAllowedAt = 0d;
            BuildSpawnPoints();
            SetSpawnMarkerVisible(false);
            ResetFrameAbilities();
            InitializeArenaEvents();
        }

        private void ResetWorld()
        {
            for (int i = 0; actors != null && i < actors.Length; i++)
            {
                if (actors[i] != null && actors[i].IsAlive)
                    actors[i].ReturnToPool();
            }

            for (int i = 0; projectiles != null && i < projectiles.Length; i++)
            {
                if (projectiles[i] != null && projectiles[i].IsActive)
                    projectiles[i].ReturnToPool();
            }

            controlledActor = null;
            selectedActorId = 0;
            pendingShiftActorId = 0;
            controlledMove = Vector2.zero;
            fireHeld = false;
            activeTime = 0d;
            nextPossessionAt = 0d;
            playerProtectedUntil = 0d;
            hasPendingSpawn = false;
            spawnPatternIndex = 0;
            nextSpawnAt = 0d;
            SetSpawnMarkerVisible(false);
            ResetFrameAbilities();
            InitializeArenaEvents();
            guidedRunTips = false;
        }

        private void ResetWorldExcept(CoreShiftActor keepActor)
        {
            for (int i = 0; i < actors.Length; i++)
            {
                CoreShiftActor actor = actors[i];
                if (actor != null && actor.IsAlive && actor != keepActor)
                    actor.ReturnToPool();
            }

            for (int i = 0; i < projectiles.Length; i++)
            {
                if (projectiles[i] != null && projectiles[i].IsActive)
                    projectiles[i].ReturnToPool();
            }

            selectedActorId = 0;
            pendingShiftActorId = 0;
            controlledMove = Vector2.zero;
            fireHeld = false;
            activeTime = 0d;
            hasPendingSpawn = false;
            SetSpawnMarkerVisible(false);
            ResetFrameAbilities();
        }

        private CoreShiftActor SpawnActor(RobotBodyType bodyType, CoreShiftTeam team, Vector2 position, double firstAiAttackDelay)
        {
            CoreShiftActor[] pool = bodyType == RobotBodyType.Heavy ? heavyActorPool : lightActorPool;
            for (int i = 0; i < pool.Length; i++)
            {
                CoreShiftActor actor = pool[i];
                if (actor.IsAlive)
                    continue;

                int actorId = nextActorId++;
                actor.BeginLife(actorId, bodyType, team, position, balance.maxEnergy, 0d);
                actor.NextAiAttackAt = team == CoreShiftTeam.Enemy ? activeTime + firstAiAttackDelay : 0d;
                combatFx?.Spawn(position, team);
                audioSystem?.PlaySpawn();
                return actor;
            }

            return null;
        }

        private void TryTutorialPossession(int requestedActorId)
        {
            CoreShiftActor target = FindActor(requestedActorId);
            if (target == null || target.Team != CoreShiftTeam.Enemy)
            {
                ShowStatus("NO VALID TARGET", 1d);
                return;
            }

            CoreShiftActor previous = controlledActor;
            target.ChangeTeam(CoreShiftTeam.Player);
            target.TriggerShift();
            combatFx?.Shift(previous != null ? previous.Position : target.Position, target.Position);
            TriggerScreenPulse(HexColor("53F1D0"), 0.68f);
            controlledActor = target;
            audioSystem.PlayTransfer();
            if (previous != null)
                previous.ReturnToPool();

            Vector2 counterAim = pointerValid ? pointerWorld - target.Position : target.Facing;
            bool trainingCountershift = target.IsTelegraphing;
            target.SetTelegraph(false, target.Facing);
            target.AiFireAt = 0d;
            target.NextAiAttackAt = 0d;
            BeginRoundFromTutorial(target, trainingCountershift, counterAim);
        }

        private void TryRunningPossession(int requestedActorId, double now)
        {
            CoreShiftActor target = FindActor(requestedActorId);
            if (target == null || target.Team != CoreShiftTeam.Enemy)
            {
                ShowStatus("TARGET LOST", 0.8d);
                return;
            }

            if (now < nextPossessionAt)
            {
                ShowStatus("SHIFT RECHARGING", 0.55d);
                return;
            }

            bool countershift = target.IsTelegraphing;
            CoreShiftActor previous = controlledActor;
            target.ChangeTeam(CoreShiftTeam.Player);
            target.TriggerShift();
            combatFx?.Shift(previous != null ? previous.Position : target.Position, target.Position);
            TriggerScreenPulse(HexColor("53F1D0"), 0.68f);
            target.SetTelegraph(false, target.Facing);
            target.AiFireAt = 0d;
            target.NextAiAttackAt = 0d;
            controlledActor = target;
            audioSystem.PlayTransfer();
            playerProtectedUntil = System.Math.Max(playerProtectedUntil, now + balance.possessionProtection);
            nextPossessionAt = now + balance.possessionCooldown;
            possessions++;

            if (previous != null && previous != target)
                previous.ReturnToPool();

            if (countershift)
            {
                Vector2 counterAim = pointerValid ? pointerWorld - target.Position : target.Facing;
                target.SetFacing(counterAim);
                if (FireFrom(target, counterAim, now))
                {
                    audioSystem.PlayCountershift();
                    countershifts++;
                    score += 50;
                    ShowCountershiftImpact();
                    combatFx?.ShowCallout(target.Position, "COUNTERSHIFT  +50", HexColor("53F1D0"));
                    ShowStatus("COUNTERSHIFT  /  +50", 0.9d);
                    return;
                }
            }

            audioSystem.PlayCoreShiftVoice();
            combatFx?.ShowCallout(target.Position, "CORE SHIFT", HexColor("53F1D0"));
            ShowStatus("CORE SHIFT", 0.75d);
        }

        private void ReadGameplayInput()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            controlledMove = Vector2.zero;
            fireHeld = false;

            if (keyboard != null)
            {
                float x = 0f;
                float y = 0f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;
                controlledMove = Vector2.ClampMagnitude(new Vector2(x, y), 1f);

                bool possessionPressed = keyboard.leftShiftKey.wasPressedThisFrame ||
                                         keyboard.rightShiftKey.wasPressedThisFrame ||
                                         keyboard.spaceKey.wasPressedThisFrame;
                if (possessionPressed)
                {
                    if (selectedActorId != 0)
                        pendingShiftActorId = selectedActorId;
                    else
                        ShowStatus("AIM AT A ROBOT", 0.55d);
                }

                if (keyboard.qKey.wasPressedThisFrame && gameState == CoreShiftGameState.Running && pendingShiftActorId == 0)
                    TryActivateFrameAbility();
            }

            if (mouse != null && pointerValid)
                fireHeld = mouse.leftButton.isPressed;
        }

        private void TryActivateFrameAbility()
        {
            if (controlledActor == null || !controlledActor.IsAlive)
                return;

            if (activeTime < nextFrameAbilityAt)
            {
                ShowStatus("FRAME ABILITY RECHARGING", 0.7d);
                return;
            }

            nextFrameAbilityAt = activeTime + balance.frameAbilityCooldown;
            if (controlledActor.BodyType == RobotBodyType.Light)
            {
                Vector2 direction = controlledMove.sqrMagnitude > 0.01f
                    ? controlledMove.normalized
                    : pointerValid ? pointerWorld - controlledActor.Position : controlledActor.Facing;
                if (direction.sqrMagnitude < 0.0001f)
                    direction = controlledActor.Facing;

                frameDashDirection = direction.normalized;
                dashActorId = controlledActor.ActorId;
                frameDashEndsAt = activeTime + balance.lightDashDuration;
                if (bracedActorId != 0)
                    FindActor(bracedActorId)?.SetBracing(false);
                bracedActorId = 0;
                controlledActor.TriggerShift();
                TriggerScreenPulse(HexColor("53F1D0"), 0.28f);
                ShowStatus("LIGHT BURST // Q DASH", 0.9d);
                return;
            }

            dashActorId = 0;
            frameDashEndsAt = 0d;
            bracedActorId = controlledActor.ActorId;
            frameBraceEndsAt = activeTime + balance.heavyBraceDuration;
            controlledActor.SetBracing(true);
            controlledActor.TriggerShift();
            TriggerScreenPulse(HexColor("FFD166"), 0.22f);
            ShowStatus("HEAVY BULWARK // DAMAGE REDUCED", 0.9d);
        }

        private void UpdateFrameAbilityState(double now)
        {
            if (dashActorId != 0 && now >= frameDashEndsAt)
                dashActorId = 0;

            if (bracedActorId != 0 && now >= frameBraceEndsAt)
            {
                FindActor(bracedActorId)?.SetBracing(false);
                bracedActorId = 0;
            }
        }

        private void ResetFrameAbilities()
        {
            if (bracedActorId != 0)
                FindActor(bracedActorId)?.SetBracing(false);

            nextFrameAbilityAt = 0d;
            frameDashEndsAt = 0d;
            frameBraceEndsAt = 0d;
            dashActorId = 0;
            bracedActorId = 0;
            frameDashDirection = Vector2.zero;
        }

        private void UpdatePointerAndSelection()
        {
            pointerValid = false;
            selectedActorId = 0;
            Mouse mouse = Mouse.current;
            if (mouse != null && viewportFitter != null)
            {
                Vector2 screenPosition = mouse.position.ReadValue();
                if (viewportFitter.ContainsScreenPoint(screenPosition))
                {
                    pointerWorld = viewportFitter.ScreenToWorld(screenPosition);
                    pointerValid = true;
                    selectedActorId = SelectTarget(pointerWorld);
                }
            }

            if (gameState != CoreShiftGameState.Tutorial && gameState != CoreShiftGameState.Running)
                selectedActorId = 0;
        }

        private int SelectTarget(Vector2 position)
        {
            float radiusSquared = balance.cursorRadius * balance.cursorRadius;
            float bestDistanceSquared = radiusSquared;
            int bestActorId = 0;

            for (int i = 0; actors != null && i < actors.Length; i++)
            {
                CoreShiftActor actor = actors[i];
                if (actor == null || !actor.IsAlive || actor.Team != CoreShiftTeam.Enemy)
                    continue;

                float distanceSquared = (actor.Position - position).sqrMagnitude;
                if (distanceSquared > radiusSquared)
                    continue;

                if (distanceSquared < bestDistanceSquared - PointerTieEpsilon ||
                    (Mathf.Abs(distanceSquared - bestDistanceSquared) <= PointerTieEpsilon && (bestActorId == 0 || actor.ActorId < bestActorId)))
                {
                    bestDistanceSquared = distanceSquared;
                    bestActorId = actor.ActorId;
                }
            }

            return bestActorId;
        }

        private void UpdateActorVisualStates()
        {
            for (int i = 0; actors != null && i < actors.Length; i++)
            {
                CoreShiftActor actor = actors[i];
                if (actor == null || !actor.IsAlive)
                    continue;

                actor.SetVisualState(actor == controlledActor, actor.ActorId == selectedActorId);
            }
        }

        private void MoveActor(CoreShiftActor actor, Vector2 move, float dt)
        {
            if (actor == null || !actor.IsAlive)
                return;

            CoreShiftBalance.RobotTuning tuning = balance.GetTuning(actor.BodyType);
            float moveSpeed = tuning.moveSpeed;
            if (actor == controlledActor && actor.ActorId == dashActorId && activeTime < frameDashEndsAt)
            {
                move = frameDashDirection;
                moveSpeed = balance.lightDashSpeed;
            }

            Vector2 next = actor.Position + move * moveSpeed * dt;
            float radius = tuning.collisionRadius;
            float maxX = balance.arenaWidth * 0.5f - radius;
            float maxY = balance.arenaHeight * 0.5f - radius;
            next.x = Mathf.Clamp(next.x, -maxX, maxX);
            next.y = Mathf.Clamp(next.y, -maxY, maxY);
            actor.transform.position = next;

            if (move.sqrMagnitude > 0.001f)
                combatFx?.MovementTrail(actor.ActorId, next, move, actor.Team, actor.BodyType);

            if (actor == controlledActor && pointerValid)
                actor.SetFacing(pointerWorld - next);
            else if (move.sqrMagnitude > 0.001f)
                actor.SetFacing(move);
        }

        private void UpdateEnemyBrains(float dt, double now)
        {
            if (controlledActor == null || !controlledActor.IsAlive)
                return;

            Vector2 playerPosition = controlledActor.Position;
            for (int i = 0; i < actors.Length; i++)
            {
                CoreShiftActor enemy = actors[i];
                if (enemy == null || !enemy.IsAlive || enemy.Team != CoreShiftTeam.Enemy)
                    continue;

                CoreShiftBalance.RobotTuning tuning = balance.GetTuning(enemy.BodyType);
                double scaledAttackPeriod = tuning.aiAttackPeriod * GetAiAttackPeriodMultiplier(now);
                Vector2 toPlayer = playerPosition - enemy.Position;
                float distance = toPlayer.magnitude;
                Vector2 direction = distance > 0.001f ? toPlayer / distance : Vector2.up;
                enemy.SetFacing(direction);

                if (enemy.IsTelegraphing)
                {
                    enemy.SetTelegraph(true, enemy.AiAimDirection, distance);
                    if (now >= enemy.AiFireAt)
                    {
                        Vector2 attackDirection = enemy.AiAimDirection;
                        enemy.SetTelegraph(false, attackDirection);
                        FireFrom(enemy, attackDirection, now);
                    }
                }
                else if (now >= enemy.NextAiAttackAt)
                {
                    enemy.AiFireAt = now + tuning.aiTelegraph;
                    enemy.NextAiAttackAt = now + scaledAttackPeriod;
                    enemy.SetTelegraph(true, direction, distance);
                    if (distance < 8f)
                    {
                        audioSystem.PlayWarning();
                        audioSystem.PlayThreatVoice();
                    }
                }

                if (enemy.IsTelegraphing)
                    continue;

                Vector2 movement = Vector2.zero;
                if (distance > tuning.aiPreferredRange + 0.4f)
                    movement = direction;
                else if (distance < tuning.aiPreferredRange - 0.4f)
                    movement = -direction;
                else if (tuning.aiOrbitSpeedFraction > 0f)
                {
                    float orbitSign = (enemy.ActorId & 1) == 0 ? 1f : -1f;
                    movement = new Vector2(-direction.y, direction.x) * tuning.aiOrbitSpeedFraction * orbitSign;
                }

                MoveActor(enemy, movement, dt);
            }
        }

        private float GetAiAttackPeriodMultiplier(double now)
        {
            if (now < 30d)
                return 1f;
            if (now < 60d)
                return balance.phaseTwoAttackPeriodMultiplier;
            return balance.phaseThreeAttackPeriodMultiplier;
        }

        private bool FireFrom(CoreShiftActor actor, Vector2 aim, double now)
        {
            if (actor == null || !actor.IsAlive)
                return false;

            CoreShiftBalance.RobotTuning tuning = balance.GetTuning(actor.BodyType);
            if (now + 0.000001d < actor.NextFireAt)
                return false;

            int projectileCount = actor.BodyType == RobotBodyType.Heavy ? 3 : 1;
            int freeCount = 0;
            for (int i = 0; i < projectiles.Length && freeCount < projectileCount; i++)
            {
                if (!projectiles[i].IsActive)
                    reservedFireSlots[freeCount++] = i;
            }

            if (freeCount < projectileCount)
                return false;

            if (aim.sqrMagnitude < 0.0001f)
                aim = actor.Facing;
            aim.Normalize();
            actor.NextFireAt = now + tuning.fireInterval;
            actor.TriggerShot();
            bool overdrive = actor.Team == CoreShiftTeam.Player && now < weaponOverdriveUntil;
            float damageMultiplier = overdrive ? balance.weaponOverdriveDamageMultiplier : 1f;
            float splashMultiplier = actor.BodyType == RobotBodyType.Heavy
                ? balance.heavyBlastDamageMultiplier * (overdrive ? balance.weaponOverdriveSplashMultiplier : 1f)
                : 0f;
            float splashRadius = actor.BodyType == RobotBodyType.Heavy ? balance.heavyBlastRadius : 0f;

            for (int i = 0; i < projectileCount; i++)
            {
                float angle = projectileCount == 1 ? 0f : (i - 1) * CoreShiftBalance.HeavySpreadAngleDegrees;
                Vector2 direction = Rotate(aim, angle);
                Vector2 start = actor.Position + direction * (tuning.collisionRadius + 0.12f);
                projectiles[reservedFireSlots[i]].Fire(actor.ActorId, actor.Team, start, direction,
                    tuning.projectileDamage * damageMultiplier, tuning.projectileSpeed, now + tuning.projectileLifetime, nextShotId++,
                    splashRadius, splashMultiplier);
                combatFx?.Muzzle(start, direction, actor.Team, actor.BodyType,
                    actor.Team == CoreShiftTeam.Player ? cyanLineMaterial : magentaLineMaterial, overdrive);
            }

            audioSystem.PlayShot(actor.BodyType);

            return true;
        }

        private void SimulateExistingProjectiles(float dt, double now)
        {
            int hitCount = 0;
            float halfWidth = balance.arenaWidth * 0.5f;
            float halfHeight = balance.arenaHeight * 0.5f;

            for (int i = 0; i < projectiles.Length; i++)
            {
                CoreShiftProjectile projectile = projectiles[i];
                if (!projectile.IsActive || projectile.PendingReturn)
                    continue;

                if (now >= projectile.ExpiresAt)
                {
                    projectile.MarkForReturn(0);
                    continue;
                }

                Vector2 from = projectile.Position;
                Vector2 to = from + projectile.Direction * projectile.Speed * dt;
                float wallTime = FindWallFraction(from, to, halfWidth, halfHeight);
                float closestTime = wallTime;
                int closestActorId = 0;

                for (int actorIndex = 0; actorIndex < actors.Length; actorIndex++)
                {
                    CoreShiftActor target = actors[actorIndex];
                    if (target == null || !target.IsAlive || target.ActorId == projectile.OriginActorId || target.Team == projectile.TeamAtFire)
                        continue;

                    CoreShiftBalance.RobotTuning targetTuning = balance.GetTuning(target.BodyType);
                    float combinedRadius = targetTuning.collisionRadius + 0.06f;
                    if (!SegmentCircleFraction(from, to, target.Position, combinedRadius, out float fraction))
                        continue;

                    if (fraction < closestTime - 0.00001f ||
                        (closestActorId != 0 && Mathf.Abs(fraction - closestTime) <= 0.00001f && target.ActorId < closestActorId))
                    {
                        closestTime = fraction;
                        closestActorId = target.ActorId;
                    }
                }

                if (closestActorId != 0)
                {
                    projectile.MarkForReturn(closestActorId);
                    hitRecords[hitCount++] = new HitRecord
                    {
                        ShotId = projectile.ShotId,
                        ProjectileIndex = i,
                        TargetActorId = closestActorId
                    };
                }
                else if (wallTime < 1f)
                {
                    projectile.MarkForReturn(0);
                }
                else
                {
                    projectile.SetPosition(to);
                }
            }

            for (int i = 1; i < hitCount; i++)
            {
                HitRecord key = hitRecords[i];
                int j = i - 1;
                while (j >= 0 && hitRecords[j].ShotId > key.ShotId)
                {
                    hitRecords[j + 1] = hitRecords[j];
                    j--;
                }

                hitRecords[j + 1] = key;
            }

            _pendingHitCount = hitCount;
        }

        private int _pendingHitCount;

        private void ApplyProjectileHits(double now)
        {
            for (int i = 0; i < _pendingHitCount; i++)
            {
                HitRecord hit = hitRecords[i];
                CoreShiftProjectile projectile = projectiles[hit.ProjectileIndex];
                if (hit.TargetActorId != 0)
                {
                    CoreShiftActor target = FindActor(hit.TargetActorId);
                    if (target != null && target.IsAlive && target.ActorId != projectile.OriginActorId && target.Team != projectile.TeamAtFire)
                    {
                        bool protectedPlayer = target == controlledActor && now < playerProtectedUntil;
                        if (!protectedPlayer)
                        {
                            audioSystem.PlayImpact();
                            float damage = GetIncomingDamage(target, projectile.Damage, now);
                            target.ApplyDamage(damage);
                            combatFx?.Impact(target.Position, target.Team, target.Energy <= 0f);
                            if (target == controlledActor)
                            {
                                TriggerScreenPulse(HexColor("FF3366"), 0.95f);
                                playerProtectedUntil = now + balance.hitProtection;
                                combatFx?.ShowCallout(target.Position, "HULL  -" + Mathf.RoundToInt(damage).ToString("00"), HexColor("FF6B86"));
                            }

                            if (target.Energy <= 0f)
                                ResolveActorDeath(target, projectile.TeamAtFire);
                            if (projectile.SplashRadius > 0f && projectile.SplashDamageMultiplier > 0f)
                            {
                                combatFx?.BlastImpact(target.Position, projectile.SplashRadius, projectile.TeamAtFire);
                                ApplyWeaponSplash(projectile, target.ActorId, target.Position, now);
                            }
                        }
                    }
                }

                projectile.ReturnToPool();
            }

            _pendingHitCount = 0;
            for (int i = 0; i < projectiles.Length; i++)
            {
                if (projectiles[i].IsActive && projectiles[i].PendingReturn)
                    projectiles[i].ReturnToPool();
            }
        }

        private float GetIncomingDamage(CoreShiftActor target, float damage, double now)
        {
            if (target.BodyType == RobotBodyType.Heavy)
                damage *= balance.heavyPassiveDamageMultiplier;
            if (target.ActorId == bracedActorId && now < frameBraceEndsAt)
                damage *= balance.heavyBraceDamageMultiplier;
            return damage;
        }

        private void ApplyWeaponSplash(CoreShiftProjectile projectile, int directTargetId, Vector2 impactPosition, double now)
        {
            float radius = Mathf.Max(0f, projectile.SplashRadius);
            if (radius <= 0f)
                return;

            for (int i = 0; i < actors.Length; i++)
            {
                CoreShiftActor target = actors[i];
                if (target == null || !target.IsAlive || target.ActorId == directTargetId || target.Team == projectile.TeamAtFire)
                    continue;

                float targetRadius = balance.GetTuning(target.BodyType).collisionRadius;
                float blastRange = radius + targetRadius;
                float distance = Vector2.Distance(target.Position, impactPosition);
                if (distance > blastRange)
                    continue;

                if (target == controlledActor && now < playerProtectedUntil)
                    continue;

                float falloff = 1f - Mathf.Clamp01(distance / Mathf.Max(0.01f, blastRange));
                float splashDamage = projectile.Damage * projectile.SplashDamageMultiplier * Mathf.Lerp(0.55f, 1f, falloff);
                splashDamage = GetIncomingDamage(target, splashDamage, now);
                target.ApplyDamage(splashDamage);
                combatFx?.Impact(target.Position, target.Team, target.Energy <= 0f);

                if (target == controlledActor)
                {
                    TriggerScreenPulse(HexColor("FF3366"), 0.72f);
                    playerProtectedUntil = now + balance.hitProtection;
                    combatFx?.ShowCallout(target.Position, "HULL  -" + Mathf.RoundToInt(splashDamage).ToString("00"), HexColor("FF6B86"));
                }

                if (target.Energy <= 0f)
                    ResolveActorDeath(target, projectile.TeamAtFire);
            }
        }

        private void ResolveActorDeath(CoreShiftActor actor, CoreShiftTeam sourceTeam, bool awardScore = true)
        {
            bool wasControlled = actor == controlledActor;
            combatFx?.DestroyActor(actor.Position, actor.Team);
            if (wasControlled)
                TriggerScreenPulse(HexColor("FF3366"), 1f);
            else if (sourceTeam == CoreShiftTeam.Player)
                TriggerScreenPulse(HexColor("53F1D0"), 0.28f);
            if (awardScore && sourceTeam == CoreShiftTeam.Player && actor.Team == CoreShiftTeam.Enemy)
            {
                score += 100;
                eliminations++;
                combatFx?.ShowCallout(actor.Position, "KILL  +100", HexColor("FFC85A"));
            }

            actor.ReturnToPool();
            if (wasControlled)
                controlledActor = null;
        }

        private void UpdateSpawning(double now)
        {
            float interval;
            int enemyCap;
            if (now < 30d)
            {
                interval = 3f;
                enemyCap = 6;
            }
            else if (now < 60d)
            {
                interval = 2.4f;
                enemyCap = 8;
            }
            else
            {
                interval = 1.8f;
                enemyCap = Mathf.Min(10, balance.maxEnemyCount);
            }

            if (hasPendingSpawn)
            {
                if (now < pendingSpawnEndsAt)
                    return;

                Vector2 spawnPosition = new Vector2(pendingSpawnX, pendingSpawnY);
                if (!IsSpawnLocationSafe(spawnPosition))
                {
                    if (!TryFindSpawnLocation(out spawnPosition))
                    {
                        hasPendingSpawn = false;
                        SetSpawnMarkerVisible(false);
                        nextSpawnAt = System.Math.Max(nextSpawnAt, now);
                        nextSpawnAllowedAt = now + 1d;
                        return;
                    }

                    pendingSpawnX = spawnPosition.x;
                    pendingSpawnY = spawnPosition.y;
                    pendingSpawnEndsAt = now + balance.spawnTelegraph;
                    SetSpawnMarkerVisible(true);
                    return;
                }

                CoreShiftActor spawned = SpawnActor(pendingSpawnType, CoreShiftTeam.Enemy, spawnPosition,
                    balance.GetTuning(pendingSpawnType).aiAttackPeriod * GetAiAttackPeriodMultiplier(now));
                if (spawned != null)
                {
                    spawnPatternIndex = (spawnPatternIndex + 1) % SpawnPattern.Length;
                    SetSpawnMarkerVisible(false);
                    hasPendingSpawn = false;
                    return;
                }

                hasPendingSpawn = false;
                SetSpawnMarkerVisible(false);
                nextSpawnAt = now + 1d;
                nextSpawnAllowedAt = now + 1d;
                return;
            }

            int enemyCount = CountEnemies();
            bool refillPriority = enemyCount < 2 && now >= nextSpawnAllowedAt;
            bool regularSpawnDue = now >= nextSpawnAt && now >= nextSpawnAllowedAt;
            if (!refillPriority && !regularSpawnDue)
                return;

            if (enemyCount >= enemyCap || enemyCount >= balance.maxEnemyCount)
                return;

            if (!TryFindSpawnLocation(out Vector2 position))
            {
                nextSpawnAt = System.Math.Max(nextSpawnAt, now);
                nextSpawnAllowedAt = now + 1d;
                return;
            }

            pendingSpawnType = SpawnPattern[spawnPatternIndex];
            pendingSpawnEndsAt = now + balance.spawnTelegraph;
            pendingSpawnX = position.x;
            pendingSpawnY = position.y;
            hasPendingSpawn = true;
            nextSpawnAt = now + interval;
            nextSpawnAllowedAt = now + 1d;
            SetSpawnMarkerVisible(true);
        }

        private int CountEnemies()
        {
            int count = hasPendingSpawn ? 1 : 0;
            for (int i = 0; i < actors.Length; i++)
            {
                CoreShiftActor actor = actors[i];
                if (actor != null && actor.IsAlive && actor.Team == CoreShiftTeam.Enemy)
                    count++;
            }

            return count;
        }

        private void BuildSpawnPoints()
        {
            float halfWidth = balance.arenaWidth * 0.5f;
            float halfHeight = balance.arenaHeight * 0.5f;
            float edgeInset = Mathf.Max(0.5f, Mathf.Min(1.5f, Mathf.Min(halfWidth, halfHeight) * 0.25f));
            float outerX = halfWidth * (2f / 3f);
            float innerX = halfWidth * 0.22f;
            float outerY = halfHeight - edgeInset;
            float sideX = halfWidth - edgeInset;
            float sideY = halfHeight * 0.375f;

            if (spawnPoints == null || spawnPoints.Length != SpawnPointCount)
                spawnPoints = new Vector2[SpawnPointCount];

            spawnPoints[0] = new Vector2(-outerX, outerY);
            spawnPoints[1] = new Vector2(-innerX, outerY);
            spawnPoints[2] = new Vector2(innerX, outerY);
            spawnPoints[3] = new Vector2(outerX, outerY);
            spawnPoints[4] = new Vector2(sideX, sideY);
            spawnPoints[5] = new Vector2(sideX, -sideY);
            spawnPoints[6] = new Vector2(outerX, -outerY);
            spawnPoints[7] = new Vector2(innerX, -outerY);
            spawnPoints[8] = new Vector2(-innerX, -outerY);
            spawnPoints[9] = new Vector2(-outerX, -outerY);
            spawnPoints[10] = new Vector2(-sideX, -sideY);
            spawnPoints[11] = new Vector2(-sideX, sideY);
        }

        private bool TryFindSpawnLocation(out Vector2 position)
        {
            for (int attempt = 0; attempt < spawnPoints.Length; attempt++)
            {
                int index = (spawnPointCursor + attempt) % spawnPoints.Length;
                Vector2 candidate = spawnPoints[index];
                if (!IsSpawnLocationSafe(candidate))
                    continue;

                spawnPointCursor = (index + 1) % spawnPoints.Length;
                position = candidate;
                return true;
            }

            position = Vector2.zero;
            return false;
        }

        private bool IsSpawnLocationSafe(Vector2 position)
        {
            if (controlledActor != null && (position - controlledActor.Position).sqrMagnitude < balance.minPlayerSpawnDistance * balance.minPlayerSpawnDistance)
                return false;

            float minimumDistanceSquared = balance.minActorSpawnDistance * balance.minActorSpawnDistance;
            for (int i = 0; i < actors.Length; i++)
            {
                CoreShiftActor actor = actors[i];
                if (actor != null && actor.IsAlive && (position - actor.Position).sqrMagnitude < minimumDistanceSquared)
                    return false;
            }

            return true;
        }

        private void SetSpawnMarkerVisible(bool visible)
        {
            if (pendingSpawnMarker == null)
                return;

            pendingSpawnMarker.enabled = visible && hasPendingSpawn;
            if (visible && hasPendingSpawn)
            {
                const int segments = 24;
                const float radius = 0.65f;
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / segments;
                    pendingSpawnMarker.SetPosition(i, new Vector3(pendingSpawnX + Mathf.Cos(angle) * radius, pendingSpawnY + Mathf.Sin(angle) * radius, -0.05f));
                }
            }
        }

        private void InitializeArenaEvents()
        {
            arenaEventType = ArenaEventType.None;
            arenaEventPhase = ArenaEventPhase.Waiting;
            arenaEventPhaseEndsAt = 0d;
            weaponOverdriveUntil = 0d;
            arenaSurgeResolved = false;
            arenaEventPosition = Vector2.zero;
            float firstMin = Mathf.Min(balance.firstArenaEventMinTime, balance.firstArenaEventMaxTime);
            float firstMax = Mathf.Max(balance.firstArenaEventMinTime, balance.firstArenaEventMaxTime);
            nextArenaEventAt = Random.Range(firstMin, firstMax);
            if (arenaEventMarker != null)
                arenaEventMarker.enabled = false;
            if (arenaEventPanel != null)
                arenaEventPanel.SetActive(false);
        }

        private void UpdateArenaEvent(double now)
        {
            if (arenaEventType == ArenaEventType.None)
            {
                if (now < nextArenaEventAt)
                    return;
                if (!TryChooseArenaEventPosition(out arenaEventPosition))
                {
                    nextArenaEventAt = now + 3d;
                    return;
                }

                float eventRoll = Random.value;
                float cacheChance = Mathf.Clamp01(balance.weaponCacheEventChance);
                float surgeChance = (1f - cacheChance) * 0.58f;
                arenaEventType = eventRoll < cacheChance
                    ? ArenaEventType.WeaponCache
                    : eventRoll < cacheChance + surgeChance ? ArenaEventType.GridSurge : ArenaEventType.EnergyRelay;
                arenaEventPhase = ArenaEventPhase.Warning;
                arenaEventPhaseEndsAt = now + balance.arenaEventWarning;
                arenaSurgeResolved = false;
                audioSystem.PlayWarning();
                string warning = arenaEventType == ArenaEventType.GridSurge
                    ? "GRID SURGE // CLEAR THE RED RING"
                    : arenaEventType == ArenaEventType.EnergyRelay
                        ? "ENERGY RELAY // MOVE TO THE CYAN RING"
                        : "WEAPON CACHE // SECURE THE GOLD RING";
                ShowStatus(warning, balance.arenaEventWarning + 0.3d);
            }

            if (arenaEventPhase == ArenaEventPhase.Warning)
            {
                if (now >= arenaEventPhaseEndsAt)
                {
                    if (arenaEventType == ArenaEventType.GridSurge)
                    {
                        ApplyGridSurge(now);
                        arenaEventPhase = ArenaEventPhase.Active;
                        arenaEventPhaseEndsAt = now + 0.65d;
                        ShowStatus("GRID SURGE // DISCHARGED", 0.7d);
                    }
                    else
                    {
                        arenaEventPhase = ArenaEventPhase.Active;
                        bool weaponCache = arenaEventType == ArenaEventType.WeaponCache;
                        arenaEventPhaseEndsAt = now + (weaponCache ? balance.weaponCacheLifetime : balance.energyRelayLifetime);
                        ShowStatus(weaponCache
                            ? "WEAPON CACHE // ENTER GOLD RING FOR OVERDRIVE"
                            : "ENERGY RELAY // ENTER CYAN RING TO RESTORE ENERGY", 1.2d);
                    }
                }
            }

            if (arenaEventPhase == ArenaEventPhase.Active)
            {
                if (arenaEventType == ArenaEventType.EnergyRelay && controlledActor != null && controlledActor.IsAlive)
                {
                    float pickupRadius = 0.95f + balance.GetTuning(controlledActor.BodyType).collisionRadius;
                    if ((controlledActor.Position - arenaEventPosition).sqrMagnitude <= pickupRadius * pickupRadius)
                    {
                        float previousEnergy = controlledActor.Energy;
                        controlledActor.SetEnergy(Mathf.Min(balance.maxEnergy, previousEnergy + balance.energyRelayAmount));
                        if (controlledActor.Energy > previousEnergy)
                        {
                            audioSystem.PlayTransfer();
                            TriggerScreenPulse(HexColor("53F1D0"), 0.42f);
                            ShowStatus("ENERGY RELAY // +" + Mathf.RoundToInt(controlledActor.Energy - previousEnergy), 1.1d);
                        }
                        else
                        {
                            ShowStatus("ENERGY RELAY // FRAME ALREADY FULL", 0.9d);
                        }
                        CompleteArenaEvent(now);
                        return;
                    }
                }
                else if (arenaEventType == ArenaEventType.WeaponCache && controlledActor != null && controlledActor.IsAlive)
                {
                    float pickupRadius = 0.95f + balance.GetTuning(controlledActor.BodyType).collisionRadius;
                    if ((controlledActor.Position - arenaEventPosition).sqrMagnitude <= pickupRadius * pickupRadius)
                    {
                        weaponOverdriveUntil = now + balance.weaponOverdriveDuration;
                        audioSystem.PlayTransfer();
                        TriggerScreenPulse(HexColor("FFC85A"), 0.58f);
                        combatFx?.ShowCallout(controlledActor.Position, "WEAPON OVERDRIVE", HexColor("FFC85A"), 1.4f);
                        ShowStatus("WEAPON OVERDRIVE // " + balance.weaponOverdriveDuration.ToString("0") + "s", 1.1d);
                        CompleteArenaEvent(now);
                        return;
                    }
                }

                if (now >= arenaEventPhaseEndsAt)
                    CompleteArenaEvent(now);
            }

            UpdateArenaEventMarker(now);
        }

        private bool TryChooseArenaEventPosition(out Vector2 position)
        {
            float halfWidth = balance.arenaWidth * 0.5f;
            float halfHeight = balance.arenaHeight * 0.5f;
            float inset = Mathf.Min(balance.arenaSurgeRadius + 0.5f, Mathf.Min(halfWidth, halfHeight) - 0.5f);
            float minPlayerDistanceSquared = balance.arenaEventSafeDistance * balance.arenaEventSafeDistance;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                Vector2 candidate = new Vector2(
                    Random.Range(-halfWidth + inset, halfWidth - inset),
                    Random.Range(-halfHeight + inset, halfHeight - inset));
                if (controlledActor != null && controlledActor.IsAlive &&
                    (candidate - controlledActor.Position).sqrMagnitude < minPlayerDistanceSquared)
                    continue;

                position = candidate;
                return true;
            }

            position = Vector2.zero;
            return false;
        }

        private void ApplyGridSurge(double now)
        {
            if (arenaSurgeResolved)
                return;

            arenaSurgeResolved = true;
            float radius = balance.arenaSurgeRadius;
            for (int i = 0; i < actors.Length; i++)
            {
                CoreShiftActor actor = actors[i];
                if (actor == null || !actor.IsAlive)
                    continue;

                float actorRadius = balance.GetTuning(actor.BodyType).collisionRadius;
                float hitRadius = radius + actorRadius;
                if ((actor.Position - arenaEventPosition).sqrMagnitude > hitRadius * hitRadius)
                    continue;

                float damage = GetIncomingDamage(actor, balance.arenaSurgeDamage, now);
                actor.ApplyDamage(damage);
                combatFx?.Impact(actor.Position, actor.Team, actor.Energy <= damage);
                if (actor == controlledActor)
                    TriggerScreenPulse(HexColor("FF3366"), 0.82f);
                if (actor.Energy <= 0f)
                    ResolveActorDeath(actor, actor.Team == CoreShiftTeam.Player ? CoreShiftTeam.Enemy : CoreShiftTeam.Player, false);
            }
        }

        private void UpdateArenaEventMarker(double now)
        {
            if (arenaEventMarker == null)
                return;

            if (arenaEventType == ArenaEventType.None || arenaEventPhase == ArenaEventPhase.Waiting)
            {
                arenaEventMarker.enabled = false;
                return;
            }

            arenaEventMarker.enabled = true;
            float radius;
            Color color;
            if (arenaEventType == ArenaEventType.GridSurge)
            {
                color = HexColor("FF3366");
                if (arenaEventPhase == ArenaEventPhase.Warning)
                {
                    float warningDuration = Mathf.Max(0.01f, balance.arenaEventWarning);
                    float elapsed = 1f - Mathf.Clamp01((float)((arenaEventPhaseEndsAt - now) / warningDuration));
                    radius = Mathf.Lerp(0.55f, balance.arenaSurgeRadius, elapsed);
                    color.a = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin((float)now * 14f));
                }
                else
                {
                    radius = balance.arenaSurgeRadius;
                    color.a = 0.78f;
                }
            }
            else
            {
                radius = 0.95f;
                color = arenaEventType == ArenaEventType.WeaponCache ? HexColor("FFC85A") : HexColor("53F1D0");
                color.a = 0.88f;
            }

            arenaEventMarker.startColor = color;
            arenaEventMarker.endColor = color;
            arenaEventMarker.startWidth = arenaEventType == ArenaEventType.GridSurge ? 0.12f : arenaEventType == ArenaEventType.WeaponCache ? 0.14f : 0.1f;
            arenaEventMarker.endWidth = arenaEventMarker.startWidth;
            for (int i = 0; i < ArenaEventMarkerSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / ArenaEventMarkerSegments;
                arenaEventMarker.SetPosition(i, new Vector3(
                    arenaEventPosition.x + Mathf.Cos(angle) * radius,
                    arenaEventPosition.y + Mathf.Sin(angle) * radius,
                    -0.045f));
            }
        }

        private void CompleteArenaEvent(double now)
        {
            arenaEventType = ArenaEventType.None;
            arenaEventPhase = ArenaEventPhase.Waiting;
            arenaEventPhaseEndsAt = 0d;
            arenaEventMarker.enabled = false;
            float nextMin = Mathf.Min(balance.arenaEventIntervalMin, balance.arenaEventIntervalMax);
            float nextMax = Mathf.Max(balance.arenaEventIntervalMin, balance.arenaEventIntervalMax);
            nextArenaEventAt = now + Random.Range(nextMin, nextMax);
        }

        private void PauseGame()
        {
            if (gameState != CoreShiftGameState.Running && gameState != CoreShiftGameState.Tutorial)
                return;

            _stateBeforePause = gameState;
            ClearInput();
            inputArmed = false;
            audioSystem.PauseAll();
            audioSystem.PlayUIConfirm();
            SetState(CoreShiftGameState.Paused);
            Time.timeScale = 0f;
        }

        private CoreShiftGameState _stateBeforePause = CoreShiftGameState.Running;

        private void ResumeGame()
        {
            if (gameState != CoreShiftGameState.Paused)
                return;

            Time.timeScale = 1f;
            ClearInput();
            inputArmed = false;
            audioSystem.ResumeAll();
            audioSystem.PlayUIConfirm();
            SetState(_stateBeforePause);
            UpdateHud(true);
        }

        private void FinishRound(bool completed)
        {
            roundCompleted = completed;
            newBestScore = score > bestScore;
            if (newBestScore)
            {
                bestScore = score;
                PlayerPrefs.SetInt(BestScorePreference, bestScore);
                PlayerPrefs.Save();
            }

            ClearInput();
            Time.timeScale = 1f;
            audioSystem.PlayRoundEnd(completed);
            SetState(CoreShiftGameState.Results);
            UpdateHud(true);
        }

        private void ReturnToTitle()
        {
            Time.timeScale = 1f;
            ResetWorld();
            audioSystem.StopMusic();
            audioSystem.SetLowEnergyState(false);
            ClearInput();
            inputArmed = true;
            SetState(CoreShiftGameState.Title);
            UpdateHud(true);
        }

        private void SetState(CoreShiftGameState newState)
        {
            gameState = newState;
            if (titlePanel != null) titlePanel.SetActive(newState == CoreShiftGameState.Title);
            if (tutorialPanel != null) tutorialPanel.SetActive(newState == CoreShiftGameState.Tutorial);
            if (hudPanel != null) hudPanel.SetActive(newState == CoreShiftGameState.Running || newState == CoreShiftGameState.Paused);
            bool trainingOverlay = newState == CoreShiftGameState.Tutorial;
            if (targetingHudPanel != null) targetingHudPanel.SetActive(false);
            if (takeoverHudPanel != null) takeoverHudPanel.SetActive(false);
            if (hintText != null) hintText.gameObject.SetActive(!trainingOverlay);
            if (pausePanel != null) pausePanel.SetActive(newState == CoreShiftGameState.Paused);
            if (resultsPanel != null) resultsPanel.SetActive(newState == CoreShiftGameState.Results);
            if (newState == CoreShiftGameState.Results && resultTitleText != null)
            {
                resultTitleText.text = roundCompleted ? "SHIFT COMPLETE" : "CORE LOST";
                resultTitleText.color = roundCompleted ? UiLime : UiCoral;
                string recordLabel = newBestScore ? "NEW PERSONAL BEST  " : "PERSONAL BEST  ";
                resultStatsText.text = "<size=42><b>" + score.ToString("0000") + "</b></size>\n" +
                    "<size=10><color=#A7A49C>FINAL SCORE</color></size>\n\n" +
                    "<size=10><color=#A7A49C>KILLS       SHIFTS       COUNTERS</color></size>\n" +
                    "<size=20><b>" + eliminations.ToString("00") + "          " + possessions.ToString("00") + "          " + countershifts.ToString("00") + "</b></size>\n" +
                    "<size=10><color=#A7A49C>+50 PER COUNTERSHIFT</color></size>\n\n" +
                    "<size=10><color=#D9FF3F>" + recordLabel + bestScore.ToString("0000") + "</color></size>";
                AnimateTextReveal(resultStatsText, 0.42f, 0.72f);
            }

            GameObject incomingPanel = null;
            switch (newState)
            {
                case CoreShiftGameState.Title:
                    incomingPanel = titlePanel;
                    break;
                case CoreShiftGameState.Tutorial:
                    incomingPanel = tutorialPanel;
                    break;
                case CoreShiftGameState.Paused:
                    incomingPanel = pausePanel;
                    break;
                case CoreShiftGameState.Results:
                    incomingPanel = resultsPanel;
                    break;
            }

            if (incomingPanel != null)
                AnimateStatePanel(incomingPanel);

            if (newState == CoreShiftGameState.Title)
                AnimateTitleFramePreviews();
            else
                titleFramePreviewIdleActive = false;
        }

        private void AnimateStatePanel(GameObject panel)
        {
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            if (panelRect == null)
                return;

            CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = panel.AddComponent<CanvasGroup>();

            canvasGroup.DOKill();
            panelRect.DOKill();
            Vector2 restingPosition = panelRect.anchoredPosition;

            if (reducedEffects)
            {
                panelRect.anchoredPosition = restingPosition;
                panelRect.localScale = Vector3.one;
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
                return;
            }

            canvasGroup.alpha = 0f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            panelRect.localScale = Vector3.one * 0.96f;
            panelRect.anchoredPosition = restingPosition + new Vector2(0f, -14f);
            PrimeTween.Tween.Scale(panelRect, Vector3.one, 0.28f, PrimeTween.Ease.OutBack, useUnscaledTime: true);
            panelRect.DOAnchorPos(restingPosition, 0.3f).SetEase(Ease.OutCubic).SetUpdate(true);
            canvasGroup.DOFade(1f, 0.3f).SetEase(Ease.OutCubic).SetUpdate(true);

            if (panel == titlePanel)
            {
                AnimateTextReveal(titleCoreText, 0.12f, 0.26f);
                AnimateTextReveal(titleShiftText, 0.34f, 0.22f);
                AnimateTextReveal(titleStealText, 0.55f, 0.24f);
                AnimateTextReveal(titleShotText, 0.77f, 0.18f);
            }
            else if (panel == tutorialPanel)
            {
                AnimateTextReveal(tutorialText, 0.2f, 0.8f);
            }
            else if (panel == resultsPanel)
            {
                AnimateTextReveal(resultTitleText, 0.18f, 0.42f);
            }
        }

        private static void AnimateTextReveal(TMP_Text text, float delay, float duration)
        {
            if (text == null)
                return;

            text.DOKill();
            text.ForceMeshUpdate();
            int characterCount = text.textInfo.characterCount;
            text.maxVisibleCharacters = 0;
            DOTween.To(() => text.maxVisibleCharacters, value => text.maxVisibleCharacters = value, characterCount, duration)
                .SetDelay(delay)
                .SetEase(Ease.Linear)
                .SetUpdate(true);
        }

        private static void SetTypewriterText(TMP_Text text, string value)
        {
            if (text == null || text.text == value)
                return;

            text.DOKill();
            text.text = value;
            text.ForceMeshUpdate();
            int characterCount = text.textInfo.characterCount;
            text.maxVisibleCharacters = 0;
            float duration = Mathf.Clamp(characterCount * 0.006f, 0.1f, 0.28f);
            DOTween.To(() => text.maxVisibleCharacters, visible => text.maxVisibleCharacters = visible, characterCount, duration)
                .SetEase(Ease.Linear)
                .SetUpdate(true);
        }

        private void ClearInput()
        {
            controlledMove = Vector2.zero;
            fireHeld = false;
            pendingShiftActorId = 0;
            pointerValid = false;
            selectedActorId = 0;
        }

        private void ShowStatus(string message, double seconds)
        {
            statusMessage = message;
            statusMessageUntil = activeTime + seconds;
        }

private void UpdateHud(bool force)
{
    if (hudPanel == null)
        return;
    double now = gameState == CoreShiftGameState.Running ? activeTime : 0d;
    if (!force && now < nextHudRefreshAt && gameState == CoreShiftGameState.Running)
        return;
    nextHudRefreshAt = now + 0.1d;

    if (timerText != null)
    {
        double remaining = gameState == CoreShiftGameState.Tutorial ? balance.roundSeconds : System.Math.Max(0d, balance.roundSeconds - activeTime);
        int seconds = Mathf.CeilToInt((float)remaining);
        timerText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }
    if (threatText != null)
    {
        int phase = activeTime < 30d ? 1 : activeTime < 60d ? 2 : 3;
        threatText.text = gameState == CoreShiftGameState.Tutorial ? "TRAINING" : "THREAT 0" + phase;
        threatText.color = phase == 1 ? HexColor("53F1D0") : phase == 2 ? HexColor("FFD166") : HexColor("FF6B8C");
    }
    bool showEvent = arenaEventType != ArenaEventType.None && arenaEventPhase != ArenaEventPhase.Waiting &&
                     (gameState == CoreShiftGameState.Running || gameState == CoreShiftGameState.Paused);
    if (arenaEventPanel != null && arenaEventPanel.activeSelf != showEvent)
        arenaEventPanel.SetActive(showEvent);
    if (showEvent && arenaEventText != null)
    {
        if (arenaEventType == ArenaEventType.GridSurge)
        {
            arenaEventText.text = arenaEventPhase == ArenaEventPhase.Warning
                ? "GRID SURGE  /  CLEAR RED RING  " + Mathf.Max(0f, (float)(arenaEventPhaseEndsAt - activeTime)).ToString("0.0") + "s"
                : "GRID SURGE  /  DISCHARGED";
            arenaEventText.color = HexColor("FF6B8C");
        }
        else if (arenaEventType == ArenaEventType.EnergyRelay)
        {
            arenaEventText.text = arenaEventPhase == ArenaEventPhase.Warning
                ? "ENERGY RELAY  /  INCOMING"
                : "ENERGY RELAY  /  ENTER CYAN RING  +" + Mathf.RoundToInt(balance.energyRelayAmount);
            arenaEventText.color = HexColor("53F1D0");
        }
        else
        {
            double remaining = arenaEventPhaseEndsAt - activeTime;
            arenaEventText.text = arenaEventPhase == ArenaEventPhase.Warning
                ? "WEAPON CACHE  /  SECURE GOLD RING  " + System.Math.Max(0d, remaining).ToString("0.0") + "s"
                : "WEAPON CACHE  /  ENTER GOLD RING  " + System.Math.Max(0d, remaining).ToString("0.0") + "s";
            arenaEventText.color = HexColor("FFC85A");
        }
    }
    if (controlledActor != null && controlledActor.IsAlive)
    {
        float energyRatio = balance.maxEnergy > 0f ? controlledActor.Energy / balance.maxEnergy : 0f;
        if (bodyText != null) bodyText.text = controlledActor.BodyType == RobotBodyType.Light ? "LIGHT  /  PULSE RIFLE" : "HEAVY  /  BLAST CANNON";
        if (energyText != null) energyText.text = "HULL / ENERGY   " + Mathf.CeilToInt(controlledActor.Energy).ToString("000") + " / " + Mathf.CeilToInt(balance.maxEnergy).ToString("000");
        if (energyFill != null) energyFill.fillAmount = Mathf.Clamp01(energyRatio);
        if (lowEnergyText != null) lowEnergyText.text = controlledActor.Energy <= 25f ? "LOW ENERGY   /   FIND A NEW FRAME" : string.Empty;
        audioSystem.SetLowEnergyState(controlledActor.Energy <= 25f);
    }
    else
    {
        if (bodyText != null) bodyText.text = "NO ACTIVE FRAME";
        if (energyText != null) energyText.text = "ENERGY   ---";
        if (energyFill != null) energyFill.fillAmount = 0f;
        if (lowEnergyText != null) lowEnergyText.text = string.Empty;
        audioSystem.SetLowEnergyState(false);
    }
    if (scoreText != null) scoreText.text = score.ToString("0000");
    if (countershiftText != null) countershiftText.text = "COUNTERSHIFTS   " + countershifts.ToString("00");

    CoreShiftActor target = FindActor(selectedActorId);
    bool hasEnemyTarget = target != null && target.IsAlive && target.Team == CoreShiftTeam.Enemy;
    bool showTargetingFeed = hasEnemyTarget && (gameState == CoreShiftGameState.Running || gameState == CoreShiftGameState.Paused);
    if (targetingHudPanel != null && targetingHudPanel.activeSelf != showTargetingFeed)
        targetingHudPanel.SetActive(showTargetingFeed);
    if (targetText != null)
    {
        string targetMessage;
        if (hasEnemyTarget)
            targetMessage = target.IsTelegraphing
                ? "TELEGRAPH LIVE  /  " + (target.BodyType == RobotBodyType.Light ? "LIGHT" : "HEAVY") + " FRAME\nSHIFT NOW TO STEAL THE SHOT"
                : "TARGET LOCK  /  " + (target.BodyType == RobotBodyType.Light ? "LIGHT" : "HEAVY") + " FRAME\n" + Mathf.CeilToInt(target.Energy).ToString("000") + " ENERGY   •   SHIFT TO TAKE OVER";
        else
            targetMessage = string.Empty;

        SetTypewriterText(targetText, targetMessage);
    }
    if (abilityText != null)
    {
        double shiftRemaining = System.Math.Max(0d, nextPossessionAt - activeTime);
        double frameAbilityRemaining = System.Math.Max(0d, nextFrameAbilityAt - activeTime);
        bool braceActive = bracedActorId != 0 && controlledActor != null && bracedActorId == controlledActor.ActorId && activeTime < frameBraceEndsAt;
        bool showAbilityStatus = gameState == CoreShiftGameState.Running || gameState == CoreShiftGameState.Paused;
        showAbilityStatus = showAbilityStatus && controlledActor != null && (shiftRemaining > 0.001d || frameAbilityRemaining > 0.001d || braceActive);
        if (takeoverHudPanel != null && takeoverHudPanel.activeSelf != showAbilityStatus)
            takeoverHudPanel.SetActive(showAbilityStatus);

        if (gameState == CoreShiftGameState.Tutorial) abilityText.text = string.Empty;
        else
        {
            string shiftStatus = shiftRemaining <= 0.001d ? "SHIFT READY" : "SHIFT " + shiftRemaining.ToString("0.0") + "s";
            string frameAbility = controlledActor != null && controlledActor.BodyType == RobotBodyType.Heavy ? "Q BRACE" : "Q DASH";
            if (braceActive)
                frameAbility += " ACTIVE";
            else if (frameAbilityRemaining > 0.001d)
                frameAbility += " " + frameAbilityRemaining.ToString("0.0") + "s";
            else
                frameAbility += " READY";
            abilityText.text = shiftStatus + "   /   " + frameAbility;
        }
    }
    if (hintText != null)
    {
        if ((gameState == CoreShiftGameState.Running || gameState == CoreShiftGameState.Paused) && activeTime < weaponOverdriveUntil)
            hintText.text = "WEAPON OVERDRIVE  /  " + Mathf.Max(0f, (float)(weaponOverdriveUntil - activeTime)).ToString("0.0") + "s";
        else if (gameState == CoreShiftGameState.Running && activeTime < statusMessageUntil && !string.IsNullOrEmpty(statusMessage))
            hintText.text = statusMessage;
        else if (arenaEventType == ArenaEventType.GridSurge && arenaEventPhase == ArenaEventPhase.Warning)
            hintText.text = "DANGER ZONE   /   LEAVE THE EXPANDING RED RING";
        else if (arenaEventType == ArenaEventType.EnergyRelay && arenaEventPhase == ArenaEventPhase.Active)
            hintText.text = "ENERGY RELAY   /   TOUCH THE CYAN RING TO RESTORE ENERGY";
        else if (arenaEventType == ArenaEventType.WeaponCache && arenaEventPhase == ArenaEventPhase.Active)
            hintText.text = "WEAPON CACHE   /   TOUCH THE GOLD RING TO OVERCLOCK YOUR WEAPON";
        else if (guidedRunTips && activeTime < 12d)
        {
            int tip = Mathf.Min(2, Mathf.FloorToInt((float)activeTime / 4f));
            hintText.text = tip == 0
                ? "TIP 1/3   /   MOVE WASD • HOLD LMB TO FIRE • AIM WITH MOUSE"
                : tip == 1
                    ? "TIP 2/3   /   RED LINE LOCKS SHOT • LIGHT PRECISE • HEAVY BLAST • Q ABILITY"
                    : "TIP 3/3   /   SHIFT DURING A RED TELEGRAPH TO COUNTERFIRE FOR +50";
        }
        else
            hintText.text = "WASD MOVE   •   MOUSE AIM   •   HOLD LMB FIRE   •   SHIFT / SPACE STEAL   •   Q ABILITY   •   P PAUSE";
    }
}

private void UpdateButtonHover()
{
    Mouse mouse = Mouse.current;
    if (mouse == null)
        return;
    Vector2 position = mouse.position.ReadValue();
    for (int i = 0; i < buttonCount; i++)
    {
        ButtonEntry button = buttons[i];
        if (button.Background == null || button.Parent == null || !button.Parent.activeInHierarchy)
            continue;
        bool hovered = RectTransformUtility.RectangleContainsScreenPoint(button.Rect, position, gameCanvas.worldCamera);
        bool primary = button.Action == UiAction.Start || button.Action == UiAction.Resume || button.Action == UiAction.Retry;
        if (button.Hovered == hovered)
            continue;

        button.Hovered = hovered;
        buttons[i] = button;
        DOTween.Kill(button.Rect);
        DOTween.Kill(button.Background);
        button.Rect.DOScale(hovered ? 1.045f : 1f, hovered ? 0.16f : 0.12f)
            .SetEase(hovered ? DG.Tweening.Ease.OutBack : DG.Tweening.Ease.OutSine)
            .SetUpdate(true);
        Color backgroundColor = primary
            ? (hovered ? UiPaper : UiLime)
            : (hovered ? UiCoral : UiRaised);
        button.Background.DOColor(backgroundColor, 0.13f).SetUpdate(true);
        TMP_Text label = button.Rect.GetComponentInChildren<TMP_Text>();
        if (label != null && label != reducedEffectsButtonText)
        {
            DOTween.Kill(label);
            label.DOColor(primary ? UiInk : (hovered ? UiInk : UiPaper), 0.13f).SetUpdate(true);
        }
    }
}

        private void UpdateVolumeSlider()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || volumeSliderRect == null || audioSystem == null)
                return;

            Vector2 screenPosition = mouse.position.ReadValue();
            bool pressed = mouse.leftButton.wasPressedThisFrame;
            if (pressed && RectTransformUtility.RectangleContainsScreenPoint(volumeSliderRect, screenPosition, gameCanvas.worldCamera))
                volumeSliderDragging = true;

            if (!volumeSliderDragging)
                return;

            if (mouse.leftButton.isPressed || pressed)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(volumeSliderRect, screenPosition, gameCanvas.worldCamera, out Vector2 localPosition))
                {
                    float value = Mathf.InverseLerp(volumeSliderRect.rect.xMin, volumeSliderRect.rect.xMax, localPosition.x);
                    audioSystem.SetMasterVolume(value);
                    UpdateVolumeDisplay(value);
                }
            }

            if (!mouse.leftButton.isPressed)
            {
                audioSystem.SaveMasterVolume();
                volumeSliderDragging = false;
            }
        }

        private void UpdateVolumeDisplay(float value)
        {
            if (volumeSliderFill != null)
                volumeSliderFill.fillAmount = Mathf.Clamp01(value);
            if (volumeValueText != null)
                volumeValueText.text = Mathf.RoundToInt(Mathf.Clamp01(value) * 100f).ToString("00") + "%";
        }

        private bool HandleUiButtonPress()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return false;

            Vector2 position = mouse.position.ReadValue();
            for (int i = buttonCount - 1; i >= 0; i--)
            {
                ButtonEntry button = buttons[i];
                if (button.Parent == null || !button.Parent.activeInHierarchy)
                    continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(button.Rect, position, gameCanvas.worldCamera))
                    continue;

                HandleUiAction(button.Action);
                return true;
            }

            return false;
        }

        private void HandleUiAction(UiAction action)
        {
            switch (action)
            {
                case UiAction.Start:
                    StartFromTitle();
                    break;
                case UiAction.Pause:
                    PauseGame();
                    break;
                case UiAction.Resume:
                    ResumeGame();
                    break;
                case UiAction.Retry:
                    StartFreshRound();
                    break;
                case UiAction.MainMenu:
                    ReturnToTitle();
                    break;
                case UiAction.Settings:
                    settingsPanel?.Open();
                    break;
                case UiAction.ToggleReducedEffects:
                    SetReducedEffects(!reducedEffects);
                    break;
            }
        }

        private void SetMasterVolumeFromSettings(float value)
        {
            audioSystem?.SetMasterVolume(Mathf.Clamp01(value));
            UpdateVolumeDisplay(value);
        }

        private void SetPostFxIntensity(float value)
        {
            postFxIntensity = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PostFxPreference, postFxIntensity);
            ApplyVisualOptions();
        }

        private void SetRenderScale(float value)
        {
            value = Mathf.Clamp(value, 0.75f, 1.15f);
            UniversalRenderPipelineAsset pipeline = GetActiveUniversalRenderPipeline();
            if (pipeline != null)
                pipeline.renderScale = value;
            PlayerPrefs.SetFloat(RenderScalePreference, value);
        }

        private void SetGraphicsPreset(string preset)
        {
            if (preset == "PERFORMANCE")
            {
                graphicsPreset = 0;
                QualitySettings.SetQualityLevel(Mathf.Min(1, QualitySettings.names.Length - 1), true);
            }
            else if (preset == "CINEMATIC")
            {
                graphicsPreset = 2;
                QualitySettings.SetQualityLevel(Mathf.Min(3, QualitySettings.names.Length - 1), true);
            }
            else
            {
                graphicsPreset = 1;
                QualitySettings.SetQualityLevel(Mathf.Min(2, QualitySettings.names.Length - 1), true);
            }

            PlayerPrefs.SetInt(GraphicsPresetPreference, graphicsPreset);
        }

        private void SetReducedEffects(bool value)
        {
            reducedEffects = value;
            PlayerPrefs.SetInt(ReducedEffectsPreference, reducedEffects ? 1 : 0);
            settingsPanel?.SetReducedMotionWithoutNotify(reducedEffects);
            ApplyVisualOptions();
        }

        private void SetFullscreen(bool value)
        {
            Screen.fullScreen = value;
            PlayerPrefs.SetInt(FullscreenPreference, value ? 1 : 0);
        }

        private void SaveSettings()
        {
            audioSystem?.SaveMasterVolume();
            PlayerPrefs.Save();
        }

        private UniversalRenderPipelineAsset GetActiveUniversalRenderPipeline()
        {
            return GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        }

        private void ApplyVisualOptions()
        {
            if (combatFx != null)
                combatFx.SetReducedEffects(reducedEffects);
            if (actors != null)
            {
                for (int i = 0; i < actors.Length; i++)
                    actors[i]?.SetReducedEffects(reducedEffects);
            }

            if (postProcessingVolume != null)
            {
                float effectScale = postFxIntensity * (reducedEffects ? 0.4f : 1f);
                postProcessingVolume.weight = reducedEffects ? effectScale * 0.72f : postFxIntensity;
                if (runtimeBloom != null)
                {
                    runtimeBloom.active = true;
                    runtimeBloom.intensity.overrideState = true;
                    runtimeBloom.intensity.value = Mathf.Lerp(0.35f, 1.65f, effectScale);
                }
                if (runtimeVignette != null)
                {
                    runtimeVignette.active = true;
                    runtimeVignette.intensity.overrideState = true;
                    runtimeVignette.intensity.value = Mathf.Lerp(0.08f, 0.26f, effectScale);
                }
                if (runtimeChromatic != null)
                {
                    runtimeChromatic.active = true;
                    runtimeChromatic.intensity.overrideState = true;
                    runtimeChromatic.intensity.value = Mathf.Lerp(0.004f, 0.065f, effectScale);
                }
                if (runtimeFilmGrain != null)
                {
                    runtimeFilmGrain.active = true;
                    runtimeFilmGrain.intensity.overrideState = true;
                    runtimeFilmGrain.intensity.value = Mathf.Lerp(0.015f, 0.22f, effectScale);
                    runtimeFilmGrain.response.overrideState = true;
                    runtimeFilmGrain.response.value = 0.82f;
                }
                if (runtimeLensDistortion != null)
                {
                    runtimeLensDistortion.active = true;
                    runtimeLensDistortion.intensity.overrideState = true;
                    runtimeLensDistortion.intensity.value = Mathf.Lerp(0f, -0.085f, effectScale);
                    runtimeLensDistortion.scale.overrideState = true;
                    runtimeLensDistortion.scale.value = 1f;
                }
                if (runtimeTonemapping != null)
                {
                    runtimeTonemapping.active = true;
                    runtimeTonemapping.mode.overrideState = true;
                    runtimeTonemapping.mode.value = TonemappingMode.ACES;
                }
                if (runtimeColorAdjustments != null)
                {
                    runtimeColorAdjustments.active = true;
                    runtimeColorAdjustments.postExposure.overrideState = true;
                    runtimeColorAdjustments.postExposure.value = 0.08f;
                    runtimeColorAdjustments.contrast.overrideState = true;
                    runtimeColorAdjustments.contrast.value = 18f;
                    runtimeColorAdjustments.saturation.overrideState = true;
                    runtimeColorAdjustments.saturation.value = 8f;
                    runtimeColorAdjustments.colorFilter.overrideState = true;
                    runtimeColorAdjustments.colorFilter.value = new Color(0.88f, 0.96f, 1f, 1f);
                }
                if (runtimeWhiteBalance != null)
                {
                    runtimeWhiteBalance.active = true;
                    runtimeWhiteBalance.temperature.overrideState = true;
                    runtimeWhiteBalance.temperature.value = -6f;
                    runtimeWhiteBalance.tint.overrideState = true;
                    runtimeWhiteBalance.tint.value = 5f;
                }
            }

            if (runtimeScreenOverlayMaterial != null)
            {
                float effectScale = postFxIntensity * (reducedEffects ? 0.4f : 1f);
                runtimeScreenOverlayMaterial.SetFloat("_ScanlineStrength", Mathf.Lerp(0f, 0.024f, effectScale));
                runtimeScreenOverlayMaterial.SetFloat("_SweepStrength", Mathf.Lerp(0f, 0.038f, effectScale));
                runtimeScreenOverlayMaterial.SetFloat("_GlitchStrength", Mathf.Lerp(0f, 0.004f, effectScale));
            }

            if (arenaLines != null)
            {
                for (int i = 0; i < arenaLines.Length; i++)
                {
                    LineRenderer line = arenaLines[i];
                    if (line == null)
                        continue;

                    Color tint = Color.white;
                    if (reducedEffects && line.sharedMaterial == gridLineMaterial)
                        tint = new Color(0.4f, 0.4f, 0.4f, 1f);
                    else if (reducedEffects && line.sharedMaterial == borderLineMaterial)
                        tint = new Color(0.7f, 0.7f, 0.7f, 1f);

                    line.startColor = tint;
                    line.endColor = tint;
                }
            }

            if (reducedEffectsButtonText != null)
            {
                reducedEffectsButtonText.text = reducedEffects ? "VISUALS: REDUCED" : "VISUALS: STANDARD";
                reducedEffectsButtonText.color = reducedEffects ? HexColor("FFD166") : HexColor("00F0FF");
            }

            settingsPanel?.SetReducedMotionWithoutNotify(reducedEffects);
        }

        private void TriggerScreenPulse(Color color, float intensity)
        {
            float comfortScale = reducedEffects ? 0.38f : 1f;
            float pulse = Mathf.Clamp01(intensity * comfortScale * postFxIntensity);
            if (pulse <= 0.001f)
                return;

            screenPulseColor = color;
            screenPulseStrength = Mathf.Max(screenPulseStrength, pulse);
            if (runtimeScreenOverlayMaterial != null && runtimeScreenOverlayMaterial.HasProperty("_ImpactColor"))
                runtimeScreenOverlayMaterial.SetColor("_ImpactColor", screenPulseColor);
        }

        private void UpdateScreenPulse()
        {
            screenPulseStrength = Mathf.MoveTowards(screenPulseStrength, 0f, Time.unscaledDeltaTime * 2.6f);
            if (runtimeScreenOverlayMaterial != null && runtimeScreenOverlayMaterial.HasProperty("_ImpactPulse"))
                runtimeScreenOverlayMaterial.SetFloat("_ImpactPulse", screenPulseStrength);

            if (runtimeVignette != null)
            {
                float effectScale = postFxIntensity * (reducedEffects ? 0.4f : 1f);
                runtimeVignette.intensity.value = Mathf.Lerp(0.08f, 0.26f, effectScale) + screenPulseStrength * 0.32f;
            }
            if (runtimeChromatic != null)
            {
                float effectScale = postFxIntensity * (reducedEffects ? 0.4f : 1f);
                runtimeChromatic.intensity.value = Mathf.Lerp(0.004f, 0.065f, effectScale) + screenPulseStrength * 0.11f;
            }
        }

        private void UpdateCinematicCamera()
        {
            if (cinematicTargetTransform == null)
                return;

            Vector3 offset = Vector3.zero;
            if (gameState == CoreShiftGameState.Title && !reducedEffects)
            {
                float time = Time.unscaledTime;
                offset.x = Mathf.Sin(time * 0.19f) * 0.42f;
                offset.y = Mathf.Sin(time * 0.13f + 1.1f) * 0.26f;

                Mouse mouse = Mouse.current;
                if (mouse != null && Screen.width > 0 && Screen.height > 0)
                {
                    Vector2 pointer = mouse.position.ReadValue();
                    Vector2 parallax = new Vector2(pointer.x / Screen.width - 0.5f, pointer.y / Screen.height - 0.5f);
                    offset += new Vector3(parallax.x * 0.26f, parallax.y * 0.18f, 0f);
                }
            }
            else if (controlledActor != null && controlledActor.IsAlive)
            {
                Vector2 actorLook = controlledActor.Position * 0.09f;
                offset = Vector3.ClampMagnitude(new Vector3(actorLook.x, actorLook.y, 0f), 0.42f);
            }

            Vector3 target = cinematicCameraHome + offset;
            float smoothTime = gameState == CoreShiftGameState.Title ? 0.62f : 0.24f;
            cinematicTargetTransform.position = Vector3.SmoothDamp(
                cinematicTargetTransform.position,
                target,
                ref cinematicCameraVelocity,
                smoothTime,
                Mathf.Infinity,
                Time.unscaledDeltaTime);
        }

        private bool GameplayInputsAreReleased()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
                return false;
            if (keyboard == null)
                return true;

            return !keyboard.wKey.isPressed && !keyboard.aKey.isPressed && !keyboard.sKey.isPressed && !keyboard.dKey.isPressed &&
                   !keyboard.upArrowKey.isPressed && !keyboard.downArrowKey.isPressed && !keyboard.leftArrowKey.isPressed && !keyboard.rightArrowKey.isPressed &&
                   !keyboard.leftShiftKey.isPressed && !keyboard.rightShiftKey.isPressed && !keyboard.spaceKey.isPressed && !keyboard.qKey.isPressed;
        }

        private static bool WasPressedThisFrame(Key key)
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard[key].wasPressedThisFrame;
        }

        private CoreShiftActor FindActor(int actorId)
        {
            if (actorId == 0 || actors == null)
                return null;

            for (int i = 0; i < actors.Length; i++)
            {
                CoreShiftActor actor = actors[i];
                if (actor != null && actor.IsAlive && actor.ActorId == actorId)
                    return actor;
            }

            return null;
        }

        private void DestroyRuntimeResources()
        {
            Destroy(lightMesh);
            Destroy(heavyMesh);
            Destroy(projectileMesh);
            Destroy(playerFillMaterial);
            Destroy(enemyFillMaterial);
            Destroy(projectilePlayerMaterial);
            Destroy(projectileEnemyMaterial);
            Destroy(cyanLineMaterial);
            Destroy(goldLineMaterial);
            Destroy(magentaLineMaterial);
            Destroy(whiteLineMaterial);
            Destroy(orangeLineMaterial);
            Destroy(gridLineMaterial);
            Destroy(borderLineMaterial);
            Destroy(runtimeSpriteMaterial);
        }

        private static Material CreateMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            Material material = new Material(shader);
            material.color = color;
            return material;
        }

        private Material CreateLineMaterial(Color color, float emissionStrength, float pulseSpeed, float pulseAmount)
        {
            Material material;
            if (neonLineMaterialTemplate != null)
            {
                material = new Material(neonLineMaterialTemplate);
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                    shader = Shader.Find("Sprites/Default");
                material = new Material(shader);
            }

            material.color = color;
            if (material.HasProperty("_EmissionStrength"))
                material.SetFloat("_EmissionStrength", emissionStrength);
            if (material.HasProperty("_PulseSpeed"))
                material.SetFloat("_PulseSpeed", pulseSpeed);
            if (material.HasProperty("_PulseAmount"))
                material.SetFloat("_PulseAmount", pulseAmount);
            return material;
        }

        private static Mesh CreatePolygonMesh(string name, Vector2[] points)
        {
            Mesh mesh = new Mesh { name = name };
            Vector3[] vertices = new Vector3[points.Length];
            int[] triangles = new int[(points.Length - 2) * 3];
            for (int i = 0; i < points.Length; i++)
                vertices[i] = new Vector3(points[i].x, points[i].y, 0f);
            for (int i = 0; i < points.Length - 2; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 2;
                triangles[i * 3 + 2] = i + 1;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector2[] ClosePolygon(Vector2[] points)
        {
            Vector2[] closed = new Vector2[points.Length + 1];
            for (int i = 0; i < points.Length; i++)
                closed[i] = points[i];
            closed[points.Length] = points[0];
            return closed;
        }

        private static Vector3[] ToVector3(Vector2[] points, float z)
        {
            Vector3[] converted = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
                converted[i] = new Vector3(points[i].x, points[i].y, z);
            return converted;
        }

        private static LineRenderer CreateWorldLine(Transform parent, Vector2 start, Vector2 end, Material material, float width, float z)
        {
            GameObject lineObject = new GameObject("Arena Line");
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = width;
            line.endWidth = width;
            line.sharedMaterial = material;
            line.startColor = Color.white;
            line.endColor = Color.white;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.SetPosition(0, new Vector3(start.x, start.y, z));
            line.SetPosition(1, new Vector3(end.x, end.y, z));
            return line;
        }

        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(radians);
            float cos = Mathf.Cos(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }

        private static bool SegmentCircleFraction(Vector2 start, Vector2 end, Vector2 center, float radius, out float fraction)
        {
            Vector2 segment = end - start;
            float lengthSquared = Vector2.Dot(segment, segment);
            if (lengthSquared <= 0.000001f)
            {
                fraction = 0f;
                return (start - center).sqrMagnitude <= radius * radius;
            }

            Vector2 offset = start - center;
            float a = lengthSquared;
            float b = 2f * Vector2.Dot(offset, segment);
            float c = Vector2.Dot(offset, offset) - radius * radius;
            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f)
            {
                fraction = 0f;
                return false;
            }

            float root = Mathf.Sqrt(discriminant);
            float t = (-b - root) / (2f * a);
            if (t < 0f || t > 1f)
            {
                t = (-b + root) / (2f * a);
                if (t < 0f || t > 1f)
                {
                    fraction = 0f;
                    return false;
                }
            }

            fraction = t;
            return true;
        }

        private static float FindWallFraction(Vector2 from, Vector2 to, float halfWidth, float halfHeight)
        {
            float fraction = 1f;
            Vector2 delta = to - from;
            if (to.x < -halfWidth && delta.x < 0f)
                fraction = Mathf.Min(fraction, (-halfWidth - from.x) / delta.x);
            else if (to.x > halfWidth && delta.x > 0f)
                fraction = Mathf.Min(fraction, (halfWidth - from.x) / delta.x);

            if (to.y < -halfHeight && delta.y < 0f)
                fraction = Mathf.Min(fraction, (-halfHeight - from.y) / delta.y);
            else if (to.y > halfHeight && delta.y > 0f)
                fraction = Mathf.Min(fraction, (halfHeight - from.y) / delta.y);

            return Mathf.Clamp01(fraction);
        }

        private static Color HexColor(string value)
        {
            if (ColorUtility.TryParseHtmlString("#" + value, out Color color))
                return color;
            return Color.white;
        }

        private static Color ApplyUiTextColor(Color source)
        {
            string key = ColorUtility.ToHtmlStringRGB(source).ToUpperInvariant();
            Color mapped = source;
            switch (key)
            {
                case "53F1D0":
                case "9BFFE9":
                case "00F0FF":
                case "00D8E8":
                case "8AFCFF":
                    mapped = UiLime;
                    break;
                case "FFC85A":
                case "FFD166":
                case "FFAB5C":
                case "FF6684":
                case "FF6487":
                case "FF3366":
                case "F02E62":
                    mapped = UiCoral;
                    break;
                case "EDF6F2":
                case "D7E7E2":
                case "E3F8FC":
                case "DDFBFF":
                case "FFFFFF":
                    mapped = UiPaper;
                    break;
                case "8AA3A8":
                case "A9C2CD":
                case "B7C9C5":
                case "728C98":
                    mapped = UiMuted;
                    break;
                case "27434A":
                    mapped = new Color32(117, 109, 88, 255);
                    break;
                case "07131D":
                    mapped = UiInk;
                    break;
            }
            mapped.a = source.a;
            return mapped;
        }

        private static Color ApplyUiSurfaceColor(Color source)
        {
            string key = ColorUtility.ToHtmlStringRGB(source).ToUpperInvariant();
            Color mapped = source;
            if (key == "0D1C24")
                mapped = UiInk;
            else if (key == "142A32")
                mapped = UiRaised;
            mapped.a = source.a;
            return mapped;
        }
    }
}
