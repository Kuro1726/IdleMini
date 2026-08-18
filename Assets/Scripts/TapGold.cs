using Firebase.Crashlytics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TapGold : MonoBehaviour
{
    [SerializeField] private Text goldText;
    private int gold;
    private int tapCount;

    private void Start()
    {
        UpdateGoldText();
    }

    public void OnTapButtonClicked()
    {
        // P2-E1: chưa Fetch+Activate xong thì bỏ qua tap, tránh gold_per_tap đổi giá trị giữa chừng.
        if (RemoteConfigService.Instance == null || !RemoteConfigService.Instance.IsLoaded)
        {
            Debug.Log("[TapGold] Đang tải Remote Config, chưa cho tap.");
            return;
        }

        gold += (int)RemoteConfigService.Instance.GoldPerTap;
        tapCount++;
        UpdateGoldText();

        if (!FirebaseBootstrap.IsReady) return;
        Crashlytics.SetCustomKey("gold", gold.ToString());
        Crashlytics.SetCustomKey("tap_count", tapCount.ToString());
        Crashlytics.SetCustomKey("scene_name", SceneManager.GetActiveScene().name);
        Crashlytics.Log($"Tap #{tapCount}, gold={gold}");
    }

    private void UpdateGoldText()
    {
        goldText.text = $"Gold: {gold}";
    }
}
