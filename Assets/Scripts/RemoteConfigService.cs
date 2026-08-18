using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.RemoteConfig;
using UnityEngine;

public class RemoteConfigService : MonoBehaviour
{
    public static RemoteConfigService Instance { get; private set; }

    public bool IsLoaded { get; private set; }

    public long GoldPerTap { get; private set; } = 1;

    public ShopConfig ShopPrices { get; private set; } = new ShopConfig { item1 = 100, item2 = 500, item3 = 2000 };

    void Awake()
    {
        Instance = this;
    }

    public async Task LoadConfig()
    {
        var rc = FirebaseRemoteConfig.DefaultInstance;

        await rc.SetDefaultsAsync(new Dictionary<string, object>
        {
            { RemoteConfigConstants.GOLD_PER_TAP, 1 },
            { RemoteConfigConstants.EVENT_BANNER_ENABLED, false },
            { RemoteConfigConstants.SHOP_CONFIG, "{}" },
        });

        // P2-E3: bỏ TimeSpan.Zero, dùng cache mặc định (~12h) để tránh bị Firebase throttle khi có nhiều user.
        var fetchTask = rc.FetchAsync();
        var timeoutTask = Task.Delay(TimeSpan.FromSeconds(5));

        var finishedFirst = await Task.WhenAny(fetchTask, timeoutTask);

        if (finishedFirst == timeoutTask)
        {
            // P2-E2: quá 5s không đợi Fetch nữa, đi tiếp với defaults — không treo màn loading.
            // fetchTask vẫn chạy nền, nhưng ta không Activate kết quả trễ của nó trong phiên này.
            Debug.LogWarning("[RemoteConfig] Fetch quá 5s, dùng defaults.");
        }
        else
        {
            await rc.ActivateAsync();
        }

        GoldPerTap = rc.GetValue(RemoteConfigConstants.GOLD_PER_TAP).LongValue;
        bool showBanner = rc.GetValue(RemoteConfigConstants.EVENT_BANNER_ENABLED).BooleanValue;

        string shopConfigJson = rc.GetValue(RemoteConfigConstants.SHOP_CONFIG).StringValue;
        if (!string.IsNullOrEmpty(shopConfigJson) && shopConfigJson != "{}")
        {
            ShopPrices = JsonUtility.FromJson<ShopConfig>(shopConfigJson);
        }

        Debug.Log($"[RemoteConfig] gold_per_tap={GoldPerTap}, event_banner_enabled={showBanner}, shop_config={shopConfigJson}");
        Debug.Log($"[RemoteConfig] ShopPrices parsed: item1={ShopPrices.item1}, item2={ShopPrices.item2}, item3={ShopPrices.item3}");

        // P2-E1: đánh dấu "đã sẵn sàng" — gameplay (TapGold) chỉ đọc GoldPerTap sau khi cờ này bật,
        // tránh vừa tap vừa bị Activate() đổi giá trị giữa chừng.
        IsLoaded = true;
    }
}
