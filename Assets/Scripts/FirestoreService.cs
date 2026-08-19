using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Firebase.Firestore;
using UnityEngine;

public class FirestoreService : MonoBehaviour
{
    public static FirestoreService Instance { get; private set; }

    FirebaseFirestore db;

    void Awake()
    {
        Instance = this;
    }

    // Giong AuthService.EnsureAuth(): tranh goi DefaultInstance trong Awake(), phong race condition
    // voi CheckAndFixDependenciesAsync() ben FirebaseBootstrap chua chay xong.
    void EnsureDb()
    {
        if (db != null) return;
        db = FirebaseFirestore.DefaultInstance;
    }

    // P4-B1: UpdateAsync + FieldValue.Increment thay vi SetAsync ghi ca doc - khong can biet gold
    // hien tai la bao nhieu, chi gui phan chenh lech (delta) len, Firestore tu cong ben server.
    // Document chua ton tai (nguoi choi moi, chua tung save) -> UpdateAsync bao NotFound -> fallback SetAsync.
    public async Task IncrementGold(long delta)
    {
        EnsureDb();
        var doc = db.Collection("players").Document(AuthService.Instance.Uid);

        try
        {
            await doc.UpdateAsync(new Dictionary<string, object>
            {
                { "Gold", FieldValue.Increment(delta) },
                { "LastLoginAt", Timestamp.GetCurrentTimestamp() },
            });
        }
        catch (FirestoreException)
        {
            await doc.SetAsync(new PlayerSave
            {
                Gold = delta,
                Level = 1,
                LastLoginAt = Timestamp.GetCurrentTimestamp(),
            });
        }

        Debug.Log($"[Firestore] Incremented gold by {delta}, uid={AuthService.Instance.Uid}");
    }

    // P4-C1: leaderboard/{uid} la collection rieng, chi chua field can hien thi (name + score),
    // khong dung chung document voi players/{uid} du cung 1 nguoi choi.
    public async Task SaveLeaderboardEntry(string name, long score)
    {
        EnsureDb();
        var entry = new LeaderboardEntry { Name = name, Score = score };
        var doc = db.Collection("leaderboard").Document(AuthService.Instance.Uid);
        await doc.SetAsync(entry);
        Debug.Log($"[Firestore] Leaderboard updated name={name}, score={score}, uid={AuthService.Instance.Uid}");
    }

    // P4-C2: top 10 diem cao nhat, moi lan bam nut xem moi query lai (khong Listen realtime o day).
    public async Task<List<LeaderboardEntry>> GetTopLeaderboard()
    {
        EnsureDb();
        var snapshot = await db.Collection("leaderboard")
            .OrderByDescending("Score")
            .Limit(10)
            .GetSnapshotAsync();

        return snapshot.Documents.Select(d => d.ConvertTo<LeaderboardEntry>()).ToList();
    }

    // P4-C4: THI NGHIEM co y - loc bang (Name) + sap xep theo field khac (Score) cung luc
    // -> Firestore bat buoc phai co composite index cho cap field nay, chua co se nem loi
    // kem link tao index thang trong message. Chi de test, khong dung trong flow that.
    public async Task<List<LeaderboardEntry>> ThiNghiem_CanCompositeIndex(string name)
    {
        EnsureDb();
        var snapshot = await db.Collection("leaderboard")
            .WhereEqualTo("Name", name)
            .OrderByDescending("Score")
            .GetSnapshotAsync();

        return snapshot.Documents.Select(d => d.ConvertTo<LeaderboardEntry>()).ToList();
    }

    // P4-D1: lang nghe realtime tren players/{uid} - server doi (vd sua tay tren Console) la callback
    // chay ngay, khong can nguoi choi tat mo lai app. Tra ve ListenerRegistration de P4-D2 tu Stop() sau.
    public ListenerRegistration ListenToPlayer(Action<PlayerSave> onChanged)
    {
        EnsureDb();
        var doc = db.Collection("players").Document(AuthService.Instance.Uid);

        return doc.Listen(snapshot =>
        {
            if (!snapshot.Exists) return;

            var save = snapshot.ConvertTo<PlayerSave>();
            Debug.Log($"[Firestore] Realtime update: gold={save.Gold}, level={save.Level}");
            onChanged(save);
        });
    }

    // P4-D4: mua item bang RunTransactionAsync - doc gold hien tai, kiem tra du tien, roi tru gold +
    // cong item trong CUNG 1 transaction. Neu 2 request mua cung luc (vd bam nut lien tuc), Firestore
    // tu retry transaction bi conflict, dam bao khong bao gio tru gold 2 lan cho 1 lan mua.
    public async Task<bool> BuyItem(string itemId, long price)
    {
        EnsureDb();
        var doc = db.Collection("players").Document(AuthService.Instance.Uid);

        bool success = await db.RunTransactionAsync(async transaction =>
        {
            DocumentSnapshot snapshot = await transaction.GetSnapshotAsync(doc);
            long currentGold = snapshot.GetValue<long>("Gold");

            if (currentGold < price)
            {
                Debug.Log($"[Firestore] Khong du gold de mua {itemId}: co {currentGold}, can {price}");
                return false;
            }

            transaction.Update(doc, new Dictionary<string, object>
            {
                { "Gold", FieldValue.Increment(-price) },
                { $"Items.{itemId}", FieldValue.Increment(1) },
            });

            return true;
        });

        if (success) Debug.Log($"[Firestore] Da mua {itemId} voi gia {price}, uid={AuthService.Instance.Uid}");
        return success;
    }

    // P4-A6: doc lai save luc mo app. Tra ve null neu document chua ton tai (nguoi choi moi, chua tung SetAsync).
    public async Task<PlayerSave> LoadPlayer()
    {
        EnsureDb();
        var doc = db.Collection("players").Document(AuthService.Instance.Uid);
        var snapshot = await doc.GetSnapshotAsync();

        if (!snapshot.Exists)
        {
            Debug.Log($"[Firestore] Chua co save cho uid={AuthService.Instance.Uid}");
            return null;
        }

        var save = snapshot.ConvertTo<PlayerSave>();
        Debug.Log($"[Firestore] Loaded gold={save.Gold}, level={save.Level}, uid={AuthService.Instance.Uid}");
        return save;
    }
}
