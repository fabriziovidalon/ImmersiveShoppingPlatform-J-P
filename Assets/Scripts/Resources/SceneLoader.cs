using UnityEngine;

public class SceneLoader : MonoBehaviour
{
    public void GoTo(string sceneName) => SceneTransition.Load(sceneName);
}