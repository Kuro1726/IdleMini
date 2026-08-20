using System;
using System.Threading.Tasks;
using Firebase.Storage;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

// P5-A3: chuan bi san 1 Texture2D de P5-A4 PutBytesAsync len Storage.
// Khong dung plugin gallery/camera native (project chua co san) - dung placeholder Texture2D theo dung
// huong "hoac tam dung 1 Texture2D co san trong project" ma plan cho phep.
public class AvatarPicker : MonoBehaviour
{
    [SerializeField] private RawImage avatarPreview;
    [SerializeField] private Texture2D placeholderAvatar; // gan trong Inspector neu co san 1 anh; de trong thi tu sinh

    public Texture2D SelectedAvatar { get; private set; }

    public void OnPickAvatarButtonClicked()
    {
        SelectedAvatar = placeholderAvatar != null ? placeholderAvatar : GeneratePlaceholderTexture();
        avatarPreview.texture = SelectedAvatar;
        Debug.Log($"[AvatarPicker] Da chon avatar {SelectedAvatar.width}x{SelectedAvatar.height}, san sang upload.");
    }

    // P5-A4: nut rieng de upload, tach khoi OnPickAvatarButtonClicked - chon anh va upload la 2 buoc
    // khac nhau, nguoi choi co the chon roi xem preview truoc khi quyet dinh upload that.
    public async void OnUploadAvatarButtonClicked()
    {
        if (SelectedAvatar == null)
        {
            Debug.LogWarning("[AvatarPicker] Chua chon avatar, bam \"Pick Avatar\" truoc.");
            return;
        }

        try
        {
            await StorageService.Instance.UploadAvatar(SelectedAvatar);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] Upload avatar that bai: {ex}");
        }
    }

    // P5-B1: tai bang GetBytesAsync (qua Firebase Storage SDK) roi gan lai avatarPreview - dung RawImage
    // voi nut Pick/Upload o tren de thay ro: preview truoc la anh local, sau khi bam nut nay la anh tai ve tu Storage.
    public async void OnDownloadViaBytesButtonClicked()
    {
        try
        {
            Texture2D tex = await StorageService.Instance.DownloadAvatarBytes();
            avatarPreview.texture = tex;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] Download (GetBytesAsync) that bai: {ex}");
        }
    }

    // P5-C2+C3: mo phong "mo app len" - goi ham cache-first, KHONG phai OnDownloadViaBytesButtonClicked
    // (ham do luon goi Storage). Tu P5-C3, ham nay so sanh Md5Hash moi lan bam (GetMetadataAsync, nhe) -
    // upload avatar moi (P5-A4) roi bam nut nay se tu dong phat hien cache cu va tai lai, khong con bi
    // "dinh" mai 1 anh cu nhu ban P5-C2 dau tien.
    public async void OnLoadAvatarCacheFirstButtonClicked()
    {
        try
        {
            Texture2D tex = await StorageService.Instance.LoadAvatarCacheFirst();
            avatarPreview.texture = tex;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] Load avatar (cache-first) that bai: {ex}");
        }
    }

    // P5-B2: cach thu 2 - lay download URL tu Storage SDK (GetAvatarDownloadUrl), roi tai bang
    // UnityWebRequestTexture (HTTP GET thuan, khong qua Storage SDK). So voi OnDownloadViaBytesButtonClicked:
    // GetBytesAsync di qua Storage SDK + Rules moi request, con duong URL nay mang san download token nen
    // request HTTP GET tu no bo qua Rules - phu hop de nhung vao CDN/<img> ngoai app, khong phu hop neu can
    // Rules chan theo tung request.
    public async void OnDownloadViaUrlButtonClicked()
    {
        try
        {
            Uri url = await StorageService.Instance.GetAvatarDownloadUrl();
            Texture2D tex = await DownloadTextureViaUnityWebRequest(url.ToString());
            avatarPreview.texture = tex;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] Download (UnityWebRequestTexture) that bai: {ex}");
        }
    }

    async Task<Texture2D> DownloadTextureViaUnityWebRequest(string url)
    {
        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        await request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            throw new Exception($"{request.result}: {request.error}");
        }

        Debug.Log($"[AvatarPicker] Download (UnityWebRequestTexture) xong, {request.downloadedBytes} bytes");
        return DownloadHandlerTexture.GetContent(request);
    }

    // P5-B3: giong OnUploadAvatarButtonClicked nhung dung UploadAvatarWithProgress - Progress<UploadState>
    // tu dong goi callback tren main thread (capture SynchronizationContext luc tao), nen Debug.Log/gan UI
    // ben trong callback an toan, khong can ContinueWithOnMainThread nhu FirebaseBootstrap.
    public async void OnUploadAvatarWithProgressButtonClicked()
    {
        if (SelectedAvatar == null)
        {
            Debug.LogWarning("[AvatarPicker] Chua chon avatar, bam \"Pick Avatar\" truoc.");
            return;
        }

        var progress = new Progress<UploadState>(state =>
        {
            double percent = state.TotalByteCount > 0
                ? 100.0 * state.BytesTransferred / state.TotalByteCount
                : 0;
            Debug.Log($"[AvatarPicker] Upload progress: {state.BytesTransferred}/{state.TotalByteCount} bytes ({percent:F0}%)");
        });

        try
        {
            await StorageService.Instance.UploadAvatarWithProgress(SelectedAvatar, progress);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] Upload (co progress) that bai: {ex}");
        }
    }

    // P6-A5: load Sprite bang address dat o P6-A4 (khong phai path file) - Addressables tu tim asset qua
    // catalog, dung lai avatarPreview (RawImage) de thay ro day la nguon anh khac (Addressables), khong phai
    // Storage nhu cac nut tren. Giu handle lai vi asset load qua Addressables phai Release() thu cong,
    // khac Texture2D thuong (GC tu don).
    private AsyncOperationHandle<Sprite> _iconHandle;

    public async void OnLoadIconViaAddressablesButtonClicked()
    {
        if (_iconHandle.IsValid())
        {
            Addressables.Release(_iconHandle);
        }

        _iconHandle = Addressables.LoadAssetAsync<Sprite>("icon_item1");

        try
        {
            Sprite sprite = await _iconHandle.Task;
            avatarPreview.texture = sprite.texture;
            Debug.Log($"[AvatarPicker] Da load 'icon_item1' qua Addressables, {sprite.texture.width}x{sprite.texture.height}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] Load Addressables 'icon_item1' that bai: {ex}");
        }
    }

    // Placeholder don gian khi chua co anh that: 1 o mau ngau nhien de nhin thay ro moi lan bam nut la 1 "anh" khac.
    private Texture2D GeneratePlaceholderTexture()
    {
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color fill = UnityEngine.Random.ColorHSV(0f, 1f, 0.5f, 0.8f, 0.7f, 1f);
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}
