# Solar Flare VR Simulator — Project Report

**Project Title:** Solar Dynamics VR Simulator  
**Platform:** Unity 6 (URP 17.3.0) · Meta Quest VR · Windows Standalone  
**Language:** C# · ShaderGraph · HLSL  
**Date:** May 2026

---

## 1. Abstract

This project is a real-time, VR-ready 3D simulation of solar dynamics and Earth's magnetospheric response to a Coronal Mass Ejection (CME). Built entirely in Unity using the Universal Render Pipeline (URP), it procedurally generates all astrophysical phenomena — from solar surface convection to magnetic reconnection and auroral excitation — using mathematically accurate models derived from NASA/SOHO observational data. The simulation features a cinematic narration mode with audio-synchronized event triggering, and supports both desktop and Meta Quest VR hardware via OpenXR and the XR Interaction Toolkit.

---

## 2. Introduction

### 2.1 Problem Statement

Understanding solar-terrestrial interactions — particularly how Coronal Mass Ejections interact with Earth's magnetosphere — is critical to space weather forecasting. Traditional educational materials rely on static 2D diagrams that fail to convey the three-dimensional, dynamic nature of magnetic reconnection, bow shock deflection, and auroral excitation. This project addresses that gap by providing an immersive, scientifically grounded VR experience.

### 2.2 Objectives

1. Simulate realistic solar surface dynamics (convection cells, chromospheric fire, prominences)
2. Model CME eruption, propagation, and expansion through interplanetary space
3. Implement physically accurate magnetospheric response (bow shock, magnetotail, X-point reconnection)
4. Trigger aurora borealis/australis with correct causal timing (post-reconnection)
5. Deliver the experience in VR with synchronized narration and interactive controls

---

## 3. Technology Stack

| Component | Technology | Version |
|---|---|---|
| Game Engine | Unity 6 | URP Template |
| Render Pipeline | Universal Render Pipeline (URP) | 17.3.0 |
| VR SDK | Meta XR SDK (Interaction + Platform) | 85.0.0 |
| XR Framework | XR Interaction Toolkit + OpenXR | 3.3.1 / 1.16.1 |
| XR Management | Unity XR Management | 4.5.4 |
| VFX | Visual Effect Graph | 17.3.0 |
| Shader Authoring | ShaderGraph (RealSunShader.shadergraph) | Built-in |
| Programming Language | C# | .NET Standard |
| Audio Timing Utility | System.Speech.Synthesis (TTS) | .NET Framework |

---

## 4. System Architecture

### 4.1 High-Level Architecture

```
┌─────────────────────────────────────────────────────────┐
│                    UNITY SCENE GRAPH                     │
├──────────────┬──────────────┬───────────────────────────┤
│  SUN SYSTEM  │  CME SYSTEM  │      EARTH SYSTEM         │
│              │              │                           │
│ SolarDynamics│ CMEDynamics  │ AdvancedMagnetosphere     │
│ Engine       │ (Director)   │ (Dipole + State Machine)  │
│              │              │                           │
│ SolarChromo- │ CME_Magnetic │ MagneticFieldInteraction  │
│ sphereEngine │ Loops        │ Controller (Legacy)       │
│              │              │                           │
│ SOHOPromi-   │ CMEBullet    │ EarthRotation             │
│ nenceEngine  │              │                           │
│              │              │                           │
│ Volumetric   │              │ VRAudioRouter             │
│ Prominence   │              │                           │
│ Engine       │              │                           │
│              │              │                           │
│ NASAFlare    │              │                           │
│ Simulator    │              │                           │
│              │              │                           │
│ RealSolar    │              │                           │
│ WindFlow     │              │                           │
│              │              │                           │
│ Procedural   │              │                           │
│ SolarWind    │              │                           │
├──────────────┴──────────────┴───────────────────────────┤
│           XR Origin (Meta Quest / Desktop Sim)          │
└─────────────────────────────────────────────────────────┘
```

### 4.2 Script Inventory (17 C# Scripts)

| # | Script | Lines | Purpose |
|---|--------|-------|---------|
| 1 | `SolarDynamicsEngine.cs` | 380 | Core sun: convection cells + data-driven magnetic flux ropes |
| 2 | `SolarChromosphereEngine.cs` | 74 | 60,000-particle chromospheric fire layer |
| 3 | `SOHOProminenceEngine.cs` | 175 | SOHO/STEREO data-driven prominence eruption |
| 4 | `VolumetricProminenceEngine.cs` | 120 | 15,000-particle volumetric prominence with MHD physics |
| 5 | `NASAFlareSimulator.cs` | 126 | JSON-driven coronal loop generation with turbulence |
| 6 | `SolarMagnetosphereEngine.cs` | 106 | RK4-integrated solar magnetic dipole with fBm turbulence |
| 7 | `RealSolarWindFlow.cs` | 123 | Teardrop-shaped bow shock streamlines |
| 8 | `ProceduralSolarWind.cs` | 106 | Physics-based solar wind with radial deflection |
| 9 | `CMEDynamics.cs` | 277 | Master cinematic director: eruption → travel → impact → aurora |
| 10 | `CME_MagneticLoops.cs` | 314 | Bézier flux ropes with full Dungey cycle interaction |
| 11 | `CMEBullet.cs` | 64 | Simple CME projectile for quick-fire mode |
| 12 | `SolarFlareLauncher.cs` | 27 | Keyboard launcher for CME bullets (keys 1-2-3) |
| 13 | `AdvancedMagnetosphere.cs` | 330 | Earth's dipole field with 5-state reconnection machine |
| 14 | `MagneticFieldInteractionController.cs` | 276 | Legacy 6-phase Dungey cycle controller |
| 15 | `SolarFlareInteractionController.cs` | 39 | Simplified interaction sequence controller |
| 16 | `EarthRotation.cs` | 15 | Frame-rate-independent planetary rotation |
| 17 | `VRAudioRouter.cs` | 62 | VR headset audio routing & low-latency DSP config |

**Utility Scripts:**
- `AudioTimer/Program.cs` — .NET console app using `System.Speech.Synthesis` to extract word-level timestamps from TTS narration
- `get_timing.ps1` — PowerShell script for rapid "Fire" keyword timing extraction

---

## 5. Scientific & Mathematical Foundations

### 5.1 Magnetic Dipole Field Geometry

**Script:** `AdvancedMagnetosphere.cs`

Earth's magnetic field is modeled as a pure magnetic dipole using the standard spherical coordinate equation:

```
r = L × sin²(θ)
```

Where `L` is the L-shell parameter (equatorial crossing distance) and `θ` is the magnetic colatitude. The code iterates `θ` from pole to pole and converts to Cartesian coordinates:

```csharp
float r = baseRadius * Mathf.Pow(Mathf.Sin(theta), 2);
float x = r * Mathf.Sin(theta) * Mathf.Cos(longitudeAngle);
float y = r * Mathf.Cos(theta);
float z = r * Mathf.Sin(theta) * Mathf.Sin(longitudeAngle);
```

This generates 36 field lines with 80 points each, producing a physically correct dipole topology.

### 5.2 Runge-Kutta 4th Order (RK4) Magnetic Field Integration

**Script:** `SolarMagnetosphereEngine.cs`

The solar magnetic field uses RK4 numerical integration to trace 30,000 plasma particles along dipole field lines:

```
B(r) = (3(m · r̂)r̂ − m) / r³
```

```csharp
Vector3 k1 = CalculateDipoleVector(position);
Vector3 k2 = CalculateDipoleVector(position + k1 * 0.5f);
Vector3 k3 = CalculateDipoleVector(position + k2 * 0.5f);
Vector3 k4 = CalculateDipoleVector(position + k3);
Vector3 magneticForce = (k1 + 2f*k2 + 2f*k3 + k4) / 6f;
```

### 5.3 Quadratic Bézier Curves for Flux Ropes

**Scripts:** `CME_MagneticLoops.cs`, `SolarDynamicsEngine.cs`

CME magnetic loops are modeled as quadratic Bézier curves with dynamically moving control points:

```
B(t) = (1−t)²P₀ + 2(1−t)tP₁ + t²P₂
```

Where P₀ and P₂ are sunspot anchors and P₁ (the apex) is animated toward Earth at configurable travel speeds.

### 5.4 Bow Shock & Magnetopause Deflection (3D Radial Repulsion)

**Script:** `CME_MagneticLoops.cs`

When CME field lines approach Earth, a 3D radial repulsion field simulates magnetopause fluid dynamics:

```csharp
if (dist < shieldRadius) {
    basePoint = earth.position + pushOutDir * shieldRadius;
} else {
    float blendT = (interactionRadius - dist) / (interactionRadius - shieldRadius);
    float smoothT = blendT * blendT * (3f - 2f * blendT); // Hermite smoothstep
    basePoint += pushOutDir * (smoothT * shieldRadius * 0.2f);
}
```

### 5.5 Magnetotail X-Point Reconnection (Sweep & Pinch Algorithm)

**Script:** `AdvancedMagnetosphere.cs`

Nightside/dayside detection uses the vector dot product, and tail convergence uses an exponential taper:

```csharp
float facingWind = Vector3.Dot(pointDir, -windDir);  // Dayside vs nightside
float taperFactor = Mathf.Pow(normalizedDist, 1.5f); // X-point convergence
worldPos = Vector3.Lerp(worldPos, centerAxis, taperFactor * normalizedPressure * 0.95f);
```

### 5.6 Fibonacci Lattice for Solar Surface Convection

**Script:** `SolarDynamicsEngine.cs`

40,000 surface particles are distributed uniformly on a sphere using the Fibonacci spiral:

```csharp
float phi = Mathf.PI * (3f - Mathf.Sqrt(5f)); // Golden angle
float y = 1f - (i / (float)(boilResolution - 1)) * 2f;
float radiusAtY = Mathf.Sqrt(1f - y * y);
float theta = phi * i;
```

Perlin noise displaces particles radially to simulate granular convection cells.

### 5.7 Cubic Easing for Magnetic Tension Recovery

**Script:** `AdvancedMagnetosphere.cs`

Post-reconnection field recovery uses a cubic ease-out curve to model elastic magnetic tension:

```csharp
float easeProgress = 1f - Mathf.Pow(1f - regainProgress, 3f);
simulatedPressure = Mathf.Lerp(pressureAtRegainStart, 0f, easeProgress);
```

---

## 6. Core Modules — Detailed Design

### 6.1 Solar Surface System

The sun is rendered using three layered systems:

1. **Convection Boil** (`SolarDynamicsEngine`) — 40,000 particles on a Fibonacci sphere, displaced by multi-octave Perlin noise. Color interpolates between deep red valleys (`0.3, 0.05, 0`) and hot yellow peaks (`1.0, 0.65, 0.1`).

2. **Chromospheric Fire** (`SolarChromosphereEngine`) — 60,000 short-lived particles (0.4s lifetime) with per-particle velocity calculation. Each particle's velocity combines a radial normal vector with high-frequency turbulence noise.

3. **Custom Sun Shader** (`RealSunShader.shadergraph`) — A ShaderGraph-authored material providing the base visual appearance.

### 6.2 Prominence & Eruption System

Two complementary prominence engines:

- **SOHOProminenceEngine** — 40 plasma threads modeled as Bézier arches with curl noise displacement. Based on the April 13, 2010 STEREO observation (lat: 35°, lon: −85°, max height: 25 solar radii).

- **VolumetricProminenceEngine** — 15,000-particle volumetric cloud with per-node heat values driving color from edge gas (dark red, α=0.1) to hot core (bright yellow, α=1.0). Eruption lifts exponentially.

### 6.3 CME Propagation & Impact

The `CMEDynamics` script orchestrates the full cinematic sequence:

| Phase | Timing | Action |
|-------|--------|--------|
| Eruption | 25.5s (on "Fire") | Apex accelerates 15 units outward via `SmoothStep` |
| Travel | 25.5s → 31.2s | CME moves at 12.7 units/s; anchors spread exponentially (3→75 units) |
| Impact | 31.2s → 46.2s | Pressure ramps to 9.5; triggers Breaking → Reconnecting states |
| Aurora | 46.2s+ | `ForceRegain()` triggers auroral emission; pressure eases to 0 |

### 6.4 Magnetosphere State Machine

`AdvancedMagnetosphere` implements a 4-state finite state machine:

```
Calm ──(pressure > 5)──→ Breaking ──(1.5s)──→ Reconnecting
  ↑                                                │
  │                                          (pressure < 2)
  │                                                ↓
  └────────(timer ≥ 6s)──── Regaining ←────────────┘
```

- **Calm:** Default dipole field; no visual distortion
- **Breaking:** 1.5s of violent field line compression
- **Reconnecting:** Sustained tail stretch; waiting for pressure drop
- **Regaining:** 6-second cubic ease recovery with neon green aurora emission

### 6.5 Aurora System

Auroras are rendered as pole-capped glow discs with dynamic light emission:

- Positioned at ±0.55 on the Y-axis (magnetic poles)
- Scale pulsates at 8 Hz with a ±0.1 amplitude
- Neon green color (`0, 1, 0.2`) with 1.5× emission multiplier
- Point lights at each pole (5× intensity at peak)
- Strictly linked to the `Regaining` state for physical accuracy

---

## 7. Data Sources

### 7.1 NASA Solar Event Database

`SolarDynamicsEngine.cs` contains an embedded JSON dataset of 20 solar flare events with parameters:

| Parameter | Description | Range |
|-----------|-------------|-------|
| `latitude` | Heliographic latitude | −60° to +60° |
| `longitude` | Heliographic longitude | −175° to +180° |
| `duration` | Flare lifecycle period | 20–50 seconds |
| `height` | Maximum eruption height | 5.5–18 solar radii |

### 7.2 SOHO/STEREO Observations

`SOHOProminenceEngine.cs` uses data from the April 13, 2010 STEREO eruption event:
- Latitude: 35°, Longitude: −85°
- Maximum height: 25 solar radii
- Eruption speed: 0.05 (simulation units)
- Angular width: 8°

---

## 8. VR Integration

### 8.1 Hardware Support

- **Primary:** Meta Quest (via Oculus XR Plugin 4.5.4 + OpenXR 1.16.1)
- **Secondary:** Any OpenXR-compatible HMD
- **Fallback:** Desktop with XR Device Simulator

### 8.2 Input Mapping

| Action | Keyboard | VR Controller |
|--------|----------|---------------|
| Manual CME Fire | `F` | Primary Trigger (Fire1) |
| Cinematic Narration | `C` | Secondary Button (Fire2) |
| Quick CME (Low) | `1` | — |
| Quick CME (Medium) | `2` | — |
| Quick CME (High) | `3` | — |

### 8.3 Audio Routing

`VRAudioRouter.cs` ensures narration plays through the VR headset:
- Low-latency DSP buffer (256 samples)
- Runtime detection of AudioListener for 2D playback
- All spatialization bypassed (`spatialBlend = 0`, `spatialize = false`)
- Effect chains bypassed (`bypassEffects`, `bypassListenerEffects`, `bypassReverbZones`)
- Priority 0 (highest — never culled by Unity's audio system)

---

## 9. Narration & Audio Synchronization

### 9.1 Narration Script

> *"Welcome to the Solar Dynamics VR Simulator. We are currently observing the sun in a stable state. However, our instruments indicate a rapid buildup of magnetic energy in the lower corona. A Coronal Mass Ejection, or CME, is about to occur. Brace for impact. In three, two, one... Fire. The plasma cloud is now hurtling towards Earth. Upon impact, it interacts with the magnetosphere, compressing the dayside fields, and stretching the nightside into a violent X-point reconnection. Watch closely as the magnetic energy flows back into the poles, igniting brilliant neon green auroras."*

### 9.2 Timing Extraction Pipeline

A custom .NET console application (`AudioTimer/Program.cs`) uses `System.Speech.Synthesis` to generate word-level timestamps. Key sync points:

| Cue Word | Timestamp | Triggered Event |
|----------|-----------|-----------------|
| "Fire" | 25.5s | CME eruption begins |
| "impact" | 31.2s | Magnetosphere compression starts |
| "auroras" | 46.2s | ForceRegain() → aurora ignition |

---

## 10. Visual Assets

| Asset | Type | Purpose |
|-------|------|---------|
| `RealSunShader.shadergraph` | ShaderGraph | Procedural solar surface shader |
| `RealSunMaterial.mat` | Material | Sun sphere base material |
| `PlasmaMat.mat` / `TruePlasmaMat.mat` | Material | Plasma particle materials |
| `PlasmaFlareMat.mat` | Material | Solar flare ribbon material |
| `FieldLineMat.mat` / `MagneticLineMat.mat` | Material | Magnetic field line materials |
| `AuroraGlowMat.mat` / `AuroraMat.mat` | Material | Auroral glow disc materials |
| `EarthMat.mat` | Material | Earth sphere material |
| `DefinedFireMat.mat` | Material | Chromospheric fire particles |
| `earth_marble.jpg` | Texture | NASA Blue Marble Earth texture |
| `CMENarration.wav` | Audio | Pre-recorded narration (~60s) |
| `CME_Cloud.prefab` | Prefab | CME particle cloud (120 KB) |
| `CME_Engine.prefab` | Prefab | CME engine configuration prefab |

---

## 11. Performance Considerations

| System | Particle/Vertex Count | Update Frequency |
|--------|----------------------|------------------|
| Solar Convection Boil | 40,000 particles | Every frame |
| Chromospheric Fire | 60,000 particles | Every LateUpdate |
| Volumetric Prominence | 15,000 particles | Every LateUpdate |
| Solar MHD Plasma | 30,000 particles | Every LateUpdate |
| Magnetic Flux Ropes | 20 events × 3 strands × 60 pts = 3,600 vertices | Every frame |
| CME Magnetic Loops | 5 loops × 300 pts = 1,500 vertices | Every frame |
| Earth Field Lines | 36 lines × 80 pts = 2,880 vertices | Every frame |
| Solar Wind Streamlines | 9 lines × 150 pts = 1,350 vertices | Every frame |

**Optimization Techniques:**
- Fibonacci lattice for uniform sphere sampling (avoids clustering at poles)
- Direct particle array manipulation (avoids per-particle GameObject overhead)
- World-space simulation with manual position updates (avoids transform hierarchy cost)
- Safe array bounds checking to prevent runtime crashes

---

## 12. Project Structure

```
solar_flare/
├── Assets/
│   ├── Scenes/
│   │   └── SampleScene.unity          # Main simulation scene
│   ├── Resources/                     # Runtime-loaded assets
│   ├── StreamingAssets/               # Platform-specific data
│   ├── Oculus/                        # Meta Quest configuration
│   ├── XR/                            # XR loader settings
│   ├── XRI/                           # XR Interaction Toolkit config
│   ├── Plugins/                       # Native plugins
│   ├── Settings/                      # URP pipeline settings
│   ├── Samples/                       # XRI sample assets
│   ├── TutorialInfo/                  # Unity template info
│   ├── *.cs                           # 17 C# simulation scripts
│   ├── *.mat                          # 10 material assets
│   ├── *.shadergraph                  # 1 ShaderGraph shader
│   ├── *.prefab                       # 2 prefabs (CME cloud & engine)
│   ├── *.wav                          # Narration audio clip
│   └── *.jpg / *.png                  # Texture assets
├── AudioTimer/
│   └── Program.cs                     # TTS timestamp extraction tool
├── Packages/
│   └── manifest.json                  # 19 Unity packages
├── ProjectSettings/                   # Unity project configuration
├── get_timing.ps1                     # PowerShell timing utility
├── scientific_concepts.pdf            # Academic reference document
└── solar_flare.sln                    # Visual Studio solution
```

---

## 13. How to Run

### 13.1 Desktop Mode
1. Open the project in Unity 6
2. Open `Assets/Scenes/SampleScene.unity`
3. Press **Play**
4. Press **F** to fire a manual CME, or **C** to start the narrated cinematic sequence
5. Press **1**, **2**, or **3** for quick-fire CME bullets at varying intensities

### 13.2 VR Mode (Meta Quest)
1. Connect Meta Quest via Quest Link or Air Link
2. Ensure Oculus XR Plugin is enabled in **Project Settings → XR Plug-in Management**
3. Press **Play** in Unity Editor
4. Use **Primary Trigger** to fire CME, **Secondary Button** for cinematic mode
5. For standalone Quest builds, audio routes to headset automatically

---

## 14. Key Challenges & Solutions

| Challenge | Solution |
|-----------|----------|
| Uniform sphere particle distribution | Fibonacci spiral lattice (golden angle spacing) |
| Realistic magnetic field topology | Analytical dipole equation `r = L·sin²(θ)` |
| CME fluid deflection without N-S solver | 3D radial repulsion with Hermite smoothstep blending |
| Magnetotail X-point convergence | Custom sweep-and-pinch with exponential taper |
| Physically timed auroras | 5-state FSM linking auroras strictly to post-reconnection |
| Audio sync in VR | TTS word-timestamp extraction + WaitUntil coroutine |
| VR audio routing to headset | 2D non-spatialized AudioSource on AudioListener GameObject |
| Ghost duplicate field lines | Awake() cleanup of legacy child objects |

---

## 15. Future Enhancements

- Real-time NASA DONKI API integration for live solar event data
- Multi-planet magnetosphere comparison (Jupiter, Saturn)
- Geomagnetic storm intensity classification (Kp index visualization)
- Hand-tracking interaction for VR (pinch to control solar wind pressure)
- Compute shader acceleration for particle systems (GPU-side physics)
- Network multiplayer for collaborative classroom experiences

---

## 16. Conclusion

This project demonstrates a comprehensive, scientifically grounded simulation of solar-terrestrial physics in an immersive VR environment. By combining analytical magnetic field equations, Bézier curve dynamics, Perlin noise-driven fluid approximations, and a carefully designed state machine, the simulation achieves a visually compelling and educationally accurate representation of CME propagation and magnetospheric response. The audio-synchronized cinematic mode provides a guided experience suitable for classroom demonstrations, while the interactive manual controls allow free exploration of the physical phenomena.

---

## 17. References

1. Dungey, J.W. (1961). "Interplanetary Magnetic Field and the Auroral Zones." *Physical Review Letters*, 6(2), 47–48.
2. NASA Solar Dynamics Observatory (SDO) — https://sdo.gsfc.nasa.gov/
3. SOHO/STEREO Prominence Database — https://stereo.gsfc.nasa.gov/
4. Unity Universal Render Pipeline Documentation — https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/
5. Meta XR SDK Documentation — https://developer.meta.com/documentation/unity/
6. Jackson, J.D. (1999). *Classical Electrodynamics*, 3rd Ed. — Magnetic Dipole Field Equations.

---

*Report generated on May 10, 2026*
