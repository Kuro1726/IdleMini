using Firebase.Firestore;

[FirestoreData]
public class LeaderboardEntry
{
    [FirestoreProperty] public string Name { get; set; }
    [FirestoreProperty] public long Score { get; set; }
}
