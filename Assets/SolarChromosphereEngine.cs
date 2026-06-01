using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class SolarChromosphereEngine : MonoBehaviour
{
    [Header("Surface Fire Physics")]
    public int maxFireParticles = 60000;
    public float sunRadius = 10f;
    public float fireHeight = 1.5f; 
    
    private ParticleSystem surfaceSystem;
    private ParticleSystem.Particle[] fireCloud;

    void Start()
    {
        // Programmatically initialize a massive, short-lived particle grid
        surfaceSystem = GetComponent<ParticleSystem>();
        var main = surfaceSystem.main;
        main.maxParticles = maxFireParticles;
        main.startLifetime = 0.4f; // Extremely short life, mimicking violent boiling
        main.startSpeed = 0f;
        main.startSize = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        
        var emission = surfaceSystem.emission;
        emission.rateOverTime = maxFireParticles / 0.4f; // Saturated emission

        var shape = surfaceSystem.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = sunRadius;

        fireCloud = new ParticleSystem.Particle[maxFireParticles];
    }

    void LateUpdate()
    {
        int alive = surfaceSystem.GetParticles(fireCloud);
        float time = Time.time;

        // Iterate through all 60,000 particles every frame to calculate vector math
        for (int i = 0; i < alive; i++)
        {
            Vector3 pos = fireCloud[i].position - transform.position;
            Vector3 normal = pos.normalized;
            
            // 1. Calculate high-frequency spatial noise to simulate thermodynamic boiling
            float boilX = Mathf.PerlinNoise(pos.y * 8f, time * 15f) - 0.5f;
            float boilY = Mathf.PerlinNoise(pos.z * 8f, time * 15f) - 0.5f;
            float boilZ = Mathf.PerlinNoise(pos.x * 8f, time * 15f) - 0.5f;
            
            Vector3 turbulence = new Vector3(boilX, boilY, boilZ) * 3f;
            
            // 2. Vector addition: Fire shoots straight up (normal vector) but is twisted by turbulence
            Vector3 jetVelocity = (normal * fireHeight * 10f) + turbulence;
            
            fireCloud[i].velocity = jetVelocity;

            // 3. Mathematical Color Gradients based on Particle Lifecycle (Thermodynamics)
            float lifeRatio = fireCloud[i].remainingLifetime / fireCloud[i].startLifetime;
                        // --- New, Deeper Colors (Less Blinding) ---
            Color coreHeat = new Color(1f, 0.8f, 0.2f, 1f);   // Rich, deep golden-yellow
            Color midFire = new Color(1f, 0.4f, 0f, 0.7f);    // Deep orange plasma
            Color fadeTip = new Color(0.8f, 0.1f, 0f, 0f);   // Subdued red fading into black
            // Interpolate colors dynamically
            if (lifeRatio > 0.5f)
                fireCloud[i].startColor = Color.Lerp(midFire, coreHeat, (lifeRatio - 0.5f) * 2f);
            else
                fireCloud[i].startColor = Color.Lerp(fadeTip, midFire, lifeRatio * 2f);
        }

        // Push the calculated array back to the GPU
        surfaceSystem.SetParticles(fireCloud, alive);
    }
}