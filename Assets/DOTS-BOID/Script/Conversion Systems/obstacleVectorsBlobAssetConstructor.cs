using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;
using UnityEngine;

// 1. ส่วนของข้อมูล (Blob Data)
// ถ้าคุณมี Struct นี้ประกาศไว้ที่ไฟล์อื่นแล้ว ให้ลบส่วนนี้ออกนะครับ
public struct ObstacleBlobData
{
    public BlobArray<float3> directions;
}

// 2. ส่วนของ Component ที่จะเก็บ BlobReference
// ถ้าคุณมี Struct นี้ประกาศไว้ที่ไฟล์อื่นแล้ว ให้ลบส่วนนี้ออกนะครับ
public struct ObstacleBlobComponent : IComponentData
{
    public BlobAssetReference<ObstacleBlobData> blobReference;
}

// 3. ส่วนของ Authoring (แปะใส่ GameObject)
public class ObstacleVectorsAuthoring : MonoBehaviour
{
    public int numViewDirections = 300;

    // 4. ส่วนของ Baker (ทำงานตอน Subscene Bake)
    class Baker : Baker<ObstacleVectorsAuthoring>
    {
        public override void Bake(ObstacleVectorsAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None); // ไม่จำเป็นต้องมี Transform

            // สร้าง Blob Asset
            using (var builder = new BlobBuilder(Allocator.Temp))
            {
                ref var root = ref builder.ConstructRoot<ObstacleBlobData>();
                var arrayBuilder = builder.Allocate(ref root.directions, authoring.numViewDirections);

                // Logic คำนวณทิศทาง (Fibonacci Sphere)
                float goldenRatio = (1 + math.sqrt(5)) / 2;
                float angleIncrement = math.PI * 2 * goldenRatio;

                for (int i = 0; i < authoring.numViewDirections; i++)
                {
                    float t = (float)i / authoring.numViewDirections;
                    float inclination = math.acos(1 - 2 * t);
                    float azimuth = angleIncrement * i;

                    float x = math.sin(inclination) * math.cos(azimuth);
                    float y = math.sin(inclination) * math.sin(azimuth);
                    float z = math.cos(inclination);

                    // เก็บค่าลงใน Blob Array
                    arrayBuilder[i] = new float3(x, y, z);
                }

                // สร้าง Reference และ Add Component
                var blobReference = builder.CreateBlobAssetReference<ObstacleBlobData>(Allocator.Persistent);
                AddComponent(entity, new ObstacleBlobComponent { blobReference = blobReference });
            }
        }
    }
}