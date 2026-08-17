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
                Crashlytics.Log("App start, Firebase ready");
                Debug.Log($"[Firebase] Ready, uid={SystemInfo.deviceUniqueIdentifier}");
                _ = RemoteConfigService.Instance.LoadConfig();
            }
            else
            {
                Debug.LogError($"[Firebase] Không dùng được: {task.Result}");
            }
        });
    }
}
