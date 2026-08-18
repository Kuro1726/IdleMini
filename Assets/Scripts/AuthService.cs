using System;
using System.Threading.Tasks;
using Firebase.Auth;
using UnityEngine;

public class AuthService : MonoBehaviour
{
    public static AuthService Instance { get; private set; }

    public string Uid { get; private set; }

    FirebaseAuth auth;
    FirebaseUser currentUser;

    void Awake()
    {
        Instance = this;
        auth = FirebaseAuth.DefaultInstance;
        auth.StateChanged += OnAuthStateChanged;
    }

    void OnDestroy()
    {
        auth.StateChanged -= OnAuthStateChanged;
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
        var result = await auth.SignInAnonymouslyAsync();
        Uid = result.User.UserId;
        Debug.Log($"[Auth] uid = {Uid}");
    }
}
