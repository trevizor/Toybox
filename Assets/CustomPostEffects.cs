using UnityEngine;
using System.Collections;
[ExecuteInEditMode]
public class CustomPostEffects : MonoBehaviour
{
    public Shader shader;
    private Material material;
    public float threshold = 0.8f;
    public float intensity = 1f;
    public float offset = 0.001f;
    public Vector3 colorOffset = new Vector3(0.01f, -0.005f, 0.02f);
    // Creates a private material used to the effect
    void Awake()
    {
        material = new Material(shader);
    }

    // Postprocess the image
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!material)
        {
            Graphics.Blit(source, destination);
            return;
        }
        material.SetFloat("_Threshold", threshold);
        material.SetFloat("_Intensity", intensity);
        material.SetFloat("_Offset", offset);
        material.SetVector("_ColorOffset", colorOffset);
        
        Graphics.Blit(source, destination, material);
    }
}