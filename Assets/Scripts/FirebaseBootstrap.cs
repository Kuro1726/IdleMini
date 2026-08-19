using Firebase;
using Firebase.Crashlytics;
using Firebase.Extensions;
using Firebase.Firestore;
using UnityEngine;

public class FirebaseBootstrap : MonoBehaviour
{
    public static bool IsReady { get; private set; }

    // P4-D1: giu lai de P4-D2 tu Stop() khi khong can nghe nua (tranh leak listener).
    public static ListenerRegistration PlayerListenerRegistration { get; private set; }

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

                // P4-D1: sau khi co save ban dau, lang nghe tiep de UI tu cap nhat khi server doi.
                PlayerListenerRegistration = FirestoreService.Instance.ListenToPlayer(
                    playerSave => TapGold.Instance.ApplyRealtimeGold(playerSave.Gold));
            }
            else
            {
                Debug.LogError($"[Firebase] Không dùng được: {task.Result}");
            }
        });
    }

    // P4-D2: khong Stop() thi listener song mai ke ca sau khi khong con ai dung ket qua cua no -
    // leak listener la bug hay gap khi man hinh mo/dong nhieu lan (o day chi co 1 man hinh song
    // suot vong doi app nen se Stop() luc app that su tat, GameObject nay bi Destroy).
    void OnDestroy()
    {
        PlayerListenerRegistration?.Stop();
    }
}
