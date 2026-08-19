using UnityEngine;
using UnityEngine.UI;

// P5-A3: chuan bi san 1 Texture2D de sau nay P5-A4 (dang tam hoan, cho Blaze) PutBytesAsync len Storage.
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
        Debug.Log($"[AvatarPicker] Da chon avatar {SelectedAvatar.width}x{SelectedAvatar.height}, san sang cho PutBytesAsync (P5-A4).");
    }

    // Placeholder don gian khi chua co anh that: 1 o mau ngau nhien de nhin thay ro moi lan bam nut la 1 "anh" khac.
    private Texture2D GeneratePlaceholderTexture()
    {
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color fill = Random.ColorHSV(0f, 1f, 0.5f, 0.8f, 0.7f, 1f);
        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}
