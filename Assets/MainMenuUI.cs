using UnityEngine;

public class MainMenuUI : MonoBehaviour
{
    public void LoadScene(int sceneIndex)
    {
        SceneLoader.Instance?.LoadScene(sceneIndex);
    }
}
