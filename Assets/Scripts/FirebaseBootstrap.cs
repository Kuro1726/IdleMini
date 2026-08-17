using Firebase;
using Firebase.Crashlytics;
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
                // Uid tam thoi cua thiet bi, Phase 3 se doi sang uid Auth that.
                Crashlytics.SetUserId(SystemInfo.deviceUniqueIdentifier);
                Debug.Log("[Firebase] Ready");
            }
            else
            {
                Debug.LogError($"[Firebase] Không dùng được: {task.Result}");
            }
        });
    }
}
