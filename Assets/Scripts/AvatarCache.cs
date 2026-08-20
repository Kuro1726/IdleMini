using System.IO;
using UnityEngine;

// P5-C1: luu byte[] avatar tai ve vao Application.persistentDataPath - thu muc rieng cho tung app,
// khong bi he thong tu dong xoa (khac Application.temporaryCachePath co the bi OS don bat cu luc nao
// khi thieu dung luong). Chi la file IO thuan, khong dung Firebase API nao nen khong can EnsureX()/
// singleton MonoBehaviour nhu StorageService - static class la du.
public static class AvatarCache
{
    static string GetLocalPath(string uid) => Path.Combine(Application.persistentDataPath, $"avatar_{uid}.png");
    static string GetHashPath(string uid) => Path.Combine(Application.persistentDataPath, $"avatar_{uid}.md5");

    // Overload cu (khong biet hash) - giu cho DownloadAvatarBytes() (P5-B1), nut do co dung
    // "luon tai lai, khong quan tam cache" - khong can luu hash.
    public static void Save(string uid, byte[] data) => Save(uid, data, contentHash: null);

    // P5-C3: contentHash la StorageMetadata.Md5Hash - hash tinh tu NOI DUNG file that, luu kem canh
    // anh de LoadAvatarCacheFirst() sau nay so sanh voi server, biet cache con moi hay da cu.
    // Ban dau dung StorageMetadata.Generation (so Firebase Storage tu tang moi lan ghi de), nhung do
    // luon tra ve 2147483647 (Int32.MaxValue) khi test tren Unity Editor - SDK Editor khong map dung
    // field nay. Md5Hash dang tin cay hon vi tinh truc tiep tu du lieu anh, khong phu thuoc co che
    // versioning rieng cua GCS.
    public static void Save(string uid, byte[] data, string contentHash)
    {
        string path = GetLocalPath(uid);
        File.WriteAllBytes(path, data);

        if (contentHash != null)
        {
            File.WriteAllText(GetHashPath(uid), contentHash);
        }

        string suffix = contentHash != null ? $", md5={contentHash}" : "";
        Debug.Log($"[AvatarCache] Da luu avatar local: {path}, {data.Length} bytes{suffix}");
    }

    // P5-C2: kiem tra + doc file local, tra false neu chua co (nguoi choi moi, chua tung download qua P5-C1).
    public static bool TryLoad(string uid, out byte[] data)
    {
        string path = GetLocalPath(uid);
        if (!File.Exists(path))
        {
            data = null;
            return false;
        }

        data = File.ReadAllBytes(path);
        return true;
    }

    // P5-C3: doc lai Md5Hash da luu tu lan cache truoc, de so sanh voi Md5Hash server dang co.
    public static bool TryLoadContentHash(string uid, out string contentHash)
    {
        string path = GetHashPath(uid);
        if (!File.Exists(path))
        {
            contentHash = null;
            return false;
        }

        contentHash = File.ReadAllText(path);
        return true;
    }
}
