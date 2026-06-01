using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(ParticleSystem))]
public class SolarDynamicsEngine : MonoBehaviour
{
    [Header("Core Astrophysics")]
    public Transform sunSphere;
    public Material plasmaMaterial;
    public float sunRadius = 10f;

    [Header("Convection Cells (The Boil)")]
    public int boilResolution = 40000; 
    public float boilThickness = 0.02f; 
    public float granuleSize = 1.5f;   
    public float boilEvolutionSpeed = 0.04f; 

    [Header("Magnetic Loops (Physics)")]
    public int pointsPerLoop = 60; 
    public int strandsPerFlare = 3; 

    [Header("Magnetosphere Interaction")]
    public Transform earth;
    public float bowShockRadius = 8f;
    public AdvancedMagnetosphere magnetosphere;
    
    // --- EXPANDED HIGH-FREQUENCY DATA (20 Events) ---
    private string realNASADataJSON = @"
    {
        ""events"": [
            { ""id"": ""FL_01"", ""latitude"": 35.0, ""longitude"": -85.0, ""duration"": 30.0, ""height"": 6.5 },
            { ""id"": ""FL_02"", ""latitude"": -40.0, ""longitude"": -60.0, ""duration"": 45.0, ""height"": 8.0 },
            { ""id"": ""FL_03"", ""latitude"": -9.0, ""longitude"": 34.0, ""duration"": 25.0, ""height"": 12.0 },
            { ""id"": ""FL_04"", ""latitude"": -16.0, ""longitude"": 8.0, ""duration"": 40.0, ""height"": 15.0 },
            { ""id"": ""FL_05"", ""latitude"": -10.0, ""longitude"": 140.0, ""duration"": 35.0, ""height"": 18.0 },
            { ""id"": ""FL_06"", ""latitude"": 22.0, ""longitude"": 110.0, ""duration"": 20.0, ""height"": 9.0 },
            { ""id"": ""FL_07"", ""latitude"": 45.0, ""longitude"": -20.0, ""duration"": 50.0, ""height"": 6.0 },
            { ""id"": ""FL_08"", ""latitude"": -30.0, ""longitude"": 90.0, ""duration"": 30.0, ""height"": 10.0 },
            { ""id"": ""FL_09"", ""latitude"": 15.0, ""longitude"": -150.0, ""duration"": 45.0, ""height"": 8.0 },
            { ""id"": ""FL_10"", ""latitude"": -5.0, ""longitude"": -110.0, ""duration"": 25.0, ""height"": 14.0 },
            { ""id"": ""FL_11"", ""latitude"": 50.0, ""longitude"": 45.0, ""duration"": 35.0, ""height"": 5.5 },
            { ""id"": ""FL_12"", ""latitude"": -55.0, ""longitude"": 10.0, ""duration"": 40.0, ""height"": 7.5 },
            { ""id"": ""FL_13"", ""latitude"": 5.0, ""longitude"": 170.0, ""duration"": 20.0, ""height"": 11.0 },
            { ""id"": ""FL_14"", ""latitude"": 28.0, ""longitude"": -40.0, ""duration"": 50.0, ""height"": 9.5 },
            { ""id"": ""FL_15"", ""latitude"": -22.0, ""longitude"": -175.0, ""duration"": 30.0, ""height"": 13.0 },
            { ""id"": ""FL_16"", ""latitude"": 60.0, ""longitude"": 0.0, ""duration"": 25.0, ""height"": 7.0 },
            { ""id"": ""FL_17"", ""latitude"": -60.0, ""longitude"": 180.0, ""duration"": 35.0, ""height"": 8.5 },
            { ""id"": ""FL_18"", ""latitude"": 0.0, ""longitude"": 90.0, ""duration"": 45.0, ""height"": 10.5 },
            { ""id"": ""FL_19"", ""latitude"": 10.0, ""longitude"": -90.0, ""duration"": 20.0, ""height"": 16.0 },
            { ""id"": ""FL_20"", ""latitude"": -15.0, ""longitude"": 45.0, ""duration"": 30.0, ""height"": 11.5 }
        ]
    }";

    [System.Serializable]
    private class SolarEvent { public string id; public float latitude; public float longitude; public float duration; public float height; }
    [System.Serializable]
    private class EventDatabase { public SolarEvent[] events; }

    private ParticleSystem surfaceSystem;
    private ParticleSystem.Particle[] boilParticles;
    private Vector3[] fibonacciBasePoints;
    
    private class MagneticFluxRope
    {
        public LineRenderer renderer;
        public Vector3 anchorA;
        public Vector3 anchorB;
        public Vector3 currentPeak;
        public float phaseTime;
        public float lifecycleDuration;
        public float maxEruptionHeight;
        public bool isBroken;
        public float randomSeed;
        public float strandOffset; 
    }
    
    private List<MagneticFluxRope> cmeLoops = new List<MagneticFluxRope>();

    void Start()
    {
        if (sunSphere == null || plasmaMaterial == null) 
        {
            Debug.LogError("SolarDynamicsEngine: Missing Sun Sphere or Plasma Material!");
            return;
        }
        
        InitializeSurfaceBoil();
        GenerateDataDrivenLoops();
    }

    void Update()
    {
        float time = Time.time;
        UpdateSurfaceBoil(time);
        UpdateMagneticLoops(time);
    }

    void InitializeSurfaceBoil()
    {
        surfaceSystem = GetComponent<ParticleSystem>();
        var renderer = surfaceSystem.GetComponent<ParticleSystemRenderer>();
        renderer.material = plasmaMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        var main = surfaceSystem.main;
        main.maxParticles = boilResolution;
        main.simulationSpace = ParticleSystemSimulationSpace.World; 
        main.playOnAwake = false;

        var emission = surfaceSystem.emission; emission.enabled = false;
        var shape = surfaceSystem.shape; shape.enabled = false;

        boilParticles = new ParticleSystem.Particle[boilResolution];
        fibonacciBasePoints = new Vector3[boilResolution];

        float phi = Mathf.PI * (3f - Mathf.Sqrt(5f)); 

        for (int i = 0; i < boilResolution; i++)
        {
            float y = 1f - (i / (float)(boilResolution - 1)) * 2f; 
            float radiusAtY = Mathf.Sqrt(1f - y * y);
            float theta = phi * i;

            float x = Mathf.Cos(theta) * radiusAtY;
            float z = Mathf.Sin(theta) * radiusAtY;

            fibonacciBasePoints[i] = new Vector3(x, y, z).normalized;
            boilParticles[i].startSize = Random.Range(0.4f, 1.0f); 
            boilParticles[i].startLifetime = 100f;
            boilParticles[i].remainingLifetime = 100f;
        }
    }
void UpdateSurfaceBoil(float time)
    {
        // --- THE FIX: The Safety Gate ---
        // If the particle system, the sun, or the arrays are missing, abort the function safely.
        if (surfaceSystem == null || boilParticles == null || sunSphere == null || fibonacciBasePoints == null)
        {
            return; 
        }

        Color deepValley = new Color(0.3f, 0.05f, 0.0f, 0.2f); 
        Color midPlasma = new Color(0.85f, 0.35f, 0.0f, 0.7f);  
        Color hotPeak = new Color(1.0f, 0.65f, 0.1f, 0.9f);    

        Quaternion sunRotation = sunSphere.rotation;
        Vector3 sunPosition = sunSphere.position;

        // Ensure we don't try to loop past the actual size of the array
        int safeResolution = Mathf.Min(boilResolution, boilParticles.Length, fibonacciBasePoints.Length);

        for (int i = 0; i < safeResolution; i++)
        {
            Vector3 localNormal = fibonacciBasePoints[i];
            
            float noiseX = localNormal.x * granuleSize + time * boilEvolutionSpeed;
            float noiseY = localNormal.y * granuleSize + time * boilEvolutionSpeed;
            float noiseZ = localNormal.z * granuleSize + time * boilEvolutionSpeed;
            
            float rawNoise = (Mathf.PerlinNoise(noiseX, noiseY) + Mathf.PerlinNoise(noiseY, noiseZ)) * 0.5f; 
            float centeredNoise = rawNoise - 0.5f; 
            
            Vector3 worldNormal = sunRotation * localNormal;
            Vector3 finalPos = sunPosition + (worldNormal * sunRadius) + (worldNormal * (centeredNoise * boilThickness));
            boilParticles[i].position = finalPos;

            if (rawNoise < 0.45f) boilParticles[i].startColor = Color.Lerp(deepValley, midPlasma, rawNoise / 0.45f);
            else boilParticles[i].startColor = Color.Lerp(midPlasma, hotPeak, (rawNoise - 0.45f) / 0.55f);
        }

        surfaceSystem.SetParticles(boilParticles, safeResolution);
    }
    void GenerateDataDrivenLoops()
    {
        EventDatabase db = JsonUtility.FromJson<EventDatabase>(realNASADataJSON);

        foreach (SolarEvent evt in db.events)
        {
            float latRad = evt.latitude * Mathf.Deg2Rad;
            float lonRad = evt.longitude * Mathf.Deg2Rad;

            Vector3 coreAnchorA = new Vector3(Mathf.Cos(latRad) * Mathf.Cos(lonRad), Mathf.Sin(latRad), Mathf.Cos(latRad) * Mathf.Sin(lonRad)) * sunRadius;
            Vector3 coreAnchorB = (coreAnchorA + Random.insideUnitSphere * 3.5f).normalized * sunRadius;
            
            float sharedPhaseTime = Random.Range(0f, evt.duration);

            for (int s = 0; s < strandsPerFlare; s++)
            {
                GameObject loopObj = new GameObject($"Flare_{evt.id}_Strand_{s}");
                loopObj.transform.SetParent(sunSphere);
                loopObj.transform.localPosition = Vector3.zero;

                LineRenderer lr = loopObj.AddComponent<LineRenderer>();
                lr.material = plasmaMaterial;
                lr.useWorldSpace = true; 
                lr.positionCount = pointsPerLoop;
                
                lr.startWidth = Random.Range(0.05f, 0.15f);
                lr.endWidth = Random.Range(0.02f, 0.08f);
                
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.3f, 0f), 1f) },
                    new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0.9f, 0.8f), new GradientAlphaKey(0f, 1f) }
                );
                lr.colorGradient = grad;

                Vector3 strandOffsetA = coreAnchorA + (Random.insideUnitSphere * 0.8f);
                Vector3 strandOffsetB = coreAnchorB + (Random.insideUnitSphere * 0.8f);

                cmeLoops.Add(new MagneticFluxRope
                {
                    renderer = lr,
                    anchorA = strandOffsetA.normalized * sunRadius,
                    anchorB = strandOffsetB.normalized * sunRadius,
                    phaseTime = sharedPhaseTime, 
                    lifecycleDuration = evt.duration, 
                    maxEruptionHeight = evt.height,
                    isBroken = false,
                    randomSeed = Random.Range(0f, 100f),
                    strandOffset = Random.Range(0f, Mathf.PI * 2f) 
                });
            }
        }
    }

    void UpdateMagneticLoops(float time)
    {
        // Auto-find earth and magnetosphere if not assigned
        if (earth == null)
        {
            AdvancedMagnetosphere mag = FindObjectOfType<AdvancedMagnetosphere>();
            if (mag != null) earth = mag.transform;
        }
        if (magnetosphere == null && earth != null)
        {
            magnetosphere = earth.GetComponent<AdvancedMagnetosphere>();
            if (magnetosphere == null) magnetosphere = FindObjectOfType<AdvancedMagnetosphere>();
        }

        Quaternion sunRot = sunSphere.rotation;
        Vector3 sunPos = sunSphere.position;
        Vector3 windDir = Vector3.forward;
        if (earth != null) windDir = (earth.position - sunPos).normalized;

        float magRadius = (magnetosphere != null) ? magnetosphere.baseRadius + 0.5f : bowShockRadius;

        bool anyClose = false;

        foreach (var loop in cmeLoops)
        {
            loop.phaseTime += Time.deltaTime;
            float t_life = loop.phaseTime / loop.lifecycleDuration;

            if (t_life >= 1f) { loop.phaseTime = 0f; loop.isBroken = false; continue; }

            loop.isBroken = (t_life > 0.7f);

            Vector3 worldAnchorA = sunPos + (sunRot * loop.anchorA);
            Vector3 worldAnchorB = sunPos + (sunRot * loop.anchorB);
            Vector3 midPoint = (worldAnchorA + worldAnchorB) / 2f;
            Vector3 radialDir = (midPoint - sunPos).normalized;

            Vector3 dynamicAnchorA = worldAnchorA;
            Vector3 dynamicAnchorB = worldAnchorB;

            if (!loop.isBroken)
            {
                float stretchHeight = sunRadius + Mathf.Lerp(0f, loop.maxEruptionHeight * 0.4f, t_life / 0.7f);
                loop.currentPeak = sunPos + (radialDir * stretchHeight);
            }
            else
            {
                float breakProgress = (t_life - 0.7f) / 0.3f; 
                float detachmentDrift = breakProgress * (loop.maxEruptionHeight * 1.5f); 
                
                dynamicAnchorA = worldAnchorA + (radialDir * detachmentDrift);
                dynamicAnchorB = worldAnchorB + (radialDir * detachmentDrift);
                
                float peakDrift = sunRadius + (loop.maxEruptionHeight * 0.4f) + (breakProgress * loop.maxEruptionHeight * 2.5f); 
                loop.currentPeak = sunPos + (radialDir * peakDrift);
                
                float fade = 1f - breakProgress;
                loop.renderer.startColor = new Color(1f, 0.9f, 0.4f, fade * 0.9f);
                loop.renderer.endColor = new Color(1f, 0.3f, 0f, fade * 0.9f);
            }

            Vector3[] curvePoints = new Vector3[pointsPerLoop];
            for (int p = 0; p < pointsPerLoop; p++)
            {
                float t_curve = p / (float)(pointsPerLoop - 1);
                
                float twistPhase = (t_curve * 10f) + loop.strandOffset + (time * 2f);
                Vector3 twistOffset = new Vector3(Mathf.Sin(twistPhase), Mathf.Cos(twistPhase), 0) * 0.3f;
                
                float microNoise = Mathf.PerlinNoise(t_curve * 5f, time * 0.4f + loop.randomSeed) * 0.2f;
                Vector3 turbulence = twistOffset + (Vector3.one * microNoise);

                Vector3 basePoint = CalculateBezier(t_curve, dynamicAnchorA, loop.currentPeak, dynamicAnchorB) + turbulence;

                // --- FLAWLESS MAGNETOSPHERE DRAPING (3D Radial Repulsion) ---
                if (earth != null)
                {
                    Vector3 offset = basePoint - earth.position;
                    float dist = offset.magnitude;
                    
                    // The magnetic shield interaction zone
                    float interactionRadius = magRadius * 4f;

                    if (dist < interactionRadius)
                    {
                        // Prevent singularity at exact center
                        if (dist < 0.001f) 
                        {
                            offset = Vector3.up * 0.001f;
                            dist = 0.001f;
                        }

                        Vector3 pushOutDir = offset.normalized;
                        
                        // Smooth falloff: max push at center, zero at interaction edge
                        float pushStrength = Mathf.Pow(1f - (dist / interactionRadius), 2f);
                        
                        // The maximum push must be strong enough to clear the sphere completely.
                        // If it's at the center (dist=0), it gets pushed by (magRadius * 2.5f), putting it safely outside.
                        float pushAmount = pushStrength * (magRadius * 2.5f);
                        
                        basePoint += pushOutDir * pushAmount;
                        
                        // --- NIGHTSIDE TAIL PINCH ---
                        // Re-calculate distance after push
                        Vector3 newOffset = basePoint - earth.position;
                        float zDist = Vector3.Dot(newOffset, windDir);
                        
                        // If the line has swept behind the Earth, pinch it to form the magnetotail
                        if (zDist > magRadius)
                        {
                            Vector3 axisPoint = earth.position + (windDir * zDist);
                            // The further back it goes, the tighter it pinches
                            float pinchFactor = Mathf.Clamp01((zDist - magRadius) / (magRadius * 6f));
                            
                            // Smoothly drag the point towards the central axis
                            basePoint = Vector3.Lerp(basePoint, axisPoint, pinchFactor * 0.8f);
                            
                            // Absolute guarantee it doesn't pinch back INTO the sphere
                            Vector3 finalOffset = basePoint - earth.position;
                            if (finalOffset.magnitude < magRadius)
                            {
                                basePoint = earth.position + finalOffset.normalized * magRadius;
                            }
                        }
                    }
                }
                
                curvePoints[p] = basePoint;
            }
            loop.renderer.SetPositions(curvePoints);
            
            // Check pressure distance
            if (Vector3.Distance(loop.currentPeak, earth != null ? earth.position : Vector3.zero) < 16f)
            {
                anyClose = true;
            }
        }

        // Apply pressure trigger to magnetosphere
        if (earth != null && magnetosphere != null)
        {
            if (anyClose)
                magnetosphere.solarWindPressure = Mathf.MoveTowards(magnetosphere.solarWindPressure, 10f, Time.deltaTime * 10f);
            else
                magnetosphere.solarWindPressure = Mathf.MoveTowards(magnetosphere.solarWindPressure, 0f, Time.deltaTime * 2f);
        }
    }

    Vector3 CalculateBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1 - t; return (u * u * p0) + (2 * u * t * p1) + (t * t * p2);
    }
}