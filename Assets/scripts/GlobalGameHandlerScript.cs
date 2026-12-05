using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Persistent root that carries the theme handler between scenes.</summary>
public class GlobalGameHandlerScript : MonoBehaviour
{
    public static GameObject _instance;

    void Awake()
    {
        if (_instance != null && _instance != gameObject)
        {
            Destroy(gameObject);
            return;
        }
        _instance = gameObject;
        DontDestroyOnLoad(gameObject);
        Application.targetFrameRate = 60;
    }

    public string GetActiveScene() => SceneManager.GetActiveScene().name;
}
