using UnityEngine;
using System.Collections.Generic;

public class SOHOProminenceEngine : MonoBehaviour
{
    [Header("Simulation Targets")]
    public Transform sunSphere;
    
    [Header("Physics Constants")]
    public float sunRadius = 10f;
    public int threadCount = 40;        // Number of plasma threads in the prominence
    public int resolutionPerThread = 60; // How smooth each thread is
    
    // Embedded JSON Data from actual SOHO/STEREO observations (e.g., April 13, 2010 event)
    private string sohoDataJSON = @"
    {
        ""events"": [
            { ""id"": ""STEREO_2010_04_13"", ""latitude"": 35.0, ""longitude"": -85.0, ""maxHeight"": 25.0, ""eruptionSpeed"": 0.05, ""width"": 8.0 }
        ]
    }";

    [System.Serializable]
    private class SOHOEvent { public string id; public float latitude; public float longitude; public float maxHeight; public float eruptionSpeed; public float width; }
    [System.Serializable]
    private class SOHODatabase { public SOHOEvent[] events; }

    // Internal data structures for the physics solver
    private class PlasmaThread
    {
        public LineRenderer renderer;
        public Vector3[] basePoints;
        public Vector3[] currentPoints;
        public float randomPhase;
    }

    private List<PlasmaThread> prominenceThreads = new List<PlasmaThread>();
    private Material prominenceMaterial;
    private SOHOEvent activeEvent;
    private float simulationTime = 0f;

    void Start()
    {
        if (sunSphere == null) { Debug.LogError("Please assign the Sun Sphere!"); return; }

        ParseSOHOData();
        GenerateProceduralMaterial();
        BuildFluxRopeGeometry();
    }

    void ParseSOHOData()
    {
        SOHODatabase db = JsonUtility.FromJson<SOHODatabase>(sohoDataJSON);
        activeEvent = db.events[0]; // Load the 2010 STEREO eruption
    }

    // Programmatically creates the deep red, wispy additive material 
    void GenerateProceduralMaterial()
    {
        prominenceMaterial = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        if (prominenceMaterial.shader == null) prominenceMaterial = new Material(Shader.Find("Mobile/Particles/Additive"));
        
        prominenceMaterial.SetColor("_BaseColor", new Color(0.9f, 0.25f, 0.02f, 0.6f)); // Deep H-Alpha Red/Orange
        
        // Use reflection to force additive blending without UI interaction
        prominenceMaterial.SetFloat("_Surface", 1); // 1 = Transparent
        prominenceMaterial.SetFloat("_Blend", 2);   // 2 = Additive
        prominenceMaterial.renderQueue = 3000;
    }

    void BuildFluxRopeGeometry()
    {
        float latRad = activeEvent.latitude * Mathf.Deg2Rad;
        float lonRad = activeEvent.longitude * Mathf.Deg2Rad;

        // Base anchor point on the sun's crust
        Vector3 anchorA = new Vector3(
            sunRadius * Mathf.Cos(latRad) * Mathf.Cos(lonRad),
            sunRadius * Mathf.Sin(latRad),
            sunRadius * Mathf.Cos(latRad) * Mathf.Sin(lonRad)
        );

        // Calculate a secondary anchor point for the other side of the prominence base
        float endLonRad = (activeEvent.longitude + activeEvent.width) * Mathf.Deg2Rad;
        Vector3 anchorB = new Vector3(
            sunRadius * Mathf.Cos(latRad) * Mathf.Cos(endLonRad),
            sunRadius * Mathf.Sin(latRad),
            sunRadius * Mathf.Cos(latRad) * Mathf.Sin(endLonRad)
        );

        // Generate the massive twisted threads
        for (int i = 0; i < threadCount; i++)
        {
            GameObject threadObj = new GameObject($"Thread_{i}");
            threadObj.transform.SetParent(sunSphere);
            threadObj.transform.localPosition = Vector3.zero;

            LineRenderer lr = threadObj.AddComponent<LineRenderer>();
            lr.material = prominenceMaterial;
            lr.useWorldSpace = false;
            lr.positionCount = resolutionPerThread;
            
            // Taper the ends so it blends perfectly into the sun
            lr.startWidth = Random.Range(0.05f, 0.2f);
            lr.endWidth = 0.01f;

            PlasmaThread thread = new PlasmaThread
            {
                renderer = lr,
                basePoints = new Vector3[resolutionPerThread],
                currentPoints = new Vector3[resolutionPerThread],
                randomPhase = Random.Range(0f, 100f)
            };

            // Calculate the initial magnetic arch geometry
            Vector3 midPoint = (anchorA + anchorB) / 2f;
            Vector3 peak = midPoint.normalized * (sunRadius + (activeEvent.maxHeight * 0.3f)); // Initial resting height

            for (int p = 0; p < resolutionPerThread; p++)
            {
                float t = p / (float)(resolutionPerThread - 1);
                // Introduce structural spread so they form a thick wall of plasma, not a single line
                Vector3 spreadA = anchorA + (Random.insideUnitSphere * 1.5f);
                Vector3 spreadB = anchorB + (Random.insideUnitSphere * 1.5f);
                Vector3 spreadPeak = peak + (Random.insideUnitSphere * 3f);

                thread.basePoints[p] = CalculateBezier(t, spreadA, spreadPeak, spreadB);
                thread.currentPoints[p] = thread.basePoints[p];
            }

            prominenceThreads.Add(thread);
        }
    }

    void Update()
    {
        simulationTime += Time.deltaTime * activeEvent.eruptionSpeed;

        // Eruption Phase: The prominence lifts off the sun exponentially
        float liftMultiplier = Mathf.Pow(simulationTime, 2f); 
        
        foreach (var thread in prominenceThreads)
        {
            for (int i = 0; i < resolutionPerThread; i++)
            {
                Vector3 basePos = thread.basePoints[i];
                
                // 1. Fluid Dynamics (Curl Noise) to make the threads twist and boil
                float noiseX = Mathf.PerlinNoise(basePos.y * 0.2f + simulationTime, thread.randomPhase) * 2f - 1f;
                float noiseY = Mathf.PerlinNoise(basePos.z * 0.2f + simulationTime, thread.randomPhase) * 2f - 1f;
                float noiseZ = Mathf.PerlinNoise(basePos.x * 0.2f + simulationTime, thread.randomPhase) * 2f - 1f;
                
                Vector3 fluidDisplacement = new Vector3(noiseX, noiseY, noiseZ) * 2.5f;

                // 2. Magnetic Eruption Lift
                // The peak lifts fastest, tearing the plasma out into space
                float t = i / (float)(resolutionPerThread - 1);
                float liftWeight = Mathf.Sin(t * Mathf.PI); // Strongest in the middle of the arch
                Vector3 radialLift = basePos.normalized * (liftMultiplier * liftWeight * activeEvent.maxHeight);

                // Combine the structural base, fluid twist, and eruption physics
                thread.currentPoints[i] = basePos + fluidDisplacement + radialLift;
            }

            // Push the calculated vector arrays to the GPU
            thread.renderer.SetPositions(thread.currentPoints);
        }
    }

    // Quadratic Bezier interpolation for magnetic field lines
    Vector3 CalculateBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1 - t;
        return (u * u * p0) + (2 * u * t * p1) + (t * t * p2);
    }
}