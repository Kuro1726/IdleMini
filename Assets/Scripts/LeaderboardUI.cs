using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardUI : MonoBehaviour
{
    [SerializeField] Text leaderboardText;

    // P4-C2: goi tu nut "Xem Leaderboard". Query moi lan bam, khong cache.
    public async void ShowLeaderboard()
    {
        var entries = await FirestoreService.Instance.GetTopLeaderboard();

        var sb = new StringBuilder();
        for (int i = 0; i < entries.Count; i++)
        {
            sb.AppendLine($"{i + 1}. {entries[i].Name} - {entries[i].Score}");
        }

        leaderboardText.text = sb.Length > 0 ? sb.ToString() : "Chua co du lieu leaderboard.";
    }

    // P4-C4: THI NGHIEM - goi tu nut "TEST: Index". Query nay chac chan chua co index luc dau,
    // Debug.LogError se in het message loi cua Firestore, trong do co link bam-la-tao-index.
    public async void TestCompositeIndex()
    {
        try
        {
            var entries = await FirestoreService.Instance.ThiNghiem_CanCompositeIndex("Bot A");
            Debug.Log($"[Firestore][THI NGHIEM INDEX] Query thanh cong, {entries.Count} ket qua. (Index da duoc tao truoc do)");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Firestore][THI NGHIEM INDEX] Query loi (dung y): {ex}");
        }
    }
}
