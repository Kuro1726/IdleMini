using System;
using System.Threading.Tasks;
using Firebase.Storage;
using UnityEngine;

public class StorageService : MonoBehaviour
{
    public static StorageService Instance { get; private set; }

    FirebaseStorage storage;

    void Awake()
    {
        Instance = this;
    }

    // Giong AuthService.EnsureAuth() / FirestoreService.EnsureDb(): tranh goi DefaultInstance
    // truoc khi CheckAndFixDependenciesAsync ben FirebaseBootstrap chay xong.
    void EnsureStorage()
    {
        if (storage != null) return;
        storage = FirebaseStorage.DefaultInstance;
    }

    // P5-A4: PutBytesAsync len avatars/{uid}.png. Ten file PHAI la "{uid}.png" dung ky tu -
    // Storage Rules (P5-D1) so sanh fileName == request.auth.uid + '.png', sai ten se bi tu choi ghi.
    public async Task UploadAvatar(Texture2D texture)
    {
        EnsureStorage();

        string uid = AuthService.Instance.Uid;
        var avatarRef = storage.GetReference($"avatars/{uid}.png");
        byte[] png = texture.EncodeToPNG();

        await avatarRef.PutBytesAsync(png);
        Debug.Log($"[Storage] Upload avatar xong, uid={uid}, size={png.Length} bytes");
    }

    // P5-B1: GetBytesAsync tai thang bytes qua Firebase Storage SDK (co check Storage Rules,
    // di kem SDK auth hien co) roi LoadImage vao Texture2D. maxSize la gioi han AN TOAN PHIA CLIENT
    // (khong phai gioi han cua Storage) - SDK bat buoc phai khai bao truoc de tranh tai vo toi va
    // neu file tren server bi lon bat thuong. Dat 5MB de co margin so voi P5-D2 (rule se chan GHI qua 2MB).
    public async Task<Texture2D> DownloadAvatarBytes()
    {
        EnsureStorage();

        string uid = AuthService.Instance.Uid;
        var avatarRef = storage.GetReference($"avatars/{uid}.png");
        byte[] data = await avatarRef.GetBytesAsync(5 * 1024 * 1024);

        var tex = new Texture2D(2, 2);
        tex.LoadImage(data);
        Debug.Log($"[Storage] Download (GetBytesAsync) xong, uid={uid}, size={data.Length} bytes");
        return tex;
    }

    // P5-B2 (nua dau): GetDownloadUrlAsync tra ve URL co kem download token. AvatarPicker se dung
    // URL nay voi UnityWebRequestTexture (nua sau cua P5-B2) de tai bang HTTP GET thuan, khong qua SDK.
    // Luu y bao mat: token trong URL nay tu no da du de tai file, bo qua Storage Rules - ai co URL
    // deu tai duoc du Rules dang gioi han "if request.auth != null".
    public async Task<Uri> GetAvatarDownloadUrl()
    {
        EnsureStorage();

        string uid = AuthService.Instance.Uid;
        var avatarRef = storage.GetReference($"avatars/{uid}.png");
        Uri url = await avatarRef.GetDownloadUrlAsync();
        Debug.Log($"[Storage] Download URL: {url}");
        return url;
    }

    // P5-B3: giong UploadAvatar() nhung dung overload PutBytesAsync co IProgress<UploadState> de
    // theo doi % upload - can cho file lon (avatar that thay vi placeholder mau) khi UI can progress bar.
    public async Task UploadAvatarWithProgress(Texture2D texture, IProgress<UploadState> progress)
    {
        EnsureStorage();

        string uid = AuthService.Instance.Uid;
        var avatarRef = storage.GetReference($"avatars/{uid}.png");
        byte[] png = texture.EncodeToPNG();

        await avatarRef.PutBytesAsync(png, default, progress);
        Debug.Log($"[Storage] Upload (co progress) avatar xong, uid={uid}, size={png.Length} bytes");
    }
}
