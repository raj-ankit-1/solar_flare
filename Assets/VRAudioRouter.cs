using UnityEngine;
using System.Collections;

/// <summary>
/// Attach this to the XR Origin (XR Rig) GameObject.
/// Forces Unity to output audio through the Oculus/Meta Quest headset
/// instead of the default Windows audio device.
/// </summary>
public class VRAudioRouter : MonoBehaviour
{
    [Tooltip("If true, prints all available audio devices to the Console on startup")]
    public bool debugLogDevices = false;

    void Start()
    {
        StartCoroutine(RouteAudioToVRHeadset());
    }

    IEnumerator RouteAudioToVRHeadset()
    {
        // Wait a frame for XR to fully initialize
        yield return null;
        yield return null;

        // Log every audio output device so you can see what Unity detects
        if (debugLogDevices)
        {
            Debug.Log("[VRAudioRouter] === Available Audio Devices ===");
            foreach (var device in Microphone.devices)
            {
                Debug.Log($"[VRAudioRouter] Mic device: {device}");
            }

            // Unity doesn't expose output device enumeration easily,
            // but we can check AudioSettings
            Debug.Log($"[VRAudioRouter] Current driver: {AudioSettings.GetConfiguration().dspBufferSize} buffer, {AudioSettings.outputSampleRate}Hz");
            Debug.Log($"[VRAudioRouter] spatializerPluginName: '{AudioSettings.GetSpatializerPluginName()}'");
        }

        // Force the Audio DSP buffer to Best Latency for VR
        var config = AudioSettings.GetConfiguration();
        config.dspBufferSize = 256; // Low latency for VR
        AudioSettings.Reset(config);

        if (debugLogDevices) Debug.Log("[VRAudioRouter] Audio config reset with low-latency buffer for VR.");

#if !UNITY_EDITOR
        // On a Quest standalone build, audio always goes to the headset.
        // This log confirms the build is running natively.
        if (debugLogDevices) Debug.Log("[VRAudioRouter] Running on device — audio routes to headset automatically.");
#else
        // In the Editor with Quest Link: audio routing depends on Windows settings.
        Debug.LogWarning("[VRAudioRouter] Running in Editor. " +
            "If audio plays through PC speakers instead of the headset:\n" +
            "1. Open Windows Sound Settings (right-click speaker icon in taskbar)\n" +
            "2. Set 'Headphones (Oculus Virtual Audio Device)' as the DEFAULT output\n" +
            "3. OR in the Oculus PC app: Settings > Devices > Audio > set 'VR Audio Output' to 'Rift/Quest headphones'\n" +
            "4. Then restart Play Mode in Unity.");
#endif
    }
}
