using UnityEngine;
using System.Collections.Generic;

public class AdvancedMagnetosphere : MonoBehaviour
{
    [Header("Cosmic Bodies")]
    public Transform sun;
    public Material fieldMaterial;
    public Material auroraMaterial;

    [Header("Magnetic Shield Specs")]
    public int numberOfLines = 36;
    public int pointsPerLine = 80;
    public float baseRadius = 4.5f;

    [Header("Live Telemetry")]
    [Range(0f, 10f)] 
    public float solarWindPressure = 0f;
    
    [HideInInspector] public bool isReconnecting = false;

    private List<LineRenderer> fieldLines = new List<LineRenderer>();
    [Header("Flashy Neon Auroras")]
    private GameObject northGlowDisc;
    private GameObject southGlowDisc;
    private Light northGlowLight;
    private Light southGlowLight;
    private Vector3[][] baseDipolePoints;
    
    public enum MagState { Calm, Breaking, Reconnecting, Regaining }
    [Header("Animation State")]
    public MagState currentState = MagState.Calm;
    private float stateTimer = 0f;
    private float regainDuration = 6.0f; // Extremely slow, beautiful recovery
    private float pressureAtRegainStart = 2f;

    void Awake()
    {
        // Clear any old generated field lines to prevent duplicates
        for (int i = this.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = this.transform.GetChild(i);
            if (child.name.StartsWith("FieldLine_") || child.name.StartsWith("Aurora_"))
            {
                DestroyImmediate(child.gameObject);
            }
        }
    }
    
    void Start()
    {
        InitializeFieldLines();
        InitializeAuroras();
        Light illumination = gameObject.AddComponent<Light>();
        illumination.type = LightType.Point;
        illumination.range = baseRadius * 15f;
        illumination.intensity = 2.5f; 
        illumination.color = Color.white;
    }

    void InitializeFieldLines()
    {
        baseDipolePoints = new Vector3[numberOfLines][];

        for (int i = 0; i < numberOfLines; i++)
        {
            GameObject lineObj = new GameObject($"FieldLine_{i}");
            lineObj.transform.SetParent(this.transform);
            lineObj.transform.localPosition = Vector3.zero;
            
            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.material = fieldMaterial;
            lr.positionCount = pointsPerLine;
            lr.useWorldSpace = true; 
            
            // Set line thickness to ensure they are visible
            lr.startWidth = 0.2f;
            lr.endWidth = 0.2f;
            
            fieldLines.Add(lr);
            baseDipolePoints[i] = new Vector3[pointsPerLine];

            float longitudeAngle = (i / (float)numberOfLines) * Mathf.PI * 2f;

            for (int p = 0; p < pointsPerLine; p++)
            {
                float t = p / (float)(pointsPerLine - 1);
                float theta = Mathf.Lerp(0.08f, Mathf.PI - 0.08f, t); 

                float r = baseRadius * Mathf.Pow(Mathf.Sin(theta), 2);

                float x = r * Mathf.Sin(theta) * Mathf.Cos(longitudeAngle);
                float z = r * Mathf.Sin(theta) * Mathf.Sin(longitudeAngle);
                float y = r * Mathf.Cos(theta);

                baseDipolePoints[i][p] = new Vector3(x, y, z);
            }
        }
    }

    void InitializeAuroras()
    {
        northGlowDisc = CreateGlowDisc("Aurora_NorthGlow", 1.0f);
        southGlowDisc = CreateGlowDisc("Aurora_SouthGlow", -1.0f);
        
        northGlowLight = northGlowDisc.AddComponent<Light>();
        northGlowLight.type = LightType.Point;
        northGlowLight.range = 10f;
        northGlowLight.color = new Color(0f, 1f, 0.2f);
        northGlowLight.intensity = 0f;

        southGlowLight = southGlowDisc.AddComponent<Light>();
        southGlowLight.type = LightType.Point;
        southGlowLight.range = 10f;
        southGlowLight.color = new Color(0f, 1f, 0.2f);
        southGlowLight.intensity = 0f;
    }

    GameObject CreateGlowDisc(string name, float yDir)
    {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        disc.name = name;
        disc.transform.SetParent(this.transform);
        
        // Destroy the collider so it doesn't mess with physics
        Destroy(disc.GetComponent<Collider>());

        // Position it strictly at the magnetic pole (Earth radius is 0.5 for scale 1)
        float poleY = 0.55f * yDir;
        disc.transform.localPosition = new Vector3(0, poleY, 0);

        // Squash it into a thin disc, smaller than the equator
        disc.transform.localScale = new Vector3(0.8f, 0.05f, 0.8f);

        MeshRenderer mr = disc.GetComponent<MeshRenderer>();
        mr.material = auroraMaterial;
        
        SetMaterialColor(mr.material, Color.black); // Start invisible
        return disc;
    }

    void SetMaterialColor(Material mat, Color c)
    {
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", c);
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c);
    }

    void Update()
    {
        if (sun == null) return;
        Vector3 windDirection = (this.transform.position - sun.position).normalized;
        
        // --- 5-STEP STATE MACHINE ---
        switch (currentState)
        {
            case MagState.Calm:
                if (solarWindPressure > 5f) 
                { 
                    currentState = MagState.Breaking; 
                    stateTimer = 0f; 
                }
                break;
            case MagState.Breaking:
                stateTimer += Time.deltaTime;
                // Transition after 1.5s of violent breaking
                if (stateTimer > 1.5f) 
                { 
                    currentState = MagState.Reconnecting; 
                    stateTimer = 0f; 
                }
                break;
            case MagState.Reconnecting:
                // Wait for CME pressure to pass
                if (solarWindPressure < 2f) 
                { 
                    pressureAtRegainStart = solarWindPressure;
                    currentState = MagState.Regaining; 
                    stateTimer = 0f; 
                }
                break;
            case MagState.Regaining:
                // If the user fires another flare before recovery is finished, immediately break again!
                if (solarWindPressure > 5f)
                {
                    currentState = MagState.Breaking;
                    stateTimer = 0f;
                    break;
                }
                
                stateTimer += Time.deltaTime;
                if (stateTimer >= regainDuration) 
                { 
                    currentState = MagState.Calm; 
                    stateTimer = 0f; 
                }
                break;
        }

        // Backward compatibility for external scripts reading this
        isReconnecting = (currentState == MagState.Breaking || currentState == MagState.Reconnecting);

        UpdateFieldLines(windDirection);
        UpdateAuroras();
    }

    public void ForceRegain()
    {
        if (currentState != MagState.Regaining && currentState != MagState.Calm)
        {
            pressureAtRegainStart = solarWindPressure;
            solarWindPressure = 0f; 
            currentState = MagState.Regaining;
            stateTimer = 0f;
        }
    }

    void UpdateFieldLines(Vector3 windDir)
    {
        if (fieldLines == null || baseDipolePoints == null || fieldLines.Count == 0) return;

        // Always Bright Pink
        Color targetColor = new Color(1f, 0.1f, 0.9f, 0.8f);
        
        // Decouple visuals from physics to force the slow regain
        float simulatedPressure = solarWindPressure;
        float regainProgress = 0f;

        if (currentState == MagState.Regaining)
        {
            regainProgress = Mathf.Clamp01(stateTimer / regainDuration);
            // Ease out cubic for a beautiful slow finish
            float easeProgress = 1f - Mathf.Pow(1f - regainProgress, 3f);
            simulatedPressure = Mathf.Lerp(pressureAtRegainStart, 0f, easeProgress);
        }

        float normalizedPressure = Mathf.Clamp01(simulatedPressure / 10f); 

        for (int i = 0; i < fieldLines.Count; i++)
        {
            Vector3 midPointLocal = baseDipolePoints[i][pointsPerLine / 2];
            Vector3 midPointWorld = this.transform.TransformPoint(midPointLocal);
            Vector3 dirFromEarth = (midPointWorld - this.transform.position).normalized;
            float lineFacing = Vector3.Dot(dirFromEarth, windDir);

            for (int p = 0; p < pointsPerLine; p++)
            {
                Vector3 calmPos = this.transform.TransformPoint(baseDipolePoints[i][p]);
                Vector3 worldPos = calmPos;
                Vector3 pointDir = (calmPos - this.transform.position).normalized;
                float facingWind = Vector3.Dot(pointDir, -windDir);

                if (lineFacing > 0.1f)
                {
                    // TAIL LINES: Sweep down and pinch to X-point cleanly
                    worldPos += windDir * (simulatedPressure * Mathf.Abs(facingWind) * 2f);
                    
                    float tailDist = Vector3.Dot(worldPos - this.transform.position, windDir);
                    Vector3 centerAxis = this.transform.position + windDir * tailDist;
                    
                    float maxDist = Mathf.Max(10f + (simulatedPressure * 2f), 1f);
                    float normalizedDist = Mathf.Clamp01(tailDist / maxDist);
                    
                    float taperFactor = Mathf.Pow(normalizedDist, 1.5f);
                    worldPos = Vector3.Lerp(worldPos, centerAxis, taperFactor * normalizedPressure * 0.95f);
                }
                else
                {
                    if (facingWind > 0)
                    {
                        worldPos -= (calmPos - this.transform.position) * (simulatedPressure * facingWind * 0.015f);
                    }
                }
                fieldLines[i].SetPosition(p, worldPos);
            }

            Gradient calmGrad = new Gradient();
            calmGrad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(targetColor, 0f), new GradientColorKey(targetColor, 1f) },
                new GradientAlphaKey[] { 
                    new GradientAlphaKey(0f, 0.0f), 
                    new GradientAlphaKey(1f, 0.1f), 
                    new GradientAlphaKey(1f, 0.9f), 
                    new GradientAlphaKey(0f, 1.0f) 
                }
            );
            fieldLines[i].colorGradient = calmGrad;
        }
    }

    void UpdateAuroras()
    {
        if (northGlowDisc == null || southGlowDisc == null) return;
        
        // Only light up strictly at the regaining time!
        if (currentState == MagState.Regaining)
        {
            // Fade out smoothly over the regain duration
            float intensityMultiplier = 1f - (stateTimer / regainDuration);
            
            // Subtle, less intense pulse
            float pulse = 0.9f + Mathf.Sin(Time.time * 8f) * 0.1f;
            float finalIntensity = intensityMultiplier * pulse;
            
            // Keep scale small and strict on the poles
            float discScale = 0.8f + (finalIntensity * 0.15f);
            northGlowDisc.transform.localScale = new Vector3(discScale, 0.05f, discScale);
            southGlowDisc.transform.localScale = new Vector3(discScale, 0.05f, discScale);

            // Flashy but less intense neon green color
            Color neonGreen = new Color(0f, 1f, 0.2f, 1f) * finalIntensity * 1.5f; 
            SetMaterialColor(northGlowDisc.GetComponent<MeshRenderer>().material, neonGreen);
            SetMaterialColor(southGlowDisc.GetComponent<MeshRenderer>().material, neonGreen);

            northGlowLight.intensity = 5f * finalIntensity;
            southGlowLight.intensity = 5f * finalIntensity;
        }
        else
        {
            SetMaterialColor(northGlowDisc.GetComponent<MeshRenderer>().material, Color.black);
            SetMaterialColor(southGlowDisc.GetComponent<MeshRenderer>().material, Color.black);
            northGlowLight.intensity = 0f;
            southGlowLight.intensity = 0f;
        }
    }
}