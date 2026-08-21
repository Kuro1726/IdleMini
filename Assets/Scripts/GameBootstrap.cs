using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Crashlytics;
using Firebase.Firestore;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

// P7-1: gop lai toan bo Phase 0-6 thanh 1 luong khoi dong duy nhat, chay DUNG THU TU ghi trong plan
// (Firebase init -> Auth -> Crashlytics uid -> RemoteConfig -> Firestore -> Addressables -> gameplay).
// Doi ten tu FirebaseBootstrap: file/class doi ten nhung giu nguyen guid .meta nen scene khong bi dut day.
// P7-2: moi buoc gio co TIMEOUT RIENG (RunStepWithTimeout) - buoc nao qua StepTimeoutSeconds thi bi bo qua,
// khong lam treo ca bootstrap. Da bo ContinueWithOnMainThread (Firebase.Extensions) - chuyen sang await thuan
// nhu cac service khac trong project, can thiet de wrap Task.WhenAny cho ca Buoc 1.
// P7-3: Buoc 4 (RemoteConfig) + Buoc 5 (Firestore) + Buoc 6 (Addressables) chay SONG SONG bang Task.WhenAll -
// ca 3 Task duoc KHOI TAO (goi ham) truoc, roi moi wrap timeout va WhenAll.
// P7-4: man loading THAT - dung lai dung ky thuat doc handle.PercentComplete moi frame da lam o P6-E3 (khong
// phai thanh chay theo thoi gian gia), them text trang thai theo 3 cum plan yeu cau. Can 3 field UI gan trong
// Inspector (Slider/Text/panel goc) - xem huong dan wiring o cuoi file GameBootstrap.cs.
// Chua lam o buoc nay: 3 bai test that loi mang/Firebase/bundle (P7-5/6/7), boc try/catch tong cho loi khong
// luong truoc + Crashlytics.LogException (P7-8).
public class GameBootstrap : MonoBehaviour
{
    public static bool IsReady { get; private set; }

    // P4-D1: giu lai de P4-D2 tu Stop() khi khong can nghe nua (tranh leak listener).
    public static ListenerRegistration PlayerListenerRegistration { get; private set; }

    // P6-E2: handle DownloadDependenciesAsync cua Buoc 6, giu de Release() dung luc (khong Release ngay
    // sau await vi asset "avatar_1" con duoc AvatarPicker LoadAssetAsync lai o man hinh sau).
    AsyncOperationHandle _avatarBundleHandle;

    // P7-4: gan trong Inspector - xem huong dan wiring o comment cuoi file.
    [SerializeField] Slider loadingProgressSlider;
    [SerializeField] Text loadingStatusText;
    [SerializeField] GameObject loadingScreenRoot;

    // P7-2: 8s - nam giua khoang 5-10s de bai ra. Dung CHUNG 1 hang so cho moi buoc: "timeout rieng cho
    // tung buoc" nghia la MOI buoc tu chay đua voi 1 Task.Delay cua rieng no (khong con 1 timeout gop chung
    // ca luong nhu truoc), khong bat buoc phai la so giay khac nhau moi buoc.
    const float StepTimeoutSeconds = 8f;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        _ = RunBootstrapAsync();
    }

    async Task RunBootstrapAsync()
    {
        bool firebaseReady = false;
        bool authOk = false;

        // P7-4: "Dang ket noi..." bao trum Buoc 1 (Firebase) + Buoc 2 (Auth) + Buoc 3 (Crashlytics) -
        // day dung nghia la luc app dang "ket noi" toi Firebase, chua co du lieu gi de tai ve.
        SetStatus("Dang ket noi...");

        // Buoc 1: Firebase init.
        var initTask = FirebaseApp.CheckAndFixDependenciesAsync();
        bool step1Ok = await RunStepWithTimeout("1/7 Firebase init", initTask);

        if (step1Ok && initTask.Result == DependencyStatus.Available)
        {
            firebaseReady = true;
            IsReady = true;
            Crashlytics.Log("App start, Firebase ready");
            Debug.Log("[GameBootstrap] Buoc 1/7: Firebase ready");
        }
        else
        {
            string reason = step1Ok ? initTask.Result.ToString() : "timeout";
            Debug.LogError($"[GameBootstrap] Buoc 1/7: Firebase khong san sang ({reason}) - bo qua Auth/Crashlytics/RemoteConfig/Firestore, chi con Buoc 6 (Addressables) + gameplay local.");
        }

        if (firebaseReady)
        {
            // Buoc 2: Auth anonymous -> lay uid.
            authOk = await RunStepWithTimeout("2/7 Auth", AuthService.Instance.SignInAnonymous());

            if (authOk)
            {
                Debug.Log($"[GameBootstrap] Buoc 2/7: uid = {AuthService.Instance.Uid}");

                // Buoc 3: dong bo (khong goi mang), khong can timeout.
                Crashlytics.SetUserId(AuthService.Instance.Uid);
                Debug.Log("[GameBootstrap] Buoc 3/7: Crashlytics.SetUserId xong");
            }
            else
            {
                Debug.LogWarning("[GameBootstrap] Buoc 2/7: Auth timeout/loi - bo qua Buoc 3/4/5 (deu can uid/Auth).");
            }
        }

        // P7-4: "Dang tai du lieu..." - nhan chung cho Buoc 4 (RemoteConfig) + Buoc 5 (Firestore). Buoc 6
        // (Addressables) se tu doi lai text rieng thanh "Dang tai noi dung X MB..." ngay khi biet duoc dung
        // luong can tai (co the ghi de text nay giua chung vi ca 2 dang chay song song - khong sao, chi la
        // hien thi, khong anh huong logic).
        SetStatus("Dang tai du lieu...");

        // P7-3: Buoc 4 + 5 + 6 chay SONG SONG. Goi ham truoc (khoi dong Task ngay) roi moi wrap timeout va
        // WhenAll - neu await tung cai mot truoc khi goi cai tiep theo se quay lai thanh tuan tu nhu P7-2.
        bool needFirestoreAndRemoteConfig = firebaseReady && authOk;

        Task<bool> step4Task = needFirestoreAndRemoteConfig
            ? RunStepWithTimeout("4/7 RemoteConfig", RemoteConfigService.Instance.LoadConfig())
            : Task.FromResult(false);

        Task<PlayerSave> loadPlayerTask = needFirestoreAndRemoteConfig ? FirestoreService.Instance.LoadPlayer() : null;
        Task<bool> step5Task = needFirestoreAndRemoteConfig
            ? RunStepWithTimeout("5/7 Firestore", loadPlayerTask)
            : Task.FromResult(false);

        // Buoc 6 luon chay, khong phu thuoc firebaseReady/authOk - he thong cua Unity, khong can FirebaseApp.
        // P7-4: dung ham rieng (khong phai RunStepWithTimeout) vi can doc handle.PercentComplete MOI FRAME
        // de gan len Slider that - giong dung ky thuat vong lap "while (!dl.IsDone) { ... await Task.Yield(); }"
        // da lam o P6-E3, khong phai thanh loading gia chay theo thoi gian.
        Task<bool> step6Task = RunAddressablesStepWithProgress("6/7 Addressables", "avatar_1");

        bool[] results = await Task.WhenAll(step4Task, step5Task, step6Task);
        bool step4Ok = results[0];
        bool step5Ok = results[1];
        bool step6Ok = results[2];

        if (needFirestoreAndRemoteConfig)
        {
            Debug.Log(step4Ok
                ? "[GameBootstrap] Buoc 4/7: RemoteConfig loaded"
                : "[GameBootstrap] Buoc 4/7: bo qua (timeout/loi), dung defaults.");

            if (step5Ok)
            {
                var save = loadPlayerTask.Result;
                if (save != null) TapGold.Instance.ApplyLoadedSave(save);

                PlayerListenerRegistration = FirestoreService.Instance.ListenToPlayer(
                    playerSave => TapGold.Instance.ApplyRealtimeGold(playerSave.Gold));
                Debug.Log("[GameBootstrap] Buoc 5/7: Firestore loaded + dang nghe realtime");
            }
            else
            {
                Debug.LogWarning("[GameBootstrap] Buoc 5/7: bo qua (timeout/loi), choi bang save local mac dinh (gold=0).");
            }
        }

        if (step6Ok && _avatarBundleHandle.Status != AsyncOperationStatus.Failed)
        {
            Debug.Log("[GameBootstrap] Buoc 6/7: bundle 'avatar_1' da san sang");
        }
        else
        {
            Debug.LogWarning("[GameBootstrap] Buoc 6/7: bo qua (timeout/loi), dung asset local thay the.");
        }

        // Buoc 7: vao gameplay - an man loading di (neu co gan). Chua co bai test that loi (P7-5/6/7) nen
        // day chi la buoc luon chay toi cung, du cac buoc tren loi/timeout hay khong.
        SetStatus("Hoan tat!");
        if (loadingScreenRoot != null) loadingScreenRoot.SetActive(false);
        Debug.Log("[GameBootstrap] Buoc 7/7: vao gameplay");
    }

    // P7-4: rieng cho Buoc 6 - khac RunStepWithTimeout o cho PHAI doc PercentComplete moi frame de cap nhat
    // Slider that (khong the lam vay neu chi await 1 Task duy nhat qua Task.WhenAny). Tu quan ly timeout bang
    // Stopwatch (khong dung Time.time vi khong phu thuoc timeScale/frame rate).
    async Task<bool> RunAddressablesStepWithProgress(string stepName, string addressablesKey)
    {
        // P6-E1: hoi truoc can tai bao nhieu MB - 0 nghia la da co san (cache/local), khong can tai.
        long bytesToDownload = await Addressables.GetDownloadSizeAsync(addressablesKey).Task;
        if (bytesToDownload > 0)
        {
            SetStatus($"Dang tai noi dung {bytesToDownload / 1024f / 1024f:F1} MB...");
        }

        _avatarBundleHandle = Addressables.DownloadDependenciesAsync(addressablesKey, false);

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        if (loadingProgressSlider != null) loadingProgressSlider.value = 0f;

        while (!_avatarBundleHandle.IsDone)
        {
            if (loadingProgressSlider != null) loadingProgressSlider.value = _avatarBundleHandle.PercentComplete;

            if (stopwatch.Elapsed.TotalSeconds > StepTimeoutSeconds)
            {
                Debug.LogWarning($"[GameBootstrap] Buoc '{stepName}' qua {StepTimeoutSeconds}s, bo qua buoc nay.");
                return false;
            }

            await Task.Yield();
        }

        if (loadingProgressSlider != null) loadingProgressSlider.value = 1f;

        if (_avatarBundleHandle.Status == AsyncOperationStatus.Failed)
        {
            Debug.LogError($"[GameBootstrap] Buoc '{stepName}' loi: {_avatarBundleHandle.OperationException}");
            return false;
        }

        return true;
    }

    void SetStatus(string message)
    {
        if (loadingStatusText != null) loadingStatusText.text = message;
        Debug.Log($"[GameBootstrap] {message}");
    }

    // P7-2: dua 1 buoc vao the dua voi Task.Delay(StepTimeoutSeconds). Tra ve false neu qua gio hoac task
    // that bai, true neu xong dung han. Task goc van duoc await/observe (qua ContinueWith) ke ca sau khi da
    // bi coi la timeout, tranh "unobserved task exception" neu no fail muon o phia sau.
    static async Task<bool> RunStepWithTimeout(string stepName, Task task)
    {
        Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(StepTimeoutSeconds));
        Task finished = await Task.WhenAny(task, timeoutTask);

        if (finished == timeoutTask)
        {
            Debug.LogWarning($"[GameBootstrap] Buoc '{stepName}' qua {StepTimeoutSeconds}s, bo qua buoc nay.");
            _ = task.ContinueWith(
                t => Debug.LogException(t.Exception),
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
            return false;
        }

        if (task.IsFaulted)
        {
            Debug.LogError($"[GameBootstrap] Buoc '{stepName}' loi: {task.Exception}");
            return false;
        }

        return true;
    }

    // P4-D2: khong Stop() thi listener song mai ke ca sau khi khong con ai dung ket qua cua no -
    // leak listener la bug hay gap khi man hinh mo/dong nhieu lan (o day chi co 1 man hinh song
    // suot vong doi app nen se Stop() luc app that su tat, GameObject nay bi Destroy).
    void OnDestroy()
    {
        PlayerListenerRegistration?.Stop();

        if (_avatarBundleHandle.IsValid())
        {
            Addressables.Release(_avatarBundleHandle);
        }
    }
}

// P7-4 - HUONG DAN WIRING TRONG UNITY EDITOR (khong the lam qua code/YAML an toan, phai tu tao trong Editor):
// 1. Hierarchy > tao Canvas moi (hoac dung Canvas co san) ten "LoadingScreen", them component Image lam nen
//    (mau den/mo). Day la object gan vao field "Loading Screen Root".
// 2. Trong "LoadingScreen", tao 1 UI > Slider (chuot phai > UI > Slider) - gan vao field "Loading Progress
//    Slider". Interactable = false (nguoi choi khong duoc keo tay).
// 3. Cung trong "LoadingScreen", tao 1 UI > Text - gan vao field "Loading Status Text".
// 4. Chon GameObject dang gan component GameBootstrap (cung GameObject cu dang gan FirebaseBootstrap truoc
//    day) > keo 3 object tren vao 3 field tuong ung trong Inspector.
// 5. "LoadingScreen" nen la object cuoi cung trong Canvas (ve sau cung = de tren cung), de che het UI gameplay
//    (nut Tap, Text gold...) cho toi khi GameBootstrap tu SetActive(false) luc Buoc 7 xong.
