using UnityEngine;

// Only the active arena supplies the main camera's background. A local override
// keeps the picture independent of changes to ambient light and other cameras.
[DisallowMultipleComponent]
public sealed class YMArenaSky : MonoBehaviour
{
    public Material picture;

    void OnEnable()
    {
        var camera = Camera.main;
        if (!camera) return;
        if (!camera.TryGetComponent(out Skybox background) && picture)
            background = camera.gameObject.AddComponent<Skybox>();
        if (background)
        {
            background.material = picture;
            background.enabled = picture;
        }
        camera.clearFlags = picture ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
    }
}
