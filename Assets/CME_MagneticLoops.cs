using UnityEngine;
using System.Collections.Generic;

public class CME_MagneticLoops : MonoBehaviour
{
    [Header("Structure")]
    public Transform topSunspot;
    public Transform bottomSunspot;
    public int numberOfLoops = 5; 
    public int pointsPerLoop = 300; 

    [Header("Force Bulge Math")]
    public Transform earth; 
    public float bowShockRadius = 8f;

    [Header("Visuals & Plasma")]
    public Material lineMaterial;
    public float baseLineWidth = 2.0f;

    [Header("Reconnection Physics")]
    [Tooltip("Where the dayside X-point forms, as a multiplier of bowShockRadius from Earth toward the Sun")]
    public float daysideXPointDistance = 1.15f;
    [Tooltip("Where the nightside X-point forms in the magnetotail, as a multiplier of bowShockRadius behind Earth")]
    public float nightsideXPointDistance = 3.5f;
    [Tooltip("How tightly reconnected field lines drape over the poles (0-1)")]
    public float drapingStrength = 0.85f;
    [Tooltip("How far lines stretch into the magnetotail")]
    public float tailStretchFactor = 2.0f;
    [Tooltip("Visual convergence radius around each X-point")]
    public float reconnectionGlowRadius = 2.5f;

    [Header("Magnetosphere Link")]
    [Tooltip("Assign the AdvancedMagnetosphere on Earth to read pressure and trigger reconnection")]
    public AdvancedMagnetosphere magnetosphere;

    [HideInInspector] public Vector3 apexPosition; 

    private List<LineRenderer> loops = new List<LineRenderer>();

    void Start()
    {
        for (int i = 0; i < numberOfLoops; i++)
        {
            GameObject loopObj = new GameObject("MagneticLoop_" + i);
            loopObj.transform.SetParent(this.transform);

            LineRenderer lr = loopObj.AddComponent<LineRenderer>();
            lr.material = lineMaterial;
            lr.positionCount = pointsPerLoop;
            lr.useWorldSpace = true;
            
            // Smooth corners to prevent visual sparking
            lr.numCornerVertices = 8; 
            lr.numCapVertices = 5;
            
            lr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0f), 
                new Keyframe(0.15f, baseLineWidth), 
                new Keyframe(0.85f, baseLineWidth), 
                new Keyframe(1f, 0f)
            );

            SetFreeSpaceGradient(lr);
            loops.Add(lr);
        }
    }

    void Update()
    {
        if (topSunspot != null && bottomSunspot != null)
        {
            UpdateLoops();
        }
    }

    // ========================================================================
    //  CORE UPDATE — Full Dungey Cycle Interaction
    // ========================================================================

    void UpdateLoops()
    {
        // Auto-find earth and magnetosphere if they are missing in the Inspector
        if (earth == null)
        {
            AdvancedMagnetosphere mag = FindFirstObjectByType<AdvancedMagnetosphere>();
            if (mag != null) earth = mag.transform;
        }

        if (magnetosphere == null && earth != null)
        {
            magnetosphere = earth.GetComponent<AdvancedMagnetosphere>();
            if (magnetosphere == null) magnetosphere = FindFirstObjectByType<AdvancedMagnetosphere>();
        }

        Vector3 center = (topSunspot.position + bottomSunspot.position) / 2f;
        Vector3 windDir = Vector3.forward;
        if (earth != null) windDir = (earth.position - center).normalized;

        Vector3 trueControlPoint = (2f * apexPosition) - (0.5f * topSunspot.position) - (0.5f * bottomSunspot.position);

        // Calculate bounding radius for wrapping
        float magRadius = (magnetosphere != null) ? magnetosphere.baseRadius + 0.5f : bowShockRadius;

        bool isReconnecting = false;
        // Auto-trigger magnetosphere pressure when close
        if (earth != null && magnetosphere != null)
        {
            float apexDist = Vector3.Distance(apexPosition, earth.position);
            if (apexDist < 16f)
            {
                magnetosphere.solarWindPressure = Mathf.MoveTowards(magnetosphere.solarWindPressure, 10f, Time.deltaTime * 10f);
                isReconnecting = true; // Triggers Auroras in AdvancedMagnetosphere
            }
            else
            {
                magnetosphere.solarWindPressure = Mathf.MoveTowards(magnetosphere.solarWindPressure, 0f, Time.deltaTime * 2f);
            }
        }

        for (int i = 0; i < loops.Count; i++)
        {
            float layerDistribution = (i + 1f) / loops.Count;
            Vector3 currentLayerControl = Vector3.Lerp(center, trueControlPoint, layerDistribution);

            // Outermost loop wraps largest, inner wraps tighter
            float currentLayerRadius = magRadius + (i * 0.8f);

            List<Vector3> survivingPoints = new List<Vector3>();
            bool loopHitEarth = false;

            for (int p = 0; p < pointsPerLoop; p++)
            {
                float t = p / (float)(pointsPerLoop - 1);
                Vector3 basePoint = CalculateQuadraticBezierPoint(t, topSunspot.position, currentLayerControl, bottomSunspot.position);

                if (earth != null)
                {
                    Vector3 offset = basePoint - earth.position;
                    float dist = offset.magnitude;
                    
                    // The magnetic shield interaction zone
                    float shieldRadius = currentLayerRadius;
                    // Only start bending right as it hits the visible magnetic fields!
                    float interactionRadius = shieldRadius * 1.3f; 

                    // If the line was originally inside the shield, it has impacted Earth!
                    if (dist < shieldRadius * 1.5f) 
                    {
                        loopHitEarth = true;
                    }

                    // --- PERFECT 3D RADIAL REPULSION (Bulge + Drape) ---
                    if (dist < interactionRadius)
                    {
                        if (dist < 0.001f) { offset = Vector3.up * 0.001f; dist = 0.001f; } // Prevent singularity

                        Vector3 pushOutDir = offset.normalized;
                        
                        if (dist < shieldRadius)
                        {
                            // Strictly enforce the boundary so the flare perfectly hugs the visible fields!
                            basePoint = earth.position + pushOutDir * shieldRadius;
                        }
                        else
                        {
                            // Smoothly blend the bow shock bulge over the tiny outer margin
                            float blendT = (interactionRadius - dist) / (interactionRadius - shieldRadius);
                            float smoothT = blendT * blendT * (3f - 2f * blendT); // Fluid ease-in
                            
                            float pushAmount = smoothT * (shieldRadius * 0.2f);
                            basePoint += pushOutDir * pushAmount;
                        }
                        
                        // --- NIGHTSIDE PINCH (Forming the tail) ---
                        Vector3 newOffset = basePoint - earth.position;
                        float zDist = Vector3.Dot(newOffset, windDir);
                        
                        // If it has swept behind the Earth, pinch it to form the tail
                        if (zDist > shieldRadius)
                        {
                            Vector3 axisPoint = earth.position + (windDir * zDist);
                            float pinchFactor = Mathf.Clamp01((zDist - shieldRadius) / (shieldRadius * 4f));
                            
                            // Smoothly drag towards central axis
                            basePoint = Vector3.Lerp(basePoint, axisPoint, pinchFactor * 0.8f);
                            
                            // Absolute boundary enforcement so tail pinch doesn't penetrate the fields
                            Vector3 finalOffset = basePoint - earth.position;
                            if (finalOffset.magnitude < shieldRadius)
                            {
                                basePoint = earth.position + finalOffset.normalized * shieldRadius;
                            }
                        }
                    }
                }
                
                survivingPoints.Add(basePoint);
            }

            loops[i].positionCount = survivingPoints.Count;
            loops[i].SetPositions(survivingPoints.ToArray());

            // --- VISUAL DISAPPEARANCE (Field line breaking & Reconnection) ---
            if (loopHitEarth && isReconnecting)
            {
                Gradient brokenGrad = new Gradient();
                brokenGrad.SetKeys(
                    new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.4f, 0f), 0f), new GradientColorKey(Color.yellow, 0.5f), new GradientColorKey(new Color(1f, 0.4f, 0f), 1f) },
                    new GradientAlphaKey[] { 
                        new GradientAlphaKey(0f, 0f), 
                        new GradientAlphaKey(1f, 0.25f), 
                        new GradientAlphaKey(0f, 0.40f), // Middle disappears to simulate breaking!
                        new GradientAlphaKey(0f, 0.60f), 
                        new GradientAlphaKey(1f, 0.75f), 
                        new GradientAlphaKey(0f, 1f) 
                    }
                );
                loops[i].colorGradient = brokenGrad;
            }
            else
            {
                SetFreeSpaceGradient(loops[i]);
            }
        }
    }
    void SetFreeSpaceGradient(LineRenderer lr)
    {
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(1f, 0.4f, 0f), 0.0f),
                new GradientColorKey(Color.yellow, 0.5f),
                new GradientColorKey(new Color(1f, 0.4f, 0f), 1.0f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.2f),
                new GradientAlphaKey(1.0f, 0.8f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        lr.colorGradient = grad;
    }



    // ========================================================================
    //  MATH
    // ========================================================================

    Vector3 CalculateQuadraticBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        return (uu * p0) + (2f * u * t * p1) + (tt * p2);
    }
}