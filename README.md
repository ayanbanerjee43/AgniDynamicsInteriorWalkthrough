<p align="center">
  <img src="Assets/FlatWalkthrough/Resources/FlatWalkthrough/Branding/logo.png" width="120" alt="Agni Dynamics logo">
</p>

<h1 align="center">The Residence</h1>
<p align="center"><b>Interactive 3D apartment walkthrough and interior configurator</b><br>
Unity 6 · Universal Render Pipeline · WebGL · Baked lighting</p>

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6000.0%20LTS-black?logo=unity" alt="Unity 6">
  <img src="https://img.shields.io/badge/Render%20Pipeline-URP-blue" alt="URP">
  <img src="https://img.shields.io/badge/Platform-WebGL-orange" alt="WebGL">
  <img src="https://img.shields.io/badge/Language-C%23-239120?logo=csharp" alt="C#">
</p>

---

**The Residence** is a client-ready walkthrough of a luxury two-bedroom apartment that runs in the browser.
Visitors walk through the flat in first person, take a guided tour or switch to a dollhouse view.
They can also redesign it live: change the walls, feature walls, floors and furniture, and switch between Day, Evening and Night lighting.

Real-estate developers and interior designers can use it to present a flat to buyers before it's built or furnished.

<!-- Add a screenshot or GIF here, for example:
<p align="center"><img src="Docs/screenshot.jpg" width="800"></p>
-->

## Features

- **Walk mode:** first-person movement with mouse look.
- **Guided tour:** a cinematic camera path through every room.
- **Dollhouse view:** a cut-away overview you can orbit and zoom.
- **Walls:** click any wall, the feature wall or the floor to edit exactly that surface.
  There are 9 finishes (paint, Venetian plaster, fluted panels, wood slats, marble, brick, gloss tiles, art-deco wallpaper), each with a colour palette.
- **Floors:** 8 finishes (oak herringbone, walnut planks, Calacatta and Nero marble, terrazzo, stone porcelain, microcement, wool carpet), each with a tint.
- **Furniture:**
  - change each piece's style, upholstery colour and wood or metal finish
  - add pieces from a catalogue
  - move, rotate, duplicate or delete pieces
- **Lighting:** three fully baked scenarios (Day, Evening, Night) that switch instantly, plus a brightness control.
- **Visual quality:** LED cove ceilings, downlights, HDRI skies, reflection probes, bloom and tone mapping.
- **Saving:** the design is saved in the visitor's browser automatically.
- **Play demo:** a 60-second scripted demo with an on-screen cursor, ready to screen-record.
- **Branding:** a custom loading screen, logo and a credits window.

## Tech stack

| Area | Details |
|---|---|
| Engine | Unity 6 (6000.0 LTS), Universal Render Pipeline |
| Target | WebGL 2.0, Linear colour space |
| Lighting | Baked GPU lightmaps with three scenarios swapped at runtime, light probes, box-projected reflection probes |
| Post-processing | Neutral tone mapping, bloom, colour grading, vignette, SMAA |
| UI | Runtime IMGUI with a deferred-action pattern |
| Content | Procedural PBR textures, Khronos glTF sample models, Poly Haven HDRIs |

## Getting started

### Requirements
- **Unity 6** (6000.0 LTS or newer) with **WebGL Build Support** installed in Unity Hub.
- A GPU is recommended for baking the lighting.

### Open the project
```bash
git clone https://github.com/<your-username>/the-residence.git
```
1. In Unity Hub, click **Add > Add project from disk** and choose the cloned folder.
2. Open it. The first import takes a few minutes.
3. Open `Assets/FlatWalkthrough/Scenes/Residence.unity` and press **Play**.

If the scene or lighting is missing, use the **Tools > Flat Walkthrough** menu:

| Menu | What it does |
|---|---|
| **1. Setup Project** | Configures URP and WebGL, then creates the materials, skyboxes and furniture prefabs |
| **2. Build Scene** | Generates the apartment scene |
| **3. Bake Lighting (final quality)** | Bakes Day, Evening and Night, in about 3–10 minutes on a GPU |
| **3b. Bake Lighting (quick preview)** | A faster, low-quality bake for testing |
| **4. Build WebGL** | Writes the build to `Builds/WebGL` |

## Controls

| Action | Input |
|---|---|
| Walk | WASD or arrow keys. Hold Shift to go faster. Drag the mouse to look around |
| Dollhouse | **V** to switch. Drag to orbit, scroll to zoom |
| Select | Click a piece of furniture, a wall or the floor |
| Furniture | **M** move, **R** rotate 45°, **Q/E** rotate 15°, **Del** delete, **Esc** deselect |
| Hide UI | **H** |
| Play demo | **P** |

## Deploying the WebGL build

1. Run **Tools > Flat Walkthrough > 4. Build WebGL**.
2. Upload the contents of `Builds/WebGL` to a static host such as itch.io, Netlify or your own server.
   **GitHub Pages also works,** because the build uses Gzip compression with decompression fallback turned on.

Opening `index.html` directly from disk won't work. Use *File > Build And Run*, or a local web server.

## Project structure

```
Assets/
├── FlatWalkthrough/
│   ├── Art/            # Models and HDRIs
│   ├── Generated/      # Materials, prefabs and lighting data (created by Setup)
│   ├── Resources/      # Runtime materials, prefabs and logo
│   ├── Scenes/         # Residence.unity
│   ├── Scripts/
│   │   ├── Runtime/    # App, camera, UI, layout, furniture, demo
│   │   └── Editor/     # Setup, scene builder, baking, WebGL build
│   ├── Shaders/
│   └── CREDITS.md
└── WebGLTemplates/
    └── Residence/      # Branded loading screen
```

## Customising

| What | Where |
|---|---|
| Floor plan, doors, windows, ceilings | `Scripts/Runtime/FlatLayout.cs` |
| Default furniture and lighting scenarios | `Scripts/Runtime/FlatScene.cs` |
| Furniture catalogue | `Scripts/Runtime/FurnitureCatalog.cs` |
| Finishes and colour palettes | `Scripts/Runtime/Palettes.cs` |
| Studio name, author and links | `Scripts/Runtime/Branding.cs` |

## Credits

Developed by **Ayan Banerjee**, Technical Team Lead · Unity Developer.
- Portfolio: <https://ayanbanerjee43.github.io/portfolio/>
- LinkedIn: <https://www.linkedin.com/in/ayan-banerjee-b71508164>

Third-party assets are listed in [`Assets/FlatWalkthrough/CREDITS.md`](Assets/FlatWalkthrough/CREDITS.md):
- 3D models from the Khronos glTF Sample Assets (CC-BY 4.0 and CC0)
- HDRIs from Poly Haven (CC0)

## License

© 2026 Agni Dynamics (@agnidynamicspvt). All rights reserved.
The source code is shared to showcase the project. You may not copy, redistribute or use it commercially without permission.
Third-party assets remain under their own licences, listed in `CREDITS.md`.
