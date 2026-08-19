using Firebase.Firestore;

[FirestoreData]
public class PlayerSave
{
    [FirestoreProperty] public long Gold { get; set; }
    [FirestoreProperty] public int Level { get; set; }
    [FirestoreProperty] public Timestamp LastLoginAt { get; set; }
}
