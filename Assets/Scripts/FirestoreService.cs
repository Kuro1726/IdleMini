using System.Collections.Generic;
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
