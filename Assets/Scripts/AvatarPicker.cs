using System;
using System.Collections;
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
    [SerializeField] private Slider avatarDownloadProgressSlider; // P6-E3: gan AvatarDownloadProgressSlider trong Inspector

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

    // P6-C5: giong OnLoadIconViaAddressablesButtonClicked nhung load 'avatar_1' - asset nay nam trong group
    // Remote_Avatars (Remote.LoadPath = URL), KHONG nhu icon_item1 luon nhung san trong apk. Nut nay moi thuc
    // su kiem chung duoc viec tai qua mang LAN (P6-C5) va thi nghiem tat hosting (P6-C6).
    private AsyncOperationHandle<Sprite> _avatarHandle;

    public async void OnLoadRemoteAvatarViaAddressablesButtonClicked()
    {
        if (_avatarHandle.IsValid())
        {
            Addressables.Release(_avatarHandle);
        }

        _avatarHandle = Addressables.LoadAssetAsync<Sprite>("avatar_1");

        try
        {
            Sprite sprite = await _avatarHandle.Task;
            avatarPreview.texture = sprite.texture;
            Debug.Log($"[AvatarPicker] Da load 'avatar_1' qua Addressables (Remote), {sprite.texture.width}x{sprite.texture.height}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] Load Addressables 'avatar_1' (Remote) that bai: {ex}");
        }
    }

    // P6-E1: GetDownloadSizeAsync tra ve so byte CAN tai (0 neu bundle da cache san) - goi truoc
    // LoadAssetAsync/DownloadDependenciesAsync de hien "Can tai X MB" cho nguoi choi biet truoc,
    // khong phai tai roi moi biet nang nhe bao nhieu.
    public async void OnCheckAvatarDownloadSizeButtonClicked()
    {
        try
        {
            long bytes = await Addressables.GetDownloadSizeAsync("avatar_1").Task;
            if (bytes > 0)
            {
                Debug.Log($"[AvatarPicker] 'avatar_1' can tai {bytes / 1024f / 1024f:F2} MB.");
            }
            else
            {
                Debug.Log("[AvatarPicker] 'avatar_1' da co san (cache hoac local), khong can tai.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] GetDownloadSizeAsync 'avatar_1' that bai: {ex}");
        }
    }

    // P6-E2: DownloadDependenciesAsync tai rieng bundle ve may TRUOC, tach khoi luc goi LoadAssetAsync -
    // muc dich la tai san khi con o man hinh lobby/loading, de luc thuc su can hien anh (vd mo popup avatar)
    // khong phai cho tai giua chung. autoReleaseHandle=false de P6-E3 doc PercentComplete tren cung handle
    // nay trong luc dang tai (Release ngay se mat handle truoc khi doc duoc tien do).
    //
    // 2 bug tung gap phai o day (da dieu tra bang workflow, trace thang vao source Addressables package):
    // (1) AsyncOperationHandle.Task KHONG BAO GIO throw khi that bai - AsyncOperationBase goi TrySetResult
    // ca luc thanh cong lan that bai, khong bao gio TrySetException. Nen catch (Exception) o day la dead
    // code cho loi tai that - PHAI tu check handle.Status == Failed sau khi await xong.
    // (2) _avatarDownloadHandle la field dung chung giua ham nay va PreloadAvatarWithProgressRoutine - neu
    // bam 2 nut gan nhau, nut sau Release()+ghi de field ngay giua luc nut truoc con dang chay/dang doc
    // (dac biet Coroutine kia doc field nay MOI FRAME, khong phai 1 lan) se lam "mo coi" operation goc,
    // khong ai doc duoc ket qua that/thanh cong cua no nua. Fix: guard khong cho goi lai khi dang chay.
    private AsyncOperationHandle _avatarDownloadHandle;

    public async void OnPreloadAvatarButtonClicked()
    {
        if (_avatarDownloadHandle.IsValid() && !_avatarDownloadHandle.IsDone)
        {
            Debug.LogWarning("[AvatarPicker] Preload 'avatar_1' dang chay, bo qua lan bam nay.");
            return;
        }

        if (_avatarDownloadHandle.IsValid())
        {
            Addressables.Release(_avatarDownloadHandle);
        }

        _avatarDownloadHandle = Addressables.DownloadDependenciesAsync("avatar_1", false);

        try
        {
            await _avatarDownloadHandle.Task;

            if (_avatarDownloadHandle.Status == AsyncOperationStatus.Failed)
            {
                Debug.LogError($"[AvatarPicker] DownloadDependenciesAsync 'avatar_1' that bai: {_avatarDownloadHandle.OperationException}");
                return;
            }

            Debug.Log("[AvatarPicker] Preload 'avatar_1' xong, san sang hien ngay khong can cho tai.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AvatarPicker] DownloadDependenciesAsync 'avatar_1' that bai: {ex}");
        }
    }

    // P6-E3: giong OnPreloadAvatarButtonClicked nhung vua tai vua doc handle.PercentComplete moi frame
    // de gan len Slider - day la thanh loading THAT se dung lai o Phase 7, khong phai thanh gia lap chay
    // theo thoi gian. Dung Coroutine (yield return null) - dung idiom Unity/Addressables khuyen dung cho
    // kieu polling PercentComplete nay, dam bao luon chay tren main thread.
    public void OnPreloadAvatarWithProgressButtonClicked()
    {
        StartCoroutine(PreloadAvatarWithProgressRoutine());
    }

    private IEnumerator PreloadAvatarWithProgressRoutine()
    {
        if (_avatarDownloadHandle.IsValid() && !_avatarDownloadHandle.IsDone)
        {
            Debug.LogWarning("[AvatarPicker] Preload 'avatar_1' dang chay, bo qua lan bam nay.");
            yield break;
        }

        if (_avatarDownloadHandle.IsValid())
        {
            Addressables.Release(_avatarDownloadHandle);
        }

        _avatarDownloadHandle = Addressables.DownloadDependenciesAsync("avatar_1", false);

        if (avatarDownloadProgressSlider != null)
        {
            avatarDownloadProgressSlider.value = 0f;
        }

        while (!_avatarDownloadHandle.IsDone)
        {
            if (avatarDownloadProgressSlider != null)
            {
                avatarDownloadProgressSlider.value = _avatarDownloadHandle.PercentComplete;
            }

            yield return null;
        }

        if (avatarDownloadProgressSlider != null)
        {
            avatarDownloadProgressSlider.value = 1f;
        }

        if (_avatarDownloadHandle.Status == AsyncOperationStatus.Failed)
        {
            Debug.LogError($"[AvatarPicker] Preload 'avatar_1' (co progress) that bai: {_avatarDownloadHandle.OperationException}");
        }
        else
        {
            Debug.Log("[AvatarPicker] Preload 'avatar_1' (co progress) xong.");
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
