using Firebase.Crashlytics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TapGold : MonoBehaviour
{
    public static TapGold Instance { get; private set; }

    [SerializeField] private Text goldText;
    private int gold;
    private int tapCount;
    private int unsavedGold; // P4-B1: phan gold tap them chua sync len Firestore

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        UpdateGoldText();
        InvokeRepeating(nameof(AutoSave), 30f, 30f); // P4-B2: sync dinh ky, khong doi nguoi choi bam nut
    }

    // P4-B2: app bi pause (home button, chuyen app, sap bi kill tren Android) -> sync ngay,
    // khong doi den lan AutoSave dinh ky tiep theo vi co the app da chet truoc do.
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SyncGold();
    }

    private void AutoSave() => SyncGold();

    // P4-A6: goi tu FirebaseBootstrap sau khi FirestoreService.LoadPlayer() tra ve save co san.
    public void ApplyLoadedSave(PlayerSave save)
    {
        gold = (int)save.Gold;
        UpdateGoldText();
        Debug.Log($"[TapGold] Ap dung save da load, gold={gold}");
    }

    public void OnTapButtonClicked()
    {
        // P2-E1: chưa Fetch+Activate xong thì bỏ qua tap, tránh gold_per_tap đổi giá trị giữa chừng.
        if (RemoteConfigService.Instance == null || !RemoteConfigService.Instance.IsLoaded)
        {
            Debug.Log("[TapGold] Đang tải Remote Config, chưa cho tap.");
            return;
        }

        int amount = (int)RemoteConfigService.Instance.GoldPerTap;
        gold += amount;
        unsavedGold += amount;
        tapCount++;
        UpdateGoldText();

        if (!FirebaseBootstrap.IsReady) return;
        Crashlytics.SetCustomKey("gold", gold.ToString());
        Crashlytics.SetCustomKey("tap_count", tapCount.ToString());
        Crashlytics.SetCustomKey("scene_name", SceneManager.GetActiveScene().name);
        Crashlytics.Log($"Tap #{tapCount}, gold={gold}");
    }

    public void OnSaveTestButtonClicked() => SyncGold();

    // Dung chung cho: nut Save Test, AutoSave dinh ky, va OnApplicationPause.
    private async void SyncGold()
    {
        if (AuthService.Instance == null || string.IsNullOrEmpty(AuthService.Instance.Uid))
        {
            Debug.LogWarning("[TapGold] Chưa có uid, chưa save được.");
            return;
        }

        if (unsavedGold == 0) return;

        // Reset truoc khi await (optimistic): neu IncrementGold that bai, phan delta nay bi mat
        // khoi hang doi sync - chap nhan duoc o muc do bai tap, se giai quyet ky hon khi lam retry/queue that.
        int delta = unsavedGold;
        unsavedGold = 0;
        await FirestoreService.Instance.IncrementGold(delta);
    }

    private void UpdateGoldText()
    {
        goldText.text = $"Gold: {gold}";
    }
}
