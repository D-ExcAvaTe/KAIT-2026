using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Entities;

//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"

public class TimeDebugManager : MonoBehaviour
{
    public void SetTimeScale(float timeScale)
    {
        Time.timeScale = timeScale;
    }

    void Update()
    {
        lightVisual.transform.Rotate(0f, dayCycleSpeed * Time.deltaTime, 0f);
    }
    [SerializeField] private GameObject lightVisual, lightDebug;
    [SerializeField] private float dayCycleSpeed = 1f;
    private bool isDebug = false;
    public void OnToggle(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) return;

        var em = world.EntityManager;
        var query = em.CreateEntityQuery(typeof(DebugModeData));
        if (!query.HasSingleton<DebugModeData>()) return;

        bool current = query.GetSingleton<DebugModeData>().isDebugOn;
        query.SetSingleton(new DebugModeData { isDebugOn = !current });

        query.Dispose();
        Debug.Log($"Obstacle Debug Mode: {!current}");

        isDebug = !isDebug;
        ToggleLight();
    }
    
    void ToggleLight()
    {
        lightVisual.SetActive(!isDebug);
        lightDebug.SetActive(isDebug);
    }
}