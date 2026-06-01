using UnityEngine;

public class VolumetricProminenceEngine : MonoBehaviour
{
    [Header("Simulation Setup")]
    public Transform sunSphere;
    public Material plasmaMaterial; // We will plug in your TruePlasmaMat here
    public float sunRadius = 10f;
    
    [Header("MHD Volumetric Data")]
    public int particleCount = 15000;       
    public float prominenceThickness = 1.5f; 
    public float eruptionSpeed = 0.5f;
    
    private ParticleSystem plasmaSystem;
    private ParticleSystem.Particle[] particles;
    
    private struct PlasmaNode { public float curveT; public Vector3 radialOffset; public float heat; }
    private PlasmaNode[] nodes;

    private Vector3 anchorA, anchorB;
    private float currentPeakHeight;
    private float simulationTime;

    void Start()
    {
        if (sunSphere == null || plasmaMaterial == null) 
        {
            Debug.LogError("Missing Sun Sphere or Material!");
            return;
        }

        // Initialize the Particle System safely
        gameObject.AddComponent<ParticleSystem>();
        plasmaSystem = GetComponent<ParticleSystem>();
        var renderer = plasmaSystem.GetComponent<ParticleSystemRenderer>();
        renderer.material = plasmaMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        var main = plasmaSystem.main;
        main.maxParticles = particleCount;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false; 

        var emission = plasmaSystem.emission; emission.enabled = false;
        var shape = plasmaSystem.shape; shape.enabled = false;

        // SOHO geographical anchors
        float lat = 35f * Mathf.Deg2Rad;
        float lon1 = -85f * Mathf.Deg2Rad;
        float lon2 = -65f * Mathf.Deg2Rad;
        anchorA = new Vector3(sunRadius * Mathf.Cos(lat) * Mathf.Cos(lon1), sunRadius * Mathf.Sin(lat), sunRadius * Mathf.Cos(lat) * Mathf.Sin(lon1));
        anchorB = new Vector3(sunRadius * Mathf.Cos(lat) * Mathf.Cos(lon2), sunRadius * Mathf.Sin(lat), sunRadius * Mathf.Cos(lat) * Mathf.Sin(lon2));
        currentPeakHeight = sunRadius + 2f; 

        InitializePlasmaVolume();
    }

    void InitializePlasmaVolume()
    {
        particles = new ParticleSystem.Particle[particleCount];
        nodes = new PlasmaNode[particleCount];

        for (int i = 0; i < particleCount; i++)
        {
            float t = (float)i / particleCount;
            Vector3 offset = Random.insideUnitSphere * prominenceThickness;
            float heatValue = 1f - (offset.magnitude / prominenceThickness);

            nodes[i] = new PlasmaNode { curveT = t, radialOffset = offset, heat = heatValue };
            
            // THE BUG FIX: Explicitly allocating size and lifetime so they don't default to 0
            particles[i].startSize = Random.Range(1.0f, 2.5f); 
            particles[i].startLifetime = 100f;
            particles[i].remainingLifetime = 100f;
        }
    }

    void LateUpdate()
    {
        simulationTime += Time.deltaTime;
        currentPeakHeight += Time.deltaTime * eruptionSpeed * (currentPeakHeight * 0.1f);
        
        Vector3 midPoint = (anchorA + anchorB) / 2f;
        Vector3 peak = midPoint.normalized * currentPeakHeight;

        Color hotCore = new Color(1f, 0.9f, 0.2f, 1f);   
        Color midPlasma = new Color(0.9f, 0.3f, 0.0f, 0.6f); 
        Color edgeGas = new Color(0.5f, 0.0f, 0.0f, 0.1f);   

        for (int i = 0; i < particleCount; i++)
        {
            PlasmaNode node = nodes[i];
            Vector3 centerPos = CalculateBezier(node.curveT, anchorA, peak, anchorB);

            float boilSpeed = 2f;
            float nx = Mathf.PerlinNoise(centerPos.y * 0.5f + simulationTime * boilSpeed, 0f) - 0.5f;
            float ny = Mathf.PerlinNoise(centerPos.z * 0.5f + simulationTime * boilSpeed, 10f) - 0.5f;
            float nz = Mathf.PerlinNoise(centerPos.x * 0.5f + simulationTime * boilSpeed, 20f) - 0.5f;
            Vector3 turbulence = new Vector3(nx, ny, nz) * 2f;

            float thicknessMultiplier = Mathf.Sin(node.curveT * Mathf.PI); 
            Vector3 finalPos = centerPos + (node.radialOffset * thicknessMultiplier) + turbulence;
            
            if (node.curveT < 0.05f || node.curveT > 0.95f) finalPos = centerPos; 

            particles[i].position = finalPos + sunSphere.position;

            if (node.heat > 0.7f) particles[i].startColor = Color.Lerp(midPlasma, hotCore, (node.heat - 0.7f) / 0.3f);
            else particles[i].startColor = Color.Lerp(edgeGas, midPlasma, node.heat / 0.7f);
        }

        plasmaSystem.SetParticles(particles, particleCount);
    }

    Vector3 CalculateBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1 - t; return (u * u * p0) + (2 * u * t * p1) + (t * t * p2);
    }
}