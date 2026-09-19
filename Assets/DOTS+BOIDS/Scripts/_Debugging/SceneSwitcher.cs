using Unity.Entities;
using UnityEngine;

public class SceneSwitcher : MonoBehaviour
{
    public void SwitchScene(string sceneName)
    {
        World world = World.DefaultGameObjectInjectionWorld;

        if (world != null)
        {
            world.Dispose();
            World.DefaultGameObjectInjectionWorld = null;
        }

        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);

        DefaultWorldInitialization.Initialize("Default World", false);
    }
}
