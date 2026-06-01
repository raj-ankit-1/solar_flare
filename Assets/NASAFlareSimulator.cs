using UnityEngine;
using System.Collections.Generic;

// --- Data Structures ---
[System.Serializable]
public class SolarFlare { public string flareID; public string classType; public float latitude; public float longitude; }
[System.Serializable]
public class FlareDatabase { public SolarFlare[] flares; }

// --- Animation State Tracker ---
public class AnimatedLoop
{
    public LineRenderer line;
    public Vector3 startPoint; 
    public Vector3 magneticPeak; 
    public Vector3 endPoint; 
    public float randomSeed; // Makes every flare wiggle differently
}

public class NASAFlareSimulator : MonoBehaviour
{
    [Header("Simulation Setup")]
    public Transform sunSphere;
    public Material flareMaterial;
    public TextAsset jsonDataset; 
    
    [Header("Plasma Physics (Animation)")]
    public float flowSpeed = -1.5f;    // Speed of plasma shooting along the loop
    public float turbulenceSpeed = 1.0f; // How fast the magnetic field wiggles
    public float turbulencePower = 1.5f; // How violently it bends out of shape

    private float sunRadius = 10f; 
    private List<AnimatedLoop> activeLoops = new List<AnimatedLoop>();

    void Start()
    {
        if (jsonDataset != null)
        {
            FlareDatabase db = JsonUtility.FromJson<FlareDatabase>(jsonDataset.text);
            foreach (SolarFlare flare in db.flares) { CreateCoronalLoop(flare); }
        }
    }

    void CreateCoronalLoop(SolarFlare data)
    {
        // 1. Calculate the math
        float explosionHeight = data.classType.StartsWith("X") ? 15f : (data.classType.StartsWith("M") ? 8f : 3f);  
        float latRad = data.latitude * Mathf.Deg2Rad;
        float lonRad = data.longitude * Mathf.Deg2Rad;
        float endLonRad = (data.longitude + 15f) * Mathf.Deg2Rad; 

        Vector3 startPoint = new Vector3(sunRadius * Mathf.Cos(latRad) * Mathf.Cos(lonRad), sunRadius * Mathf.Sin(latRad), sunRadius * Mathf.Cos(latRad) * Mathf.Sin(lonRad));
        Vector3 endPoint = new Vector3(sunRadius * Mathf.Cos(latRad) * Mathf.Cos(endLonRad), sunRadius * Mathf.Sin(latRad), sunRadius * Mathf.Cos(latRad) * Mathf.Sin(endLonRad));

        // 2. Build the visual ribbon
        GameObject loopObj = new GameObject("Flare_" + data.flareID);
        loopObj.transform.SetParent(sunSphere);
        loopObj.transform.localPosition = Vector3.zero;

        LineRenderer line = loopObj.AddComponent<LineRenderer>();
        if (flareMaterial != null) line.material = flareMaterial;
        
        line.useWorldSpace = false; 
        line.positionCount = 40; // Higher resolution for smoother bending
        line.textureMode = LineTextureMode.Tile; // Crucial for the flowing animation
        
        // 3. Make it wispy (Taper the width and fade the opacity at the roots)
        line.startWidth = 0.05f;
        line.endWidth = 0.05f;
        
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(1.0f, 0.2f), new GradientAlphaKey(1.0f, 0.8f), new GradientAlphaKey(0.0f, 1.0f) }
        );
        line.colorGradient = gradient;

        // 4. Save to animation list
        AnimatedLoop newLoop = new AnimatedLoop();
        newLoop.line = line;
        newLoop.startPoint = startPoint;
        newLoop.endPoint = endPoint;
        newLoop.magneticPeak = ((startPoint + endPoint) / 2f).normalized * (sunRadius + explosionHeight);
        newLoop.randomSeed = Random.Range(0f, 100f);
        
        activeLoops.Add(newLoop);
    }

    void Update()
    {
        // Animate every loop, every single frame
        foreach (AnimatedLoop loop in activeLoops)
        {
            int resolution = loop.line.positionCount;

            // 1. Calculate violent magnetic turbulence (Perlin Noise)
            float noiseX = (Mathf.PerlinNoise(Time.time * turbulenceSpeed, loop.randomSeed) - 0.5f) * turbulencePower;
            float noiseY = (Mathf.PerlinNoise(loop.randomSeed, Time.time * turbulenceSpeed) - 0.5f) * turbulencePower;
            float noiseZ = (Mathf.PerlinNoise(Time.time * turbulenceSpeed + 10f, loop.randomSeed + 10f) - 0.5f) * turbulencePower;
            
            // Apply the turbulence to the peak of the arch
            Vector3 dynamicPeak = loop.magneticPeak + new Vector3(noiseX, noiseY, noiseZ);

            // 2. Redraw the curve geometry
            for (int i = 0; i < resolution; i++)
            {
                float t = i / (float)(resolution - 1);
                loop.line.SetPosition(i, CalculateBezier(t, loop.startPoint, dynamicPeak, loop.endPoint));
            }

            // 3. Flow the plasma texture along the ribbon
            if (loop.line.material != null)
            {
                loop.line.material.mainTextureOffset = new Vector2(Time.time * flowSpeed, 0);
            }
            
            // 4. Make it pulse and throb in thickness
            loop.line.widthMultiplier = 2.0f + Mathf.Sin(Time.time * 4f + loop.randomSeed) * 0.5f;
        }
    }

    Vector3 CalculateBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1 - t; return (u * u * p0) + (2 * u * t * p1) + (t * t * p2);
    }
}