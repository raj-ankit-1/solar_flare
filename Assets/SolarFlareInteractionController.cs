using UnityEngine;
using System.Collections;

public class SolarFlareInteractionController : MonoBehaviour 
{
    public CME_MagneticLoops loops;
    public AdvancedMagnetosphere shield;
    public ParticleSystem reconnectionFlash;
    public ParticleSystem auroraParticles;

    public void StartInteraction() => StartCoroutine(NASASequence());

    IEnumerator NASASequence() {
        // PHASE 1: Compression
        float t = 0;
        while (t < 1f) {
            t += Time.deltaTime * 0.5f;
            shield.solarWindPressure = Mathf.Lerp(0, 10, t);
            yield return null;
        }

        // PHASE 2: Dayside Reconnection
        reconnectionFlash.transform.position = shield.transform.position + Vector3.forward * 5f;
        reconnectionFlash.Play();
        
        // PHASE 3 & 4: Tail Stretch & Snap
        shield.isReconnecting = true; // Triggers the Orange Tail & Aurora
        yield return new WaitForSeconds(2f);
        
        // PHASE 5: Recovery
        shield.isReconnecting = false;
        t = 1f;
        while (t > 0f) {
            t -= Time.deltaTime;
            shield.solarWindPressure = Mathf.Lerp(0, 10, t);
            yield return null;
        }
    }
}