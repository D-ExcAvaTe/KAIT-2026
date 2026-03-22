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

    public Entity        SelectedEntity      { get; private set; } = Entity.Null;
    public SelectionType CurrentType         { get; private set; } = SelectionType.None;
    public bool          HasFollowTarget     => CurrentType == SelectionType.Boid;
    public Vector3       FollowWorldPosition { get; private set; }

    public BoidData   SelectedBoidData   { get; private set; }
    public BoidConfig SelectedBoidConfig { get; private set; }
    public TowerData  SelectedTowerData  { get; private set; }

    public event Action<Entity, SelectionType> OnSelectionChanged;

    [Tooltip("Max screen distance in percentage from entity center to count as a hit")]
    [SerializeField] private float m_pickRadiusPercent = 5;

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
        _em  = World.DefaultGameObjectInjectionWorld.EntityManager;
        _cam = Camera.main;
        
        GetQueries();

        InputManager.Instance.Select.performed += OnSelect;
        InputManager.Instance.Cancel.performed += OnCancel;
    }

    private void GetQueries()
    {
        _em         = World.DefaultGameObjectInjectionWorld.EntityManager;
        _boidQuery  = _em.CreateEntityQuery(typeof(BoidData),  typeof(LocalTransform));
        _towerQuery = _em.CreateEntityQuery(typeof(TowerData), typeof(LocalTransform));
    }

    private void OnDestroy()
    {
        if (InputManager.Instance == null) return;
        InputManager.Instance.Select.performed -= OnSelect;
        InputManager.Instance.Cancel.performed -= OnCancel;
    }

    // ── Callbacks ─────────────────────────────────────────────────────────────

    private void OnSelect(InputAction.CallbackContext context)
    {
        // Right-click during placement → cancel placement only
        if (TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsPlacing)
        {
            TowerPlacementManager.Instance.Cancel();
            return;
        }

        Vector2 mousePos = Mouse.current.position.ReadValue();

        // get fresh query to avoid stale data and stupid null errors
        GetQueries();
        
        if (TryPickEntity(_boidQuery, mousePos, out Entity boidEntity))
        {
            SelectedBoidData = _em.GetComponentData<BoidData>(boidEntity);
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

        Deselect();
    }

    private void OnCancel(InputAction.CallbackContext context)
    {
        Deselect();
    }

    // ── Per-frame ECS refresh ─────────────────────────────────────────────────

    private void Update()
    {
        if (!_em.Exists(SelectedEntity) && SelectedEntity != Entity.Null)
        {
            Deselect();
            return;
        }
        
        if (HasFollowTarget)
        {
            // if (!_em.Exists(SelectedEntity)) { Deselect(); return; }
            float3 p = _em.GetComponentData<LocalTransform>(SelectedEntity).Position;
            FollowWorldPosition = new Vector3(p.x, p.y, p.z);
            SelectedBoidData    = _em.GetComponentData<BoidData>(SelectedEntity);
        }

        if (CurrentType == SelectionType.Tower && _em.Exists(SelectedEntity))
            SelectedTowerData = _em.GetComponentData<TowerData>(SelectedEntity);
    }

    // ─────────────────────────────────────────────────────────────────────────

    public void Deselect()
    {
        if (CurrentType == SelectionType.None) return;
        SelectedEntity = Entity.Null;
        CurrentType    = SelectionType.None;
        OnSelectionChanged?.Invoke(Entity.Null, SelectionType.None);
    }

    /// <summary>
    /// Find the distance from entities in the query to mouse screen position
    /// and scale the distance by the screen size then pick the closest entity
    /// within the m_pickRadiusPx distance
    /// </summary>
    private bool TryPickEntity(EntityQuery query, Vector2 mouseScreenPos, out Entity picked)
    {
        picked = Entity.Null;
        Vector2 best = Vector2.one * m_pickRadiusPercent;

        if (query.IsEmpty) return false;
        NativeArray<Entity>         entities   = query.ToEntityArray(Allocator.Temp);
        NativeArray<LocalTransform> transforms = query.ToComponentDataArray<LocalTransform>(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            Vector3 screenPos = _cam.WorldToScreenPoint(transforms[i].Position);
            if (screenPos.z < 0f) continue;
            
            float scaledDistX = math.abs(screenPos.x - mouseScreenPos.x) / Screen.width * 100;
            float scaledDistY = math.abs(screenPos.y - mouseScreenPos.y) / Screen.height * 100;
            Vector2 scaledPos = new Vector2(scaledDistX, scaledDistY);
            
            if (scaledPos.x < best.x && scaledPos.y < best.y)
            {
                best = scaledPos; 
                picked = entities[i];
            }
        }

        entities.Dispose();
        transforms.Dispose();
        return picked != Entity.Null;
    }

    private void Select(Entity entity, SelectionType type)
    {
        if (entity == SelectedEntity) return;
        if (CurrentType != SelectionType.None) Deselect();
        
        SelectedEntity = entity;
        CurrentType    = type;
        OnSelectionChanged?.Invoke(entity, type);
    }
}