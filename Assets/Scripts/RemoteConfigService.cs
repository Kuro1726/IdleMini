using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.RemoteConfig;
using UnityEngine;

public class RemoteConfigService : MonoBehaviour
{
    public static RemoteConfigService Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    public async Task LoadConfig()
    {
        var rc = FirebaseRemoteConfig.DefaultInstance;

        await rc.SetDefaultsAsync(new Dictionary<string, object>
        {
            { "gold_per_tap", 1 },
            { "event_banner_enabled", false },
            { "shop_config", "{}" },
        });

        // TimeSpan.Zero: chỉ dùng lúc dev để fetch không bị throttle 12h. Production đổi sang P2-E3.
        await rc.FetchAsync(TimeSpan.Zero);
        await rc.ActivateAsync();

        long goldPerTap = rc.GetValue("gold_per_tap").LongValue;
        bool showBanner = rc.GetValue("event_banner_enabled").BooleanValue;
        string shopConfig = rc.GetValue("shop_config").StringValue;
        Debug.Log($"[RemoteConfig] gold_per_tap={goldPerTap}, event_banner_enabled={showBanner}, shop_config={shopConfig}");
    }
}
