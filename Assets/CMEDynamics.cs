using UnityEngine;
using System.Collections;

public class CMEDynamics : MonoBehaviour
{
    public Transform sun;
    public Transform earth;
    [Header("VR Narration Director")]
    public AudioClip narrationClip;
    private AudioSource runtimeAudioSource;
    [Tooltip("Time in seconds to wait after audio starts before firing the flare")]
    public float flareTriggerTime = 25.5f; 
    private bool isNarrating = false;

    [Header("Components")]
    public CME_MagneticLoops loopEngine;
    public AdvancedMagnetosphere magnetosphere;
    public float maxPressure = 9.5f;
    
    [Header("Impact Timing")]
    [Tooltip("Tweak this number in the Inspector to perfectly sync the shield distortion!")]
    public float impactTimingDistance = 16f; 
    
    [Header("Anchors")]
    public Transform topSunspot;
    public Transform bottomSunspot;

    [Header("Wave Physics")]
    public float travelSpeed = 13.5f; 
    public float initialAnchorSpread = 3f;   
    public float finalAnchorSpread = 75f;    

    private bool isErupting = false;
    private Vector3 targetDirection;
    private Vector3 currentApex;
    private Vector3 eruptionCenter;

    void Start()
    {
#if UNITY_EDITOR
        // Auto-assign the audio clip so you don't have to drag and drop it!
        if (narrationClip == null)
        {
            narrationClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/CMENarration.wav");
        }
#endif
        // Auto-position Earth to Z=60 to guarantee perfect cinematic timing
        if (earth != null)
        {
            earth.position = new Vector3(earth.position.x, earth.position.y, 60f);
        }

        ResetAnchors();
    }

    void Update()
    {
        if (isErupting || isNarrating) return;

        // Manual trigger: 'F' key on keyboard, or VR Primary Trigger (Fire1)
        if (Input.GetKeyDown(KeyCode.F) || Input.GetButtonDown("Fire1"))
        {
            StartCoroutine(EruptFlare());
        }
        // Cinematic Audio trigger: 'C' key on keyboard, or VR Secondary Button (Fire2)
        else if (Input.GetKeyDown(KeyCode.C) || Input.GetButtonDown("Fire2"))
        {
            StartCoroutine(RunNarratedSimulation());
        }
    }

    IEnumerator RunNarratedSimulation()
    {
        isNarrating = true;
        
        if (narrationClip != null)
        {
            if (runtimeAudioSource == null)
            {
                // Attach audio directly to the AudioListener's GameObject (the VR camera)
                // so the audio output is guaranteed to route through the headset.
                AudioListener listener = FindFirstObjectByType<AudioListener>();
                GameObject audioTarget = (listener != null) ? listener.gameObject : gameObject;

                runtimeAudioSource = audioTarget.AddComponent<AudioSource>();
                runtimeAudioSource.clip = narrationClip;
                runtimeAudioSource.playOnAwake = false;

                // Force fully non-spatialized 2D playback (narrator voiceover)
                runtimeAudioSource.spatialBlend = 0f;
                runtimeAudioSource.spatialize = false;
                runtimeAudioSource.spread = 0f;
                runtimeAudioSource.minDistance = 0f;
                runtimeAudioSource.maxDistance = 0f;
                runtimeAudioSource.rolloffMode = AudioRolloffMode.Linear;

                // Bypass any effect chains that could mute/reroute the audio
                runtimeAudioSource.bypassEffects = true;
                runtimeAudioSource.bypassListenerEffects = true;
                runtimeAudioSource.bypassReverbZones = true;

                runtimeAudioSource.volume = 1f;
                runtimeAudioSource.priority = 0; // Highest priority — never culled
            }
            runtimeAudioSource.Play();
        }

        // Cinematic Sync: Wait exactly for the word "Fire" (25.5s)
        yield return new WaitUntil(() => runtimeAudioSource != null && runtimeAudioSource.time >= 25.5f);

        // Execute the perfectly timed cinematic sequence
        yield return StartCoroutine(EruptFlareCinematic());

        isNarrating = false;
    }

    IEnumerator EruptFlareCinematic()
    {
        isErupting = true;
        
        // --- PHASE 1: ERUPTION (Triggered exactly on "Fire") ---
        float eruptionTime = 1.0f;
        float t = 0;
        Vector3 initialApex = currentApex;
        Vector3 targetEruptionApex = currentApex + (targetDirection * 15f);

        while (t < eruptionTime)
        {
            t += Time.deltaTime;
            float smoothT = Mathf.SmoothStep(0, 1, t / eruptionTime);
            currentApex = Vector3.Lerp(initialApex, targetEruptionApex, smoothT);
            loopEngine.apexPosition = currentApex;
            yield return null;
        }

        // --- PHASE 2: TRAVEL ---
        // Mathematically calculated speed to hit Earth at exactly 31.2s (word "impact")
        float cinematicSpeed = 12.7f;
        float startingDistanceToEarth = Vector3.Distance(currentApex, earth.position);

        while (runtimeAudioSource != null && runtimeAudioSource.time < 31.2f)
        {
            Vector3 forwardMovement = targetDirection * cinematicSpeed * Time.deltaTime;
            currentApex += forwardMovement;
            eruptionCenter += forwardMovement; 
            
            float currentDistanceToEarth = Vector3.Distance(currentApex, earth.position);
            float journeyFraction = 1f - (currentDistanceToEarth / startingDistanceToEarth);
            journeyFraction = Mathf.Clamp01(journeyFraction);
            float easeFraction = Mathf.Pow(journeyFraction, 4f);
            
            float currentSpread = Mathf.Lerp(initialAnchorSpread, finalAnchorSpread, easeFraction);
            topSunspot.position = eruptionCenter + new Vector3(0, currentSpread, 0);
            bottomSunspot.position = eruptionCenter + new Vector3(0, -currentSpread, 0);

            loopEngine.apexPosition = currentApex;
            yield return null;
        }

        // --- PHASE 3: IMPACT & RECONNECTION (31.2s to 46.2s) ---
        // Spikes pressure immediately to trigger the "Breaking" and "Reconnecting" states
        while (runtimeAudioSource != null && runtimeAudioSource.time >= 31.2f && runtimeAudioSource.time < 46.2f)
        {
            if (magnetosphere != null)
            {
                magnetosphere.solarWindPressure = Mathf.MoveTowards(magnetosphere.solarWindPressure, 9.5f, Time.deltaTime * 15f);
            }
            yield return null;
        }

        // --- PHASE 4: AURORAS (46.2s onwards) ---
        // Force the magnetosphere into "Regaining" state so the auroras ignite exactly on the word "auroras"
        // This method also locks the high pressure and smoothly interpolates it down to 0 for a perfectly smooth visual recovery.
        if (magnetosphere != null)
        {
            magnetosphere.ForceRegain();
        }

        while (runtimeAudioSource != null && runtimeAudioSource.isPlaying)
        {
            yield return null;
        }

        if (magnetosphere != null) magnetosphere.solarWindPressure = 0f;
        ResetAnchors();
        isErupting = false;
    }

    void ResetAnchors()
    {
        targetDirection = (earth.position - sun.position).normalized;
        eruptionCenter = sun.position + (targetDirection * 6.5f); 
        
        topSunspot.position = eruptionCenter + new Vector3(0, initialAnchorSpread, 0);
        bottomSunspot.position = eruptionCenter + new Vector3(0, -initialAnchorSpread, 0);
        
        currentApex = eruptionCenter + (targetDirection * 2f);
        loopEngine.apexPosition = currentApex;
        
        loopEngine.gameObject.SetActive(true);
    }

    IEnumerator EruptFlare()
    {
        isErupting = true;
        
        // --- PHASE 1: ERUPTION ---
        float eruptionTime = 1.0f;
        float t = 0;
        Vector3 initialApex = currentApex;
        Vector3 targetEruptionApex = currentApex + (targetDirection * 15f);

        while (t < eruptionTime)
        {
            t += Time.deltaTime;
            float smoothT = Mathf.SmoothStep(0, 1, t / eruptionTime);
            currentApex = Vector3.Lerp(initialApex, targetEruptionApex, smoothT);
            loopEngine.apexPosition = currentApex;
            yield return null;
        }

        // --- PHASE 2: TRAVEL (Exponential Easing for perfect scaling) ---
        float startingDistanceToEarth = Vector3.Distance(currentApex, earth.position);
        
        while (Vector3.Distance(currentApex, earth.position) > 2f && Vector3.Dot(targetDirection, earth.position - currentApex) > 0)
        {
            Vector3 forwardMovement = targetDirection * travelSpeed * Time.deltaTime;
            currentApex += forwardMovement;
            eruptionCenter += forwardMovement; 
            
            float currentDistanceToEarth = Vector3.Distance(currentApex, earth.position);
            float journeyFraction = 1f - (currentDistanceToEarth / startingDistanceToEarth);
            journeyFraction = Mathf.Clamp01(journeyFraction);

            float easeFraction = Mathf.Pow(journeyFraction, 4f);
            
            float currentSpread = Mathf.Lerp(initialAnchorSpread, finalAnchorSpread, easeFraction);
            topSunspot.position = eruptionCenter + new Vector3(0, currentSpread, 0);
            bottomSunspot.position = eruptionCenter + new Vector3(0, -currentSpread, 0);

            loopEngine.apexPosition = currentApex;

            // Trigger the shield using the tunable distance slider
            if (currentDistanceToEarth < impactTimingDistance && magnetosphere != null)
            {
                magnetosphere.solarWindPressure = Mathf.MoveTowards(magnetosphere.solarWindPressure, maxPressure, Time.deltaTime * 15f);
            }

            yield return null;
        }
        
        // --- PHASE 3: COOLDOWN ---
        float cooldown = 0;
        while (cooldown < 4f)
        {
            cooldown += Time.deltaTime;
            Vector3 forwardMovement = targetDirection * travelSpeed * Time.deltaTime;
            currentApex += forwardMovement;
            eruptionCenter += forwardMovement;
            
            topSunspot.position = eruptionCenter + new Vector3(0, finalAnchorSpread, 0);
            bottomSunspot.position = eruptionCenter + new Vector3(0, -finalAnchorSpread, 0);
            loopEngine.apexPosition = currentApex;

            if (magnetosphere != null)
            {
                magnetosphere.solarWindPressure = Mathf.MoveTowards(magnetosphere.solarWindPressure, 0f, Time.deltaTime * 3f);
            }
            yield return null;
        }
        
        if (magnetosphere != null) magnetosphere.solarWindPressure = 0f;
        ResetAnchors();
        isErupting = false;
    }
}
