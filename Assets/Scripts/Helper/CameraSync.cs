using UnityEngine;

public class CameraSync : Syncer<CameraData>
{
    private Camera m_camera;
    private bool m_isActive;

    protected override CameraData CreateComponentData()
    {
        return new CameraData()
        {
            Position = m_camera.transform.position,
            Rotation = m_camera.transform.rotation.eulerAngles,
            IndexViewMatrix = m_camera.cameraToWorldMatrix,
            InverseProjectionMatrix = m_camera.projectionMatrix
        };
    }
    
    private void Start()
    {
        m_camera = Camera.main;
        if (m_camera == null) m_isActive = false;
        else m_isActive = true;
    }
    private void Update()
    {
        if (m_isActive) { Sync(); }
    }
}