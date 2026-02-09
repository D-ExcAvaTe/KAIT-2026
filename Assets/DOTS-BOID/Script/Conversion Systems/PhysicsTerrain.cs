using UnityEngine;
using Unity.Entities;
using Unity.Physics;
// using Unity.Physics.Authoring; // เอาออกถ้าไม่จำเป็น

public class PhysicsTerrain : MonoBehaviour
{
    // เปลี่ยนจาก PhysicsCategoryTags เป็น LayerMask
    [SerializeField] LayerMask belongsTo; 
    [SerializeField] LayerMask collidesWith;
    [SerializeField] int groupIndex;

    class Baker : Baker<PhysicsTerrain>
    {
        public override void Bake(PhysicsTerrain authoring)
        {
            var terrain = authoring.GetComponent<Terrain>();
            if (terrain == null) return;

            var entity = GetEntity(TransformUsageFlags.Renderable);

            // แปลง LayerMask (int) เป็น uint สำหรับ CollisionFilter
            CollisionFilter collisionFilter = new CollisionFilter
            {
                BelongsTo = (uint)authoring.belongsTo.value,
                CollidesWith = (uint)authoring.collidesWith.value,
                GroupIndex = authoring.groupIndex
            };

            // แก้ไขจุดที่ 1: MapHelper คืนค่าเป็น PhysicsCollider อยู่แล้ว ให้ Add เข้าไปตรงๆ
            var terrainColliderComponent = MapHelper.CreateTerrainCollider(terrain.terrainData, collisionFilter);
            AddComponent(entity, terrainColliderComponent);

            // แก้ไขจุดที่ 2: PhysicsWorldIndex เป็น Shared Component ต้องใช้ AddSharedComponent
            AddSharedComponent(entity, new PhysicsWorldIndex { Value = 0 });
        }
    }
}