using Firebase;
using Firebase.Extensions;
using UnityEngine;

public class FirebaseBootstrap : MonoBehaviour
{
    public static bool IsReady { get; private set; }

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                IsReady = true;
                Debug.Log("[Firebase] Ready");
            }
            else
            {
                Debug.LogError($"[Firebase] Không dùng được: {task.Result}");
            }
        });
    }
}
