using System.Threading.Tasks;
using Firebase.Crashlytics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TapGold : MonoBehaviour
{
    public static TapGold Instance { get; private set; }

    [SerializeField] private Text goldText;
    [SerializeField] private string playerName = "Player"; // P4-C1: tam thoi hardcode, chua co UI dat ten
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
        if (pauseStatus) _ = SyncGold();
    }

    private void AutoSave() => _ = SyncGold();

    // P4-A6: goi tu FirebaseBootstrap sau khi FirestoreService.LoadPlayer() tra ve save co san.
    public void ApplyLoadedSave(PlayerSave save)
    {
        gold = (int)save.Gold;
        UpdateGoldText();
        Debug.Log($"[TapGold] Ap dung save da load, gold={gold}");
    }

    // P4-D1: goi moi lan Firestore bao doc players/{uid} doi tren server (vd sua tay tren Console).
    // Cong them unsavedGold de khong bi giat lui neu dang co tap chua kip AutoSave.
    public void ApplyRealtimeGold(long serverGold)
    {
        gold = (int)serverGold + unsavedGold;
        UpdateGoldText();
        Debug.Log($"[TapGold] Realtime update tu Firestore, gold={gold}");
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

    public void OnSaveTestButtonClicked() => _ = SyncGold();

    // P4-D4: goi tu nut "Mua Item1". Sync gold truoc (await, khong fire-and-forget) de dam bao
    // server co gold moi nhat truoc khi transaction kiem tra du/thieu tien.
    public async void OnBuyItem1ButtonClicked()
    {
        if (RemoteConfigService.Instance == null || !RemoteConfigService.Instance.IsLoaded) return;

        await SyncGold();

        long price = RemoteConfigService.Instance.ShopPrices.item1;
        bool bought = await FirestoreService.Instance.BuyItem("item1", price);

        Debug.Log(bought
            ? $"[TapGold] Mua item1 thanh cong, gia {price}"
            : "[TapGold] Mua item1 that bai, khong du gold.");
    }

    // Dung chung cho: nut Save Test, AutoSave dinh ky, OnApplicationPause, va OnBuyItem1ButtonClicked.
    private async Task SyncGold()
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

        try
        {
            await FirestoreService.Instance.IncrementGold(delta);

            // P4-C1: cap nhat leaderboard cung luc voi save gold - dung gold hien tai lam score.
            await FirestoreService.Instance.SaveLeaderboardEntry(playerName, gold);
        }
        catch (System.Exception ex)
        {
            // async void nuot exception trong 1 so truong hop - bat tuong minh de khong mat log loi.
            Debug.LogException(ex);
        }
    }

    private void UpdateGoldText()
    {
        goldText.text = $"Gold: {gold}";
    }
}
