using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Runtime controls for quickly comparing deliberately exaggerated steering
/// weights. A preset stops the automated matrix runner, applies one weight
/// change, clears the current agents, and starts a fresh spawn in the same
/// experiment scene.
/// </summary>
public sealed class BoidsSensitivityPresetUI : MonoBehaviour
{
    // Each steering force is individually clamped before its weight is applied.
    // A value of 32 makes the selected force decisively stronger than all of
    // the remaining baseline forces combined, producing a clear visual failure mode.
    private const float ExtremeWeight = 0f;

    private readonly struct PresetDefinition
    {
        public readonly string Label;
        public readonly float Separation;
        public readonly float Alignment;
        public readonly float Cohesion;
        public readonly float Flow;
        public readonly float Avoidance;

        public PresetDefinition(string label, float separation, float alignment, float cohesion, float flow, float avoidance)
        {
            Label = label;
            Separation = separation;
            Alignment = alignment;
            Cohesion = cohesion;
            Flow = flow;
            Avoidance = avoidance;
        }
    }

    private static readonly PresetDefinition[] Presets =
    {
        new PresetDefinition("Our thing", 8f, 5f, 2f, 4.5f, 5f),
        new PresetDefinition("Baseline", 5f, 5f, 5f, 5f, 5f),
        new PresetDefinition("No Separation", ExtremeWeight, 5f, 5f, 5f, 5f),
        new PresetDefinition("No Alignment", 5f, ExtremeWeight, 5f, 5f, 5f),
        new PresetDefinition("No Cohesion", 5f, 5f, ExtremeWeight, 5f, 5f),
        new PresetDefinition("No Flow Field", 8f, 5f, 2f, ExtremeWeight, 5f),
        new PresetDefinition("No Avoidance", 5f, 5f, 5f, 5f, ExtremeWeight)
    };

    private static BoidsSensitivityPresetUI _instance;

    private World _world;
    private EntityQuery _runQuery;
    private EntityQuery _configQuery;
    private EntityQuery _metricsQuery;
    private EntityQuery _spawnerQuery;
    private EntityQuery _agentQuery;
    private bool _queriesCreated;
    private GameObject _canvasObject;
    private Text _statusText;
    private Texture2D _uiTexture;
    private Sprite _uiSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null)
            return;

        GameObject root = new GameObject("Boids Sensitivity Preset UI");
        _instance = root.AddComponent<BoidsSensitivityPresetUI>();
        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    private void Update()
    {
        if (!TryBindExperimentWorld())
        {
            ClearCanvas();
            return;
        }

        if (_canvasObject == null)
            BuildCanvas();
    }

    private bool TryBindExperimentWorld()
    {
        World world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated)
            return false;

        if (_world != world || !_queriesCreated)
        {
            DisposeQueries();
            _world = world;
            EntityManager entityManager = world.EntityManager;
            _runQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidsExperimentRunState>());
            _configQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidConfig>());
            _metricsQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidsExperimentMetrics>());
            _spawnerQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidSpawner>());
            _agentQuery = entityManager.CreateEntityQuery(ComponentType.ReadOnly<BoidsExperimentAgentTag>());
            _queriesCreated = true;
        }

        return _runQuery.CalculateEntityCount() == 1 &&
               _configQuery.CalculateEntityCount() == 1 &&
               _metricsQuery.CalculateEntityCount() == 1 &&
               !_spawnerQuery.IsEmpty;
    }

    private void BuildCanvas()
    {
        EnsureEventSystem();

        _canvasObject = new GameObject(
            "Boids Sensitivity Preset Panel",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        _canvasObject.transform.SetParent(transform, false);

        Canvas canvas = _canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = _canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panelObject = new GameObject(
            "Preset Panel",
            typeof(RectTransform),
            typeof(Image),
            typeof(VerticalLayoutGroup));
        panelObject.transform.SetParent(_canvasObject.transform, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -24f);
        panelRect.sizeDelta = new Vector2(360f, 520f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.sprite = GetUiSprite();
        panelImage.type = Image.Type.Simple;
        panelImage.color = new Color(0.025f, 0.04f, 0.07f, 0.94f);

        VerticalLayoutGroup layout = panelObject.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 16, 16);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        AddText(panelObject.transform, "Boid behavior presets", 23, Color.white, 40f, FontStyle.Bold);
        AddText(panelObject.transform, "Press a button to reset the flock with exaggerated weights.", 14,
            new Color(0.72f, 0.78f, 0.86f), 38f, FontStyle.Normal);
        AddText(panelObject.transform, "Drag the orange goal marker or click the ground to move it.", 13,
            new Color(1f, 0.65f, 0.25f), 34f, FontStyle.Normal);

        foreach (PresetDefinition preset in Presets)
            AddPresetButton(panelObject.transform, preset);

        _statusText = AddText(panelObject.transform, "Waiting for preset selection", 13,
            new Color(0.55f, 0.9f, 0.72f), 34f, FontStyle.Normal);
    }

    private Text AddText(Transform parent, string content, int fontSize, Color color, float height, FontStyle style)
    {
        GameObject textObject = new GameObject(content, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        LayoutElement layout = textObject.GetComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;
        return text;
    }

    private void AddPresetButton(Transform parent, PresetDefinition preset)
    {
        GameObject buttonObject = new GameObject(
            preset.Label,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = GetUiSprite();
        image.type = Image.Type.Simple;
        image.color = new Color(0.10f, 0.18f, 0.28f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.10f, 0.18f, 0.28f, 1f);
        colors.highlightedColor = new Color(0.16f, 0.34f, 0.48f, 1f);
        colors.pressedColor = new Color(0.08f, 0.52f, 0.42f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        LayoutElement layout = buttonObject.GetComponent<LayoutElement>();
        layout.minHeight = 42f;
        layout.preferredHeight = 42f;

        Text label = AddText(buttonObject.transform, preset.Label, 16, Color.white, 42f, FontStyle.Normal);
        label.alignment = TextAnchor.MiddleCenter;
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(10f, 0f);
        labelRect.offsetMax = new Vector2(-10f, 0f);

        button.onClick.AddListener(() => ApplyPreset(preset));
    }

    private void ApplyPreset(PresetDefinition preset)
    {
        if (_world == null || !_world.IsCreated || !TryBindExperimentWorld())
        {
            SetStatus("Experiment world is not ready yet.", Color.yellow);
            return;
        }

        EntityManager entityManager = _world.EntityManager;
        Entity configEntity = _configQuery.GetSingletonEntity();
        BoidConfig config = entityManager.GetComponentData<BoidConfig>(configEntity);
        config.separationWeight = preset.Separation;
        config.alignmentWeight = preset.Alignment;
        config.cohesionWeight = preset.Cohesion;
        config.flowFieldWeight = preset.Flow;
        config.avoidanceWeight = preset.Avoidance;
        entityManager.SetComponentData(configEntity, config);

        // Stop the automated OFAT runner so it cannot overwrite the preset on
        // the next frame. The spawner then starts a fresh flock below.
        Entity runEntity = _runQuery.GetSingletonEntity();
        BoidsExperimentRunState run = entityManager.GetComponentData<BoidsExperimentRunState>(runEntity);
        run.Phase = BoidsExperimentPhase.Idle;
        run.ConfigurationIndex = 0;
        run.RunIndex = 0;
        run.Elapsed = 0f;
        run.OutputInitialized = true;
        run.MetricsVersion++;
        entityManager.SetComponentData(runEntity, run);

        DestroyExperimentAgents(entityManager);

        NativeArray<Entity> spawnerEntities = _spawnerQuery.ToEntityArray(Allocator.Temp);
        foreach (Entity spawnerEntity in spawnerEntities)
        {
            BoidSpawner spawner = entityManager.GetComponentData<BoidSpawner>(spawnerEntity);
            spawner.hasSpawned = false;
            spawner.spawnCount = run.AgentCount;
            spawner.spawnRadius = run.SpawnRadius;
            spawner.randomSeed = run.FirstSeed;
            entityManager.SetComponentData(spawnerEntity, spawner);
        }
        spawnerEntities.Dispose();

        BoidsExperimentMetrics metrics = entityManager.GetComponentData<BoidsExperimentMetrics>(
            _metricsQuery.GetSingletonEntity());
        metrics = new BoidsExperimentMetrics { MetricsVersion = run.MetricsVersion };
        entityManager.SetComponentData(_metricsQuery.GetSingletonEntity(), metrics);

        SetStatus($"Active: {preset.Label}\nWeights: S {preset.Separation:0.##}  A {preset.Alignment:0.##}  C {preset.Cohesion:0.##}  F {preset.Flow:0.##}  O {preset.Avoidance:0.##}",
            new Color(0.55f, 0.9f, 0.72f));
    }

    private void DestroyExperimentAgents(EntityManager entityManager)
    {
        // Destroy each prefab root separately. DestroyEntity(Entity) expands its
        // LinkedEntityGroup, while DestroyEntity(EntityQuery) requires every
        // linked rendering child to match the root-only experiment tag query.
        NativeArray<Entity> agents = _agentQuery.ToEntityArray(Allocator.Temp);
        EntityCommandBuffer ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (Entity agent in agents)
        {
            if (entityManager.Exists(agent))
                ecb.DestroyEntity(agent);
        }

        ecb.Playback(entityManager);
        ecb.Dispose();
        agents.Dispose();
    }

    private void SetStatus(string content, Color color)
    {
        if (_statusText == null)
            return;
        _statusText.text = content;
        _statusText.color = color;
    }

    private Sprite GetUiSprite()
    {
        if (_uiSprite != null)
            return _uiSprite;

        _uiTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            name = "BoidsSensitivityUITexture",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        _uiTexture.SetPixel(0, 0, Color.white);
        _uiTexture.Apply();
        _uiSprite = Sprite.Create(
            _uiTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f);
        _uiSprite.name = "BoidsSensitivityUISprite";
        return _uiSprite;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject eventSystemObject = new GameObject(
            "Boids Sensitivity EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        eventSystemObject.GetComponent<EventSystem>().firstSelectedGameObject = null;
    }

    private void ClearCanvas()
    {
        if (_canvasObject == null)
            return;

        Destroy(_canvasObject);
        _canvasObject = null;
        _statusText = null;
    }

    private void DisposeQueries()
    {
        if (!_queriesCreated)
            return;

        // A disposed World has already released its query storage. Calling
        // EntityQuery.Dispose afterward dereferences that released storage,
        // which happens when leaving Play Mode with domain reload disabled.
        if (_world != null && _world.IsCreated)
        {
            _runQuery.Dispose();
            _configQuery.Dispose();
            _metricsQuery.Dispose();
            _spawnerQuery.Dispose();
            _agentQuery.Dispose();
        }

        _queriesCreated = false;
    }

    private void OnDestroy()
    {
        ClearCanvas();
        DisposeQueries();
        if (_uiSprite != null)
            Destroy(_uiSprite);
        if (_uiTexture != null)
            Destroy(_uiTexture);
        if (_instance == this)
            _instance = null;
    }
}
