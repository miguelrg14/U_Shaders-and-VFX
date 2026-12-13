using UnityEngine;

/// <summary>
/// Image effects for the planet demo: ocean first, atmosphere second.
/// Fills the uniforms of OceanEffect.shader and Atmosphere.shader and bakes the
/// optical depth lookup texture used by the atmosphere with AtmosphereTexture.compute.
/// </summary>
[ExecuteAlways, ImageEffectAllowedInSceneView, RequireComponent(typeof(Camera))]
public class PlanetEffects : MonoBehaviour
{
    public PlanetMesh planet;
    public Light sun;

    [Header("Ocean")]
    public bool ocean = true;
    public Shader oceanShader;
    [Tooltip("Ocean radius relative to the planet radius")]
    public float oceanLevel = 1f;
    public float depthMultiplier = 15f;
    public float alphaMultiplier = 70f;
    public Color shallowColour = new Color(0.314f, 0.943f, 0.758f);
    public Color deepColour = new Color(0.059f, 0.157f, 0.357f);
    public Color specularColour = new Color(0.967f, 1f, 0.882f);
    public Texture2D waveNormalA;
    public Texture2D waveNormalB;
    [Range(0, 1)] public float waveStrength = 0.668f;
    public float waveScale = 25f;
    public float waveSpeed = 0.5f;
    [Range(0, 1)] public float smoothness = 0.927f;

    [Header("Atmosphere")]
    public bool atmosphere = true;
    public Shader atmosphereShader;
    public ComputeShader opticalDepthCompute;
    public Texture2D blueNoise;
    public int textureSize = 256;
    public int inScatteringPoints = 10;
    public int opticalDepthPoints = 100;
    public float densityFalloff = 4.3f;
    public Vector3 wavelengths = new Vector3(700, 530, 460);
    public float scatteringStrength = 21.23f;
    public float intensity = 1f;
    public float ditherStrength = 1f;
    public float ditherScale = 3.89f;
    [Range(0, 1)] public float atmosphereScale = 0.322f;

    Material oceanMat, atmosphereMat;
    RenderTexture opticalDepthTexture;
    bool bakeDirty = true;

    void OnEnable()
    {
        GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth;
        bakeDirty = true;
    }

    void OnValidate() => bakeDirty = true;

    void OnDisable()
    {
        if (opticalDepthTexture != null) opticalDepthTexture.Release();
        opticalDepthTexture = null;
    }

    [ImageEffectOpaque]
    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        bool drawOcean = ocean && oceanShader != null && planet != null;
        bool drawAtmosphere = atmosphere && atmosphereShader != null && opticalDepthCompute != null && planet != null && SystemInfo.supportsComputeShaders;
        if (!drawOcean && !drawAtmosphere)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Vector3 centre = planet.transform.position;
        float radius = planet.radius;
        Vector3 dirToSun = sun != null ? -sun.transform.forward : Vector3.up;

        RenderTexture current = source;
        RenderTexture temp = null;

        if (drawOcean)
        {
            if (oceanMat == null || oceanMat.shader != oceanShader) oceanMat = new Material(oceanShader);
            oceanMat.SetVector("oceanCentre", centre);
            oceanMat.SetFloat("oceanRadius", radius * oceanLevel);
            oceanMat.SetFloat("planetScale", radius);
            oceanMat.SetVector("dirToSun", dirToSun);
            oceanMat.SetFloat("depthMultiplier", depthMultiplier);
            oceanMat.SetFloat("alphaMultiplier", alphaMultiplier);
            oceanMat.SetColor("colA", shallowColour);
            oceanMat.SetColor("colB", deepColour);
            oceanMat.SetColor("specularCol", specularColour);
            oceanMat.SetTexture("waveNormalA", waveNormalA);
            oceanMat.SetTexture("waveNormalB", waveNormalB);
            oceanMat.SetFloat("waveStrength", waveStrength);
            oceanMat.SetFloat("waveNormalScale", waveScale);
            oceanMat.SetFloat("waveSpeed", waveSpeed);
            oceanMat.SetFloat("smoothness", smoothness);
            oceanMat.SetVector("params", new Vector4(1, 0, 0, 0)); // x = output alpha

            if (drawAtmosphere)
            {
                temp = RenderTexture.GetTemporary(source.descriptor);
                Graphics.Blit(current, temp, oceanMat);
                current = temp;
            }
            else
            {
                Graphics.Blit(current, destination, oceanMat);
                return;
            }
        }

        if (atmosphereMat == null || atmosphereMat.shader != atmosphereShader) atmosphereMat = new Material(atmosphereShader);
        BakeOpticalDepth();
        // Rayleigh scattering is inversely proportional to wavelength^4.
        Vector3 scattering = new Vector3(
            Mathf.Pow(400f / wavelengths.x, 4),
            Mathf.Pow(400f / wavelengths.y, 4),
            Mathf.Pow(400f / wavelengths.z, 4)) * scatteringStrength;
        atmosphereMat.SetVector("planetCentre", centre);
        atmosphereMat.SetFloat("planetRadius", radius);
        atmosphereMat.SetFloat("atmosphereRadius", (1 + atmosphereScale) * radius);
        atmosphereMat.SetFloat("oceanRadius", ocean ? radius * oceanLevel : 0f);
        atmosphereMat.SetVector("dirToSun", dirToSun);
        atmosphereMat.SetInt("numInScatteringPoints", inScatteringPoints);
        atmosphereMat.SetInt("numOpticalDepthPoints", opticalDepthPoints);
        atmosphereMat.SetFloat("densityFalloff", densityFalloff);
        atmosphereMat.SetVector("scatteringCoefficients", scattering);
        atmosphereMat.SetFloat("intensity", intensity);
        atmosphereMat.SetFloat("ditherStrength", ditherStrength);
        atmosphereMat.SetFloat("ditherScale", ditherScale);
        atmosphereMat.SetTexture("_BlueNoise", blueNoise);
        atmosphereMat.SetTexture("_BakedOpticalDepth", opticalDepthTexture);
        Graphics.Blit(current, destination, atmosphereMat);

        if (temp != null) RenderTexture.ReleaseTemporary(temp);
    }

    // Optical depth along a straight ray only depends on the start height and the angle
    // with the up vector, so it is baked once into a 2D texture (x: angle, y: height).
    void BakeOpticalDepth()
    {
        if (!bakeDirty && opticalDepthTexture != null && opticalDepthTexture.IsCreated()) return;
        if (opticalDepthTexture == null || opticalDepthTexture.width != textureSize)
        {
            if (opticalDepthTexture != null) opticalDepthTexture.Release();
            opticalDepthTexture = new RenderTexture(textureSize, textureSize, 0, RenderTextureFormat.ARGBFloat)
            {
                enableRandomWrite = true,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            opticalDepthTexture.Create();
        }
        opticalDepthCompute.SetTexture(0, "Result", opticalDepthTexture);
        opticalDepthCompute.SetInt("textureSize", textureSize);
        opticalDepthCompute.SetInt("numOutScatteringSteps", opticalDepthPoints);
        opticalDepthCompute.SetFloat("atmosphereRadius", 1 + atmosphereScale);
        opticalDepthCompute.SetFloat("densityFalloff", densityFalloff);
        int groups = Mathf.CeilToInt(textureSize / 8f);
        opticalDepthCompute.Dispatch(0, groups, groups, 1);
        bakeDirty = false;
    }
}
