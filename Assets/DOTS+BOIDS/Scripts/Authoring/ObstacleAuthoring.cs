using System;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public enum ObstacleShape { Rectangle, Circle }

public struct ObstacleVisualTag : IComponentData { }
public struct ObstacleDebugTag  : IComponentData { }

public struct DebugModeData : IComponentData
{
    public bool isDebugOn;
}

// ── PARENT authoring — owns ObstacleData ──────────────────────────────────────
public class ObstacleAuthoring : MonoBehaviour
{
    [Header("Shape")]
    public ObstacleShape shape = ObstacleShape.Rectangle;
    //
    // [Header("Rectangle Settings")]
    // [Tooltip("XZ size. Leave (0,0) to auto-read from this GameObject's scale.")]
    // public Vector2 customSize = Vector2.zero;
    //
    // [Header("Circle Settings")]
    // [Tooltip("Radius. Leave 0 to auto-read from this GameObject's X scale / 2.")]
    // public float customRadius = 0f;

    public Collider col;

    private void OnValidate()
    {
        col = GetComponent<Collider>();
        if (col == null) return;

        switch (col)
        {
            case  BoxCollider c:
                shape = ObstacleShape.Rectangle;
                break;
            case SphereCollider c:
                shape = ObstacleShape.Circle;
                break;
        }
    }

    public class Baker : Baker<ObstacleAuthoring>
    {
        public override void Bake(ObstacleAuthoring authoring)
        {
            // Static obstacle — Renderable is correct (no runtime transform updates needed).
            // We bake the world position INTO ObstacleData so SpatialHashSystem never
            // needs to query LocalTransform (which Renderable doesn't create).
            Entity entity = GetEntity(TransformUsageFlags.Renderable);

            float3 worldPos    = (float3)authoring.transform.position;
            float3 halfExtents = authoring.col.bounds.size*0.5f;
            float radius = authoring.col.bounds.size.x / 2;

            // if (authoring.shape == ObstacleShape.Rectangle)
            // {
            //     Vector2 size = authoring.customSize.sqrMagnitude > 0f
            //         ? authoring.customSize
            //         : new Vector2(authoring.transform.lossyScale.x, authoring.transform.lossyScale.z);
            //     halfExtents = new float3(size.x * 0.5f, 0f, size.y * 0.5f);
            // }
            // else
            // {
            //     radius = authoring.col.bounds;
            //     // authoring.customRadius > 0f
            //     // ? authoring.customRadius
            //     // : authoring.transform.lossyScale.x * 0.5f;
            // }

            AddComponent(entity, new ObstacleData
            {
                shape       = authoring.shape == ObstacleShape.Circle
                                ? ObstacleShapeType.Circle
                                : ObstacleShapeType.Rectangle,
                halfExtents = halfExtents,
                radius      = radius,
                bakedPosition = worldPos   // ← position baked here, no LocalTransform needed
            });
        }
    }
}





// ── ECS component data ────────────────────────────────────────────────────────
public enum ObstacleShapeType : byte { Rectangle = 0, Circle = 1 }

public struct ObstacleData : IComponentData
{
    public ObstacleShapeType shape;
    public float3 halfExtents;   // Rectangle only
    public float  radius;        // Circle only
    public float3 bakedPosition; // World position baked at SubScene build time
}