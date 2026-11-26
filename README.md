# ElectroLab VR — Interactive Virtual Electronics Laboratory

[![Unity](https://img.shields.io/badge/Unity-6000.3.26f1%20(6.3%20LTS)-black?logo=unity)](https://unity.com/)
[![Render Pipeline](https://img.shields.io/badge/Render%20Pipeline-Universal%20RP%2017.3.0-blue)](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/manual/index.html)
[![OpenXR](https://img.shields.io/badge/XR%20Platform-OpenXR%201.16.1-green)](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/index.html)
[![XR Interaction Toolkit](https://img.shields.io/badge/Toolkit-XRI%203.6.1-orange)](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.6/manual/index.html)
[![Target Platform](https://img.shields.io/badge/Target-Meta%20Quest%203S%20%2F%20Quest%202%20%2F%20PC%20VR-blueviolet)](https://www.meta.com/quest/)

**ElectroLab VR** is an immersive virtual reality educational electronics laboratory built with **Unity 6.3 LTS**. It provides engineering and science students with hands-on, physically grounded, interactive experiments in semiconductor physics and AC circuit resonance—complete with digital instrumentation, real-time telemetry graphing, voice guidance, and interactive knowledge assessments.

---

## Table of Contents

- [Project Overview](#project-overview)
- [Technologies & Packages](#technologies--packages)
- [Core Features](#core-features)
  - [1. PN & Zener Diode Characteristics Workstation](#1-pn--zener-diode-characteristics-workstation)
  - [2. R-L-C Series Resonance Workstation](#2-r-l-c-series-resonance-workstation)
  - [3. MCQ Knowledge Assessment System](#3-mcq-knowledge-assessment-system)
  - [4. Laboratory Navigation & Menu Transition](#4-laboratory-navigation--menu-transition)
  - [5. XR Interaction & Locomotion Architecture](#5-xr-interaction--locomotion-architecture)
- [Project Structure](#project-structure)
- [Getting Started & Installation](#getting-started--installation)
  - [Prerequisites](#prerequisites)
  - [Cloning & Opening the Project](#cloning--opening-the-project)
  - [Scene Selection](#scene-selection)
- [Building for Meta Quest (Android)](#building-for-meta-quest-android)
- [Known Limitations & Hardware Verification Status](#known-limitations--hardware-verification-status)
- [License & Acknowledgements](#license--acknowledgements)

---

## Project Overview

ElectroLab recreates a modern university electronics laboratory inside virtual reality. Students can navigate between dedicated experiment benches, inspect apparatus, turn adjustment knobs, flip switches, observe live digital readouts, examine dynamic frequency/I-V curves on wall displays, take comprehensive multiple-choice assessments, and return to an opening lobby menu at any time.

---

## Technologies & Packages

- **Engine:** Unity 6000.3.26f1 (Unity 6.3 LTS)
- **Render Pipeline:** Universal Render Pipeline (URP 17.3.0)
- **Scripting Runtime:** C# (.NET Standard 2.1)
- **Input Architecture:** Unity Input System (v1.20.0)
- **XR Architecture:**
  - `com.unity.xr.management` (v4.7.0): XR Plug-in Management
  - `com.unity.xr.openxr` (v1.16.1): OpenXR plugin with Meta Quest Feature Group
  - `com.unity.xr.interaction.toolkit` (v3.6.1): XR Interaction Toolkit (XRI)
  - `com.unity.xr.hands` (v1.7.3): Unity XR Hands package
  - `com.unity.ugui` (v2.0.0) / TextMeshPro: High-definition world-space VR UI

---

## Core Features

### 1. PN & Zener Diode Characteristics Workstation
- **DC Power Supply:** Interactive voltage control knob with digital readout.
- **Diode Circuit Board:** Three distinct operational modes:
  - *Forward Bias PN Diode* ($V_F \approx 0.65\text{--}0.72\text{ V}$)
  - *Reverse Bias PN Diode* (leakage current regime)
  - *Reverse Breakdown Zener Diode* ($V_Z \approx 5.6\text{ V}$ avalanche breakdown)
- **Digital Meters:** Dedicated benchtop Ammeter and Voltmeter displaying live values calculated from semiconductor equations.
- **Telemetry Display Board:** Wall-mounted world-space graph plotting real-time Current vs. Voltage ($I\text{--}V$) characteristic curves with active operating point indicators.

### 2. R-L-C Series Resonance Workstation
- **Function Generator:** Interactive frequency ($100\text{ Hz}\text{--}10\text{ kHz}$) and AC amplitude controls.
- **RLC Circuit Board:** Precision resistor, inductor, and capacitor substrate with terminal sockets.
- **Instrumentation:**
  - Digital AC Current Meter (RMS current readout).
  - Dual-Channel Benchtop Oscilloscope visualizing input and component waveforms.
- **Resonance Display Board:** Wall-mounted world-space display plotting RMS Current vs. Frequency ($I_{rms}\text{--}f$) on a logarithmic scale, dynamically calculating resonant frequency ($f_0$), impedance ($|Z|$), phase angle ($\varphi$), and capacitor voltage ($V_C$).

### 3. MCQ Knowledge Assessment System
- **Two Large Wall-Mounted Assessment Panels:** Positioned on the left and right laboratory walls for comfortable viewing from experiment chairs or standing positions.
  - *Left Panel:* PN & Zener Diode Characteristics (7 questions).
  - *Right Panel:* R-L-C Series Resonance (7 questions).
- **Interactive VR UI:** Selectable A, B, C, D answer cards with immediate correct/incorrect color feedback, comprehensive technical explanations, running progress badges, and final scores.
- **Dual-Input Compatibility:** Compatible with Meta Quest controller rays (`TrackedDeviceGraphicRaycaster`) and Unity Editor mouse pointer clicks (`GraphicRaycaster`).

### 4. Laboratory Navigation & Menu Transition
- **Opening Menu Lobby (`ElectroLab_Menu.unity`):** Floating curved VR glass window offering Start Lab, Experiments Submenu, How To Use Guide, and Exit options.
- **Back Wall Menu Return Board (`MenuReturnBoard`):** Architectural wall terminal on the main lab back wall featuring a prominent, crisp white **`EXIT MENU`** button that returns the user to the opening menu at any time.
- **Clean Lifecycle Management:** Debounce-guarded transitions, automatic narration silencing, and duplicate XR Origin / EventSystem prevention.

### 5. XR Interaction & Locomotion Architecture
- **Locomotion:** Smooth thumbstick movement, snap and continuous turning, and teleportation locomotion.
- **Seated Experience:** Interactive lab chairs with seated calibration for comfortable experiment operation.
- **Voice Assistant:** Spatialized audio guidance providing welcome instructions and practical experiment walkthroughs.

---

## Project Structure

```
ElectroLab/
├── Assets/
│   ├── Audio/               # Voice guidance, narration, and UI feedback audio clips
│   ├── Materials/           # URP materials for environment, apparatus, glass, and screens
│   ├── Plugins/Android/     # Custom AndroidManifest.xml for Meta Quest OpenXR
│   ├── Samples/             # XR Interaction Toolkit and XR Hands sample prefabs
│   ├── Scenes/
│   │   ├── ElectroLab_Menu.unity   # Opening VR lobby & menu scene (Build Index 0)
│   │   └── ElectroLab_Main.unity   # Main laboratory & experiments scene (Build Index 1)
│   ├── Scripts/
│   │   ├── Audio/           # Audio playback helpers
│   │   ├── Editor/          # Station and assessment scene builders
│   │   ├── Menu/            # VR opening menu, buttons, and return controllers
│   │   ├── Physics/         # Circuit simulation and electrical equations
│   │   ├── Quiz/            # MCQ assessment controllers and data structures
│   │   └── XR/              # OpenXR runtime manager, locomotion, routing, and chairs
│   ├── Settings/            # Universal Render Pipeline configuration assets
│   ├── TextMesh Pro/        # Font assets and SDF materials
│   ├── Textures/            # Component icons and normal maps
│   ├── XR/                  # OpenXR loaders and settings per build target
│   └── XRI/                 # XR Interaction Toolkit settings and presets
├── Packages/
│   ├── manifest.json        # Unity Package Manager dependency manifest
│   └── packages-lock.json   # Resolved package dependency lockfile
├── ProjectSettings/         # Unity engine and project configuration (Input, XR, Build, Tags)
├── .gitignore               # Strict Unity-focused gitignore
└── README.md                # Project documentation
```

---

## Getting Started & Installation

### Prerequisites
- **Unity Hub** (v3.8.0 or newer).
- **Unity Editor 6000.3.26f1 (Unity 6.3 LTS)** with the following build modules installed:
  - *Android Build Support* (Android SDK & NDK Tools, OpenJDK).
  - *Windows Build Support* (if testing PC VR via Meta Quest Link / AirLink).

### Cloning & Opening the Project
1. Clone the repository:
   ```bash
   git clone https://github.com/PranavUnde-07/ElectroLab-VR.git
   ```
2. Open **Unity Hub**.
3. Click **Add > Add project from disk** and select the cloned `ElectroLab-VR` folder.
4. Ensure the Editor version is set to **6000.3.26f1**.
5. Open the project. Unity will automatically restore all package dependencies from `Packages/manifest.json`.

### Scene Selection
The project contains two primary scenes located in `Assets/Scenes/`:
- **`ElectroLab_Menu.unity`** *(Application Entry Point)*: The VR floating menu lobby.
- **`ElectroLab_Main.unity`**: The full virtual electronics laboratory with both experiment workstations.

---

## Building for Meta Quest (Android)

1. In Unity Editor, open **File > Build Settings** (or **Build Profiles**).
2. Switch Platform to **Android**.
3. Verify that the build scenes are configured in order:
   - `0: Assets/Scenes/ElectroLab_Menu.unity`
   - `1: Assets/Scenes/ElectroLab_Main.unity`
4. Confirm Project Settings:
   - **XR Plug-in Management > Android:** *OpenXR* is checked.
   - **OpenXR > Android Features:** *Meta Quest Support* feature group is enabled.
   - **Player Settings > Android:**
     - *Minimum API Level:* Android 10.0 (API Level 29).
     - *Target API Level:* Android 14.0 (API Level 34) or Automatic.
     - *Scripting Backend:* IL2CPP.
     - *Target Architectures:* ARM64.
5. Click **Build** to generate the standalone `.apk`.

---

## Known Limitations & Hardware Verification Status

- **Unity Editor & PC VR:** All simulation mathematics, circuit meters, live graphs, MCQ assessment logic, voice audio, and mouse/raycast UI interactions are verified and fully operational in Unity Editor Play Mode and PC VR.
- **Meta Quest Standalone APK:** OpenXR automatic initialization, Android manifest permissions, and Meta Quest feature groups are configured in the repository. As with any OpenXR deployment, room boundary calibration, controller tracking pairing, and headset sleep-wake states should be verified on physical hardware (Meta Quest 3S / Quest 2).
- **Hand Tracking:** Hand tracking components are installed via `com.unity.xr.hands`; controller ray interaction is configured as the primary input for precision UI selection.

---

## License & Acknowledgements

- **Developer:** Pranav Unde ([@PranavUnde-07](https://github.com/PranavUnde-07))
- Built with **Unity 6.3 LTS**, **OpenXR**, and **XR Interaction Toolkit**.
