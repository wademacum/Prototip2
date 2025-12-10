using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(Camera))]
[ImageEffectAllowedInSceneView]
public class OceanEffect : MonoBehaviour
{
    public Shader oceanShader;
    public Material oceanMaterial;
    private Camera cam;
    private int frameCount = 0;

    void OnEnable()
    {
        cam = GetComponent<Camera>();
        cam.depthTextureMode |= DepthTextureMode.Depth;
        Debug.Log("OceanEffect.OnEnable: Depth texture enabled");

        // Try to find shader if not assigned
        if (oceanShader == null)
            oceanShader = Shader.Find("Hidden/Ocean");

        CreateMaterial();
    }

    void CreateMaterial()
    {
        if (oceanShader == null)
        {
            Debug.LogError("OceanEffect: Shader is missing! Please assign 'Hidden/Ocean' or 'Ocean' shader in the inspector.");
            return;
        }

        if (oceanMaterial == null || oceanMaterial.shader != oceanShader)
        {
            oceanMaterial = new Material(oceanShader);
            oceanMaterial.hideFlags = HideFlags.HideAndDontSave;
            Debug.Log("OceanEffect: Created new material using shader: " + oceanShader.name);
        }
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        frameCount++;

        if (oceanMaterial == null)
        {
            CreateMaterial();
            
            if (oceanMaterial == null)
            {
                if (frameCount % 60 == 0)
                    Debug.LogWarning("OceanEffect: Material is null, blitting source to dest.");
                Graphics.Blit(src, dst);
                return;
            }
        }

        // Debug shader parameters every 60 frames
        if (frameCount % 60 == 0)
        {
            Vector4 center = oceanMaterial.GetVector("_OceanCenter");
            float radius = oceanMaterial.GetFloat("_OceanRadius");
            // Debug.Log($"OceanEffect.Blit: Center={center}, Radius={radius}");
        }

        Graphics.Blit(src, dst, oceanMaterial);
    }
}

