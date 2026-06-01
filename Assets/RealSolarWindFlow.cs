using UnityEngine;

public class RealSolarWindFlow : MonoBehaviour
{
    [Header("Targets")]
    public Transform sun;
    public Transform earth;

    [Header("Fluid Settings")]
    public int lineCount = 9;         // Number of wind streams
    public int pointsPerLine = 150;   // Length of the stream
    public float stepSize = 0.5f;     // Space between points (keeps texture speed normal)
    public float bowShockRadius = 6f; // Size of the invisible shield

    [Header("Visuals")]
    public Material lineMaterial;
    public float lineWidth = 1.5f;

    private LineRenderer[] lines;
    private Vector3[][] points;

    void Start()
    {
        lines = new LineRenderer[lineCount];
        points = new Vector3[lineCount][];

        for (int i = 0; i < lineCount; i++)
        {
            GameObject obj = new GameObject("Streamline_" + i);
            obj.transform.SetParent(this.transform);
            
            LineRenderer lr = obj.AddComponent<LineRenderer>();
            lr.positionCount = pointsPerLine;
            lr.material = lineMaterial;
            lr.useWorldSpace = true;
            lr.startWidth = lineWidth;
            lr.endWidth = lineWidth;
            lr.numCornerVertices = 5;
            
            // Tapered ends so they fade beautifully into space
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.5f, 0f), 0f), new GradientColorKey(Color.yellow, 0.5f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) }
            );
            lr.colorGradient = g;
            
            lines[i] = lr;
            points[i] = new Vector3[pointsPerLine];
        }
    }

    void Update()
    {
        if (sun == null || earth == null) return;

        // Calculate the direction of the solar wind
        Vector3 windDir = (earth.position - sun.position).normalized;
        Vector3 upDir = Vector3.up;

        for (int i = 0; i < lineCount; i++)
        {
            // Spread the lines out vertically from the Sun
            float spread = (i - (lineCount - 1) / 2f) * 1.5f;
            Vector3 startPos = sun.position + (upDir * spread);

            for (int p = 0; p < pointsPerLine; p++)
            {
                // 1. The natural straight path of the wind into deep space
                Vector3 currentPos = startPos + (windDir * p * stepSize);

                Vector3 earthToPos = currentPos - earth.position;
                float zDist = Vector3.Dot(earthToPos, windDir); // Z-axis relative to Earth
                
                // 2. THE REACH: The lines gently pull inward to "cover" the Earth
                float distToEarth = earthToPos.magnitude;
                if (zDist < 0 && distToEarth < bowShockRadius * 3f)
                {
                    float pullForce = Mathf.Pow(1f - (distToEarth / (bowShockRadius * 3f)), 2);
                    currentPos -= earthToPos.normalized * (pullForce * 4f);
                    
                    // Recalculate after the pull
                    earthToPos = currentPos - earth.position;
                    zDist = Vector3.Dot(earthToPos, windDir);
                }

                // 3. THE SHIELD: Perfectly continuous teardrop shape
                Vector3 radialVec = earthToPos - (windDir * zDist); // Distance from center axis
                float rDist = radialVec.magnitude;

                float dynamicRadius = bowShockRadius;

                if (zDist < 0)
                {
                    // Front of Earth: Perfect spherical boundary
                    if (zDist > -bowShockRadius)
                    {
                        dynamicRadius = Mathf.Sqrt((bowShockRadius * bowShockRadius) - (zDist * zDist));
                    }
                    else dynamicRadius = 0f; 
                }
                else
                {
                    // Back of Earth: Wake narrows smoothly into deep space
                    dynamicRadius = Mathf.Max(0f, bowShockRadius - (zDist * 0.15f));
                }

                // 4. APPLY REPULSION: Glide along the surface, no zig-zags
                if (rDist < dynamicRadius && dynamicRadius > 0.01f)
                {
                    Vector3 pushOut = radialVec.normalized;
                    if (rDist < 0.001f) pushOut = upDir; // Prevent dead-center glitch
                    
                    currentPos = earth.position + (windDir * zDist) + (pushOut * dynamicRadius);
                }

                points[i][p] = currentPos;
            }
            
            lines[i].SetPositions(points[i]);
        }
    }
}