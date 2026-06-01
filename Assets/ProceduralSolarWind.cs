using UnityEngine;

// This forces Unity to add the exact physics components you need automatically
[RequireComponent(typeof(SphereCollider))]
[RequireComponent(typeof(Rigidbody))]
public class ProceduralSolarWind : MonoBehaviour
{
    [Header("Flight Settings")]
    public Transform earth;
    public float speed = 8f;
    public float deflectionRadius = 6.5f; // Must be larger than Earth's L_Shell

    [Header("Wind Lines")]
    public int lineCount = 20;
    public int lengthPerLine = 40;
    public Material yellowGlowMaterial; // Assign your yellow material here

    private LineRenderer[] windLines;
    private Vector3[] offsets;

    void Awake()
    {
        // 1. HARDCODE THE PHYSICS & TAGS SO IT NEVER FAILS
        gameObject.tag = "SolarFlare";
        
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = false; 
        
        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = false;
        col.radius = 1.5f; // The physical hit-box of the flare head
    }

    void Start()
    {
        // 2. PROCEDURALLY GENERATE THE SOLAR WIND LINES
        windLines = new LineRenderer[lineCount];
        offsets = new Vector3[lineCount];

        for (int i = 0; i < lineCount; i++)
        {
            GameObject lineObj = new GameObject($"WindLine_{i}");
            lineObj.transform.SetParent(this.transform);
            
            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.material = yellowGlowMaterial;
            lr.useWorldSpace = true;
            lr.positionCount = lengthPerLine;
            lr.startWidth = 0.08f;
            lr.endWidth = 0.08f;

            // Force the tail to fade to invisible (No recombination)
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.8f, 0.2f), 0f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) }
            );
            lr.colorGradient = grad;

            windLines[i] = lr;
            
            // Scatter the lines in a grid around the center of the flare
            offsets[i] = new Vector3(0, Random.Range(-5f, 5f), Random.Range(-5f, 5f));
        }
    }

    void Update()
    {
        if (earth == null) return;

        // Fly the object towards Earth
        Vector3 dirToEarth = (earth.position - transform.position).normalized;
        transform.position += dirToEarth * speed * Time.deltaTime;

        // Calculate line bending
        UpdateWindLines(dirToEarth);
    }

    void UpdateWindLines(Vector3 flightDirection)
    {
        for (int i = 0; i < lineCount; i++)
        {
            for (int p = 0; p < lengthPerLine; p++)
            {
                // Draw the line backward from the flare head
                Vector3 basePos = transform.position + offsets[i] - (flightDirection * p * 0.4f);
                
                // --- THE DEFLECTION MATH ---
                float distToEarth = Vector3.Distance(basePos, earth.position);
                
                if (distToEarth < deflectionRadius)
                {
                    // If the line enters the radius, push its vertices outward radially from Earth
                    Vector3 pushOutDir = (basePos - earth.position).normalized;
                    
                    // The closer it gets, the harder it is pushed away
                    float pushForce = (deflectionRadius - distToEarth) / deflectionRadius; 
                    basePos += pushOutDir * (pushForce * 3.5f);
                }

                windLines[i].SetPosition(p, basePos);
            }
        }
    }
}