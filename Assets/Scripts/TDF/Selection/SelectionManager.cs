using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;

public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }

    public enum SelectionType { None, Boid, Tower }

    // ── Public state ─────────────────────────────────────────────────────────
    public Entity        SelectedEntity      { get; private set; } = Entity.Null;
    public SelectionType CurrentType         { get; private set; } = SelectionType.None;
    public bool          HasFollowTarget     => CurrentType == SelectionType.Boid;
    public Vector3       FollowWorldPosition { get; private set; }

    public BoidData   SelectedBoidData   { get; private set; }
    public BoidConfig SelectedBoidConfig { get; private set; }
    public TowerData  SelectedTowerData  { get; private set; }

    public event Action<Entity, SelectionType> OnSelectionChanged;

    [Tooltip("Max pixels from entity screen position before click is ignored")]
    [SerializeField] private float m_pickRadiusPx = 28f;

    private EntityManager _em;
    private EntityQuery   _boidQuery;
    private EntityQuery   _towerQuery;
    private Camera        _cam;

    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        _em = World.DefaultGameObjectInjectionWorld.EntityManager;

        // BoidData only — BoidConfig might not be on every boid (e.g. spawned from prefab
        // that only has BoidAuthoring). Fetch BoidConfig separately after picking.
        _boidQuery  = _em.CreateEntityQuery(typeof(BoidData), typeof(LocalTransform));
        _towerQuery = _em.CreateEntityQuery(typeof(TowerData), typeof(LocalTransform));
        _cam = Camera.main;
    }

    private void Update()
    {
        // ── Poll left click directly — no InputAction subscription ───────────
        // This is intentionally independent of TargetManager so both can react
        // to the same click without any ordering or consumption concerns.
        if (Mouse.current.leftButton.wasPressedThisFrame)
            HandleClick();

        // ESC or right-click → deselect
        if (Keyboard.current.escapeKey.wasPressedThisFrame ||
            Mouse.current.rightButton.wasPressedThisFrame)
            Deselect();

        // ── Keep follow + data fresh every frame while something is selected ──
        if (HasFollowTarget)
        {
            if (!_em.Exists(SelectedEntity)) { Deselect(); return; }
            float3 p = _em.GetComponentData<LocalTransform>(SelectedEntity).Position;
            FollowWorldPosition = new Vector3(p.x, p.y, p.z);
            SelectedBoidData    = _em.GetComponentData<BoidData>(SelectedEntity);
        }

        if (CurrentType == SelectionType.Tower && _em.Exists(SelectedEntity))
            SelectedTowerData = _em.GetComponentData<TowerData>(SelectedEntity);
    }

    private void HandleClick()
    {
        // Don't steal clicks during tower placement
        if (TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsPlacing)
            return;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        // Try boids first — they're the more interesting selection target
        if (TryPickEntity(_boidQuery, mousePos, out Entity boidEntity))
        {
            SelectedBoidData = _em.GetComponentData<BoidData>(boidEntity);

            // BoidConfig is optional — fetch only if present
            if (_em.HasComponent<BoidConfig>(boidEntity))
                SelectedBoidConfig = _em.GetComponentData<BoidConfig>(boidEntity);

            Select(boidEntity, SelectionType.Boid);
            return;
        }

        if (TryPickEntity(_towerQuery, mousePos, out Entity towerEntity))
        {
            SelectedTowerData = _em.GetComponentData<TowerData>(towerEntity);
            Select(towerEntity, SelectionType.Tower);
            return;
        }

        // Clicked empty space — do NOT deselect here.
        // Deselect via ESC or right-click only.
        // This way clicking ground to move the FlowField target never clears selection.
    }

    public void Deselect()
    {
        if (CurrentType == SelectionType.None) return; // already clear
        SelectedEntity = Entity.Null;
        CurrentType    = SelectionType.None;
        OnSelectionChanged?.Invoke(Entity.Null, SelectionType.None);
    }

    private bool TryPickEntity(EntityQuery query, Vector2 mouseScreenPos, out Entity picked)
    {
        picked = Entity.Null;
        float best = m_pickRadiusPx;

        NativeArray<Entity>         entities   = query.ToEntityArray(Allocator.Temp);
        NativeArray<LocalTransform> transforms = query.ToComponentDataArray<LocalTransform>(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            Vector3 screenPos = _cam.WorldToScreenPoint(transforms[i].Position);
            if (screenPos.z < 0f) continue;

            float d = Vector2.Distance(mouseScreenPos, new Vector2(screenPos.x, screenPos.y));
            if (d < best) { best = d; picked = entities[i]; }
        }

        entities.Dispose();
        transforms.Dispose();
        return picked != Entity.Null;
    }

    private void Select(Entity entity, SelectionType type)
    {
        SelectedEntity = entity;
        CurrentType    = type;
        OnSelectionChanged?.Invoke(entity, type);
    }
}