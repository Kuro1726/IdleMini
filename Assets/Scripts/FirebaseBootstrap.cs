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
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(async task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                IsReady = true;
                Crashlytics.Log("App start, Firebase ready");
                Debug.Log("[Firebase] Ready");

                // P3-B1: cho doi Auth tra ve uid that roi moi SetUserId, thay vi dung deviceUniqueIdentifier tam bo.
                await AuthService.Instance.SignInAnonymous();
                Crashlytics.SetUserId(AuthService.Instance.Uid);

                _ = RemoteConfigService.Instance.LoadConfig();

                // P4-A6: load save cu (neu co) ngay luc mo app, truoc khi nguoi choi kip tap.
                var save = await FirestoreService.Instance.LoadPlayer();
                if (save != null) TapGold.Instance.ApplyLoadedSave(save);
            }
            else
            {
                Debug.LogError($"[Firebase] Không dùng được: {task.Result}");
            }
        });
    }
}
