using UnityEngine;

// Bai tap lai P5-R2: mo phong FirebaseStorageUploaderConfig.cs ben IdleLotl, rut gon (bo OAuth
// vi khong can GCP Console that de luyen tap co che tao ScriptableObject).
// Nam trong thu muc "Editor" - Unity tu dong LOAI file trong thu muc nay khoi moi build .apk,
// dam bao config chi-danh-cho-dev khong bi dong goi gui cho nguoi choi.
[CreateAssetMenu(menuName = "IdleMini/Avatar Uploader Config", fileName = "AvatarUploaderConfig")]
public class AvatarUploaderConfig : ScriptableObject
{
    [Tooltip("Bucket Storage cua IdleMini, xem P5-A2.")]
    public string bucket = "idle-mini-learn.firebasestorage.app";
}
