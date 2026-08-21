using UnityEngine;
using UnityEngine.ResourceManagement;

// P6-E: AsyncOperationHandle.Task khong bao gio throw khi Addressables operation that bai (TrySetResult
// ca 2 truong hop) - neu quen tu check handle.Status == Failed o tung noi goi, loi se "bien mat" khong
// log gi ca. Dang ky ResourceManager.ExceptionHandler 1 lan luc khoi dong de MOI operation that bai o BAT
// KY dau trong code deu tu dong log ra, khong phu thuoc noi goi co nho check Status hay khong.
public static class AddressablesDiagnostics
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InstallExceptionHandler()
    {
        ResourceManager.ExceptionHandler = (handle, exception) =>
        {
            Debug.LogError($"[Addressables] '{handle.DebugName}' that bai: {exception}");
        };
    }
}
