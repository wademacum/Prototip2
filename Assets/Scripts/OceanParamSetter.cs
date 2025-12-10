using UnityEngine;

[ExecuteAlways]
public class OceanParamSetter : MonoBehaviour
{
    public OceanEffect ocean;
    public Transform planet;
    public float planetRadius = 1f;
    public Light sun;

    void Update()
    {
        if (ocean == null)
        {
            if (Application.isPlaying && Time.frameCount % 60 == 0) Debug.LogWarning("OceanParamSetter: OceanEffect reference is missing!");
            return;
        }
        
        if (ocean.oceanMaterial == null)
        {
            if (Application.isPlaying && Time.frameCount % 60 == 0) Debug.LogWarning("OceanParamSetter: OceanEffect material is missing!");
            return;
        }

        if (planet == null)
        {
            if (Application.isPlaying && Time.frameCount % 60 == 0) Debug.LogWarning("OceanParamSetter: Planet Transform reference is missing!");
            return;
        }

        Material mat = ocean.oceanMaterial;

        mat.SetVector("_OceanCenter", planet.position);
        mat.SetFloat("_OceanRadius", planetRadius);

        if (sun != null)
            mat.SetVector("_SunDirection", sun.transform.forward);
        else
            mat.SetVector("_SunDirection", new Vector3(0.4f, 0.8f, 0.3f));

        // Stefan’ın shaderının istediği ama default atanamayan parametreler:
        mat.SetFloat("planetScale", planetRadius);
        mat.SetFloat("depthMultiplier", 2.0f);
        mat.SetFloat("alphaMultiplier", 4.0f);

        mat.SetColor("colA", new Color(0, 0.2f, 0.4f));
        mat.SetColor("colB", new Color(0.0f, 0.45f, 0.7f));
        mat.SetColor("specularCol", Color.white);

        mat.SetFloat("smoothness", 0.85f);
        mat.SetFloat("waveStrength", 0.4f);
        mat.SetFloat("waveNormalScale", 2f);
        mat.SetFloat("waveSpeed", 1.2f);
        
        if (Application.isPlaying && Time.frameCount % 300 == 0)
        {
            Debug.Log($"OceanParamSetter: Updated material. Center={planet.position}, Radius={planetRadius}");
        }
    }
}
