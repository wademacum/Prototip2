using UnityEngine;

public class ColourGenerator
{
    ColourSettings settings;
    Material material;

    public Material Material
    {
        get
        {
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");

                // URP yoksa Standard'a düş
                if (shader == null)
                    shader = Shader.Find("Standard");

                material = new Material(shader);
            }
            return material;
        }
    }

    public ColourGenerator(ColourSettings settings)
    {
        this.settings = settings;
    }

    public void UpdateColours()
    {
        // URP
        if (Material.HasProperty("_BaseColor"))
            Material.SetColor("_BaseColor", settings.planetColor);

        // Standard
        Material.color = settings.planetColor;
    }
}
