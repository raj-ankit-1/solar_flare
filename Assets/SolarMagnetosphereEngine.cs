using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class SolarMagnetosphereEngine : MonoBehaviour
{
    [Header("MHD Physics Parameters")]
    public float magneticFieldStrength = 50f;
    public float plasmaVelocity = 5f;
    public float solarRadius = 10f;
    public float turbulenceChaos = 2.5f;
    public int maxPlasmaParticles = 30000;

    private ParticleSystem plasmaSystem;
    private ParticleSystem.Particle[] plasmaCloud;
    private Vector3 magneticDipoleMoment;

    void Start()
    {
        // 1. Initialize the custom particle engine via code
        plasmaSystem = GetComponent<ParticleSystem>();
        var main = plasmaSystem.main;
        main.maxParticles = maxPlasmaParticles;
        main.startLifetime = 10f;
        main.startSpeed = 0f;
        main.startSize = 0.3f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        
        var emission = plasmaSystem.emission;
        emission.rateOverTime = maxPlasmaParticles / 5f; // Continuous chaotic emission

        var shape = plasmaSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = solarRadius;

        plasmaCloud = new ParticleSystem.Particle[maxPlasmaParticles];
        
        // Define the axis of the sun's magnetic poles (tilted slightly)
        magneticDipoleMoment = new Vector3(0.2f, 1f, 0.2f).normalized;
    }

    void LateUpdate()
    {
        // Fetch all living plasma particles this frame
        int aliveParticles = plasmaSystem.GetParticles(plasmaCloud);

        float time = Time.time;

        // Iterate through every single particle and calculate 3D tensor math
        for (int i = 0; i < aliveParticles; i++)
        {
            Vector3 position = plasmaCloud[i].position - transform.position;
            
            // --- 1. Runge-Kutta 4th Order (RK4) Integration for Magnetic Flux ---
            Vector3 k1 = CalculateDipoleVector(position);
            Vector3 k2 = CalculateDipoleVector(position + k1 * 0.5f);
            Vector3 k3 = CalculateDipoleVector(position + k2 * 0.5f);
            Vector3 k4 = CalculateDipoleVector(position + k3);
            
            Vector3 magneticForce = (k1 + 2f * k2 + 2f * k3 + k4) / 6f;

            // --- 2. Fractional Brownian Motion (fBm) for Plasma Chaos ---
            // Creates the boiling, writhing look of intersecting plasma graphs
            float nx = Mathf.PerlinNoise(position.y * 0.1f, time * turbulenceChaos) * 2f - 1f;
            float ny = Mathf.PerlinNoise(position.z * 0.1f, time * turbulenceChaos) * 2f - 1f;
            float nz = Mathf.PerlinNoise(position.x * 0.1f, time * turbulenceChaos) * 2f - 1f;
            Vector3 turbulenceForce = new Vector3(nx, ny, nz) * turbulenceChaos;

            // --- 3. Apply Tensor Velocity ---
            // Plasma is trapped by magnetic lines but struggles against turbulence
            Vector3 finalVelocity = (magneticForce.normalized * magneticFieldStrength) + turbulenceForce;
            
            // Gravity/Escape Velocity check (pulls slow particles back to the crust)
            float distFromCore = position.magnitude;
            if (distFromCore > solarRadius * 3f) 
            {
                finalVelocity -= position.normalized * (distFromCore * 2f); // Snap back
            }

            plasmaCloud[i].velocity = finalVelocity * plasmaVelocity * Time.deltaTime;
            
            // --- 4. Dynamic Color Blending based on Velocity and Heat ---
            float speedRank = plasmaCloud[i].velocity.magnitude;
            Color coreHeat = new Color(1f, 0.9f, 0.2f, 1f);   // Blinding white-yellow
            Color edgeCool = new Color(1f, 0.2f, 0.0f, 0.1f); // Wispy red aura
            plasmaCloud[i].startColor = Color.Lerp(edgeCool, coreHeat, speedRank / (plasmaVelocity * 2f));
        }

        // Push the calculated tensor matrix back to the GPU
        plasmaSystem.SetParticles(plasmaCloud, aliveParticles);
    }

    // Mathematically calculates the magnetic vector at any point in 3D space
    Vector3 CalculateDipoleVector(Vector3 p)
    {
        float r = p.magnitude;
        if (r < 0.1f) return Vector3.zero;

        Vector3 rHat = p.normalized;
        
        // Formula: B = (3 * (m • rHat) * rHat - m) / r^3
        float dotProduct = Vector3.Dot(magneticDipoleMoment, rHat);
        Vector3 bField = (3f * dotProduct * rHat - magneticDipoleMoment) / Mathf.Pow(r, 3);
        
        return bField;
    }
}