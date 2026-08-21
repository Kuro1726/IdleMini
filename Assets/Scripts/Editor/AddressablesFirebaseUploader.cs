using UnityEditor;
using UnityEngine;

// P6-F6: ban rut gon cua FirebaseBundleUploader.cs ben IdleLotl (P5-R1) - IdleLotl tu viet OAuth2
// loopback + goi thang GCS JSON API qua HttpClient. O day dung gcloud CLI (da dang nhap san qua
// "gcloud auth login") thay vi tu lam OAuth - it code hon nhieu, van dung dung nguyen ly: dev tu
// upload bang tai khoan CA NHAN cua minh, khac han Firebase.Auth luc runtime nguoi choi dung.
public static class AddressablesFirebaseUploader
{
    private const string Bucket = "idle-mini-learn.firebasestorage.app";

    [MenuItem("IdleMini/Upload Addressables to Firebase Storage")]
    public static void Upload()
    {
        string buildTarget = EditorUserBuildSettings.activeBuildTarget.ToString();
        string localPath = $"ServerData/{buildTarget}";
        string remoteRoot = $"gs://{Bucket}/";

        if (!System.IO.Directory.Exists(localPath))
        {
            Debug.LogError($"[AddressablesFirebaseUploader] Khong tim thay '{localPath}' - build Addressables content truoc (Groups > Build > New Build/Update a Previous Build).");
            return;
        }

        // Goi qua duong dan day du thay vi chi "gcloud" - Unity Editor dang chay tu TRUOC luc cai
        // gcloud SDK nen PATH cua no (va moi process con no sinh ra) van la PATH cu, du co dong/mo lai
        // project (chi tat han Unity.exe roi mo lai tu Hub moi chac chan nhan PATH moi).
        // Dung ArgumentList (khong phai chuoi Arguments ghep tay) de moi phan tu tu dong duoc quote
        // dung cach - "cmd /c" voi duong dan co khoang trang ("Cloud SDK") ghep chuoi tay rat de sai.
        string gcloudPath = System.IO.Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
            "Google", "Cloud SDK", "google-cloud-sdk", "bin", "gcloud.cmd");

        var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        psi.ArgumentList.Add("/c");
        psi.ArgumentList.Add(gcloudPath);
        psi.ArgumentList.Add("storage");
        psi.ArgumentList.Add("cp");
        psi.ArgumentList.Add("-r");
        psi.ArgumentList.Add(localPath);
        psi.ArgumentList.Add(remoteRoot);

        Debug.Log($"[AddressablesFirebaseUploader] Dang upload '{localPath}' len '{remoteRoot}{buildTarget}'...");

        using var process = System.Diagnostics.Process.Start(psi);
        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            Debug.LogError($"[AddressablesFirebaseUploader] Upload that bai (exit {process.ExitCode}):\n{error}\n\n(Neu bao 'gcloud khong nhan dien duoc' hoac loi quyen: chay 'gcloud auth login' + 'gcloud config set project idle-mini-learn' trong terminal 1 lan.)");
        }
        else
        {
            Debug.Log($"[AddressablesFirebaseUploader] Upload xong len {remoteRoot}{buildTarget}\n{output}");
        }
    }
}
