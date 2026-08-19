using System.Collections.Generic;
using Firebase.Firestore;

[FirestoreData]
public class PlayerSave
{
    [FirestoreProperty] public long Gold { get; set; }
    [FirestoreProperty] public int Level { get; set; }
    [FirestoreProperty] public Timestamp LastLoginAt { get; set; }

    // P4-D4: map item da mua, vd { "item1": 2, "item2": 1 }. Firestore luu duoi dang map, khong can
    // subcollection rieng vi so luong item co han (dung dung thiet ke "upgrades" trong plan).
    [FirestoreProperty] public Dictionary<string, object> Items { get; set; }
}
