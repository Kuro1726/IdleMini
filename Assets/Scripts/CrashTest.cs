using Firebase.Crashlytics;
using UnityEngine;

public class CrashTest : MonoBehaviour
{
    public void OnTestCrashButtonClicked()
    {
        if (!FirebaseBootstrap.IsReady)
        {
            Debug.LogWarning("[CrashTest] Firebase chua san sang, bo qua.");
            return;
        }

        Crashlytics.Log("Bam nut Test Crash (non-fatal)");
        Crashlytics.LogException(new System.Exception("Test tu IdleMini"));
        Debug.Log("[CrashTest] Da gui non-fatal len Crashlytics.");
    }

    public void OnRealCrashButtonClicked()
    {
        Crashlytics.Log("Bam nut Real Crash (fatal)");
        Debug.Log("[CrashTest] Bat dau de quy vo han...");
        Recurse(0);
    }

    private int Recurse(int depth)
    {
        // Cong ket qua sau khi goi de quy -> khong phai tail-call, compiler khong the
        // bien thanh vong lap -> stack that su day len tung frame -> StackOverflowException that.
        return 1 + Recurse(depth + 1);
    }
}
