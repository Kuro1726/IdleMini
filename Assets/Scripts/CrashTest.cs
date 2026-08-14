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

        Crashlytics.LogException(new System.Exception("Test tu IdleMini"));
        Debug.Log("[CrashTest] Da gui non-fatal len Crashlytics.");
    }
}
