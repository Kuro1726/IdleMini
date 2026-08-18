using System;
using System.Threading.Tasks;
using Firebase.Auth;
using Google;
using UnityEngine;

public class AuthService : MonoBehaviour
{
    public static AuthService Instance { get; private set; }

    public string Uid { get; private set; }

    // Lay o Firebase Console > Authentication > Sign-in method > Google > Web SDK configuration > Web client ID.
    [SerializeField] string googleWebClientId;

    FirebaseAuth auth;
    FirebaseUser currentUser;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (auth != null) auth.StateChanged -= OnAuthStateChanged;
    }

    // Khong duoc goi FirebaseAuth.DefaultInstance trong Awake(): CheckAndFixDependenciesAsync ben
    // FirebaseBootstrap chay bat dong bo, khong dam bao xong truoc Awake() cua script nay -> race condition
    // -> "Don't call Firebase functions before CheckDependencies has finished". Chi khoi tao auth khi thuc su dung.
    void EnsureAuth()
    {
        if (auth != null) return;
        auth = FirebaseAuth.DefaultInstance;
        auth.StateChanged += OnAuthStateChanged;
    }

    // P3-C1: bat su kien StateChanged de biet moi lan login/logout, kha nang se xay ra
    // moi khi Link/SignIn thanh cong hoac session het han, khong chi luc goi SignInAnonymous().
    void OnAuthStateChanged(object sender, EventArgs eventArgs)
    {
        if (auth.CurrentUser == currentUser) return;

        bool signedIn = auth.CurrentUser != null;

        if (!signedIn && currentUser != null)
        {
            Debug.Log($"[Auth] Logout, uid={currentUser.UserId}");
        }

        currentUser = auth.CurrentUser;

        if (signedIn)
        {
            Debug.Log($"[Auth] Login, uid={currentUser.UserId}");
        }
    }

    public async Task SignInAnonymous()
    {
        EnsureAuth();
        var result = await auth.SignInAnonymouslyAsync();
        Uid = result.User.UserId;
        Debug.Log($"[Auth] uid = {Uid}");

        // P3-C2: ID token la thu gui len server rieng (neu co) de server verify chinh chu,
        // khong phai thu dung de query Firestore/Storage - 2 cai do chi can uid.
        string idToken = await result.User.TokenAsync(false);
        Debug.Log($"[Auth] idToken = {idToken}");
    }

    // P3-D6: goi tu nut "Backup tai khoan". Dung LinkWithCredentialAsync (khong phai SignInWithCredentialAsync)
    // de giu nguyen uid + save hien tai, chi gan them provider Google vao tai khoan anonymous dang co.
    public async void LinkWithGoogle()
    {
        EnsureAuth();

        if (GoogleSignIn.Configuration == null)
        {
            GoogleSignIn.Configuration = new GoogleSignInConfiguration
            {
                RequestIdToken = true,
                RequestEmail = true,
                WebClientId = googleWebClientId,
            };
        }

        try
        {
            GoogleSignInUser googleUser = await GoogleSignIn.DefaultInstance.SignIn();
            Credential credential = GoogleAuthProvider.GetCredential(googleUser.IdToken, null);

            AuthResult linkResult = await auth.CurrentUser.LinkWithCredentialAsync(credential);
            Debug.Log($"[Auth] Link Google thanh cong, uid={linkResult.User.UserId}, email={linkResult.User.Email}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Auth] Link Google that bai: {ex}");
        }
    }

    // P3-E1: THI NGHIEM co y dung SAI - SignInWithCredentialAsync thay vi Link. Chi de test roi go bo,
    // khong dung trong flow that. Muc dich: tan mat thay uid doi = mat save cu khi dung nham ham nay.
    public async void SignInWithGoogle_ThiNghiemSai()
    {
        EnsureAuth();

        if (GoogleSignIn.Configuration == null)
        {
            GoogleSignIn.Configuration = new GoogleSignInConfiguration
            {
                RequestIdToken = true,
                RequestEmail = true,
                WebClientId = googleWebClientId,
            };
        }

        try
        {
            string uidTruoc = auth.CurrentUser?.UserId;

            GoogleSignInUser googleUser = await GoogleSignIn.DefaultInstance.SignIn();
            Credential credential = GoogleAuthProvider.GetCredential(googleUser.IdToken, null);

            FirebaseUser signInResult = await auth.SignInWithCredentialAsync(credential);
            string uidSau = signInResult.UserId;

            Debug.Log($"[Auth][THI NGHIEM SAI] uid truoc={uidTruoc}, uid sau={uidSau}, DOI UID={uidTruoc != uidSau}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Auth][THI NGHIEM SAI] loi: {ex}");
        }
    }
}
