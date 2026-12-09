# Tearable UI VR

Rip world-space UI panels apart with your hands, like paper, in VR and mixed reality.

![Tearing a pause menu apart with both hands on Meta Quest](Documentation~/images/demo.gif)

**Full demo on Meta Quest 3 (hand tracking):**

https://github.com/user-attachments/assets/7f4f63a6-0e21-4c88-afea-36a3b1a11a57

Pinch a panel's edge with both hands and pull, twist or shear it. A crack opens between your hands, the
panel splits into two pieces, and each piece rearranges the controls it was handed so they fit. Every
piece keeps working: its buttons, toggles and sliders stay live, and you can move it or tear it again.

![Three demo panels after being torn](Documentation~/images/torn-panels.png)

Tearable UI VR works with the uGUI panels you already have. You don't rebuild your UI: select a
world-space canvas, run one menu item, and it can be torn.

## Features

- **Tear with your hands.** Hand tracking is the main input; controllers work too, with haptics. Move
  either hand, or both: pull apart, shear one up and one down, or twist like paper.
- **Tear from anywhere.** The rip starts where you pinch and runs at right angles to the line between
  your hands. Turn your hands while tearing and it curves.
- **Hand-torn edges.** The torn edge is a shader, not a texture: a wandering, jagged line with fibres, an
  exposed paper strip, a soft shadow and a glow at the tip of an opening crack. Both pieces share exactly
  the same line.
- **Content that reflows.** Controls slide into rows that fit each new piece, and move clear of a curved
  edge. Your own Layout Groups are kept, or choose Crop to cut the panel like real paper.
- **Tear again.** Pieces can be torn again, down to a minimum size you set.
- **Works with any UI kit.** The demo tears a panel made with the Meta Interaction SDK UI Set next to
  two hand-built panels.
- **Paper back, sound and haptics.** Every piece shows a torn paper back from behind, with a quiet
  procedural tearing sound.
- **No input lock-in.** The core knows nothing about input. The Meta Interaction SDK adapter is included;
  any other input system needs three method calls.

![A crack opening across the quick settings panel](Documentation~/images/crack-opening.png)

## Requirements

| | Version |
| --- | --- |
| Unity | 6 (6000.0 or newer). Tested on 6000.4. |
| Render pipeline | URP 17 or newer, with Shader Graph |
| UI | uGUI 2.0 (with TextMeshPro) |
| Hand and controller input (optional) | Meta XR Interaction SDK (`com.meta.xr.sdk.interaction.ovr`). Tested with Meta XR SDK 209. |
| Device | Meta Quest 2, 3, 3S and Pro. Other headsets through your own input adapter. |

The Meta integration switches itself on when the Meta XR Interaction SDK is installed. Without it, the
package still compiles and tearing works from code or from your own input.

## Install

**From a Git URL (recommended).** In Unity, open **Window > Package Manager**, click **+**, choose
**Install package from git URL** and enter:

```
https://github.com/Pratik77221/tearable-ui-vr.git
```

To lock a version, add a tag to the end, for example `...tearable-ui-vr.git#v0.1.0`.

**As a copy.** Download the repository and copy its folder into your project's `Assets` folder. Use this
if you want to edit the package.

## Quick start

1. Put a **world-space canvas** in your scene (any panel you already have).
2. Select it, or anything inside it.
3. Choose **Tools > Tearable UI VR > Make Selected Panel Tearable**.
4. Press Play, or build to your Quest, and tear it.

With the Meta XR Interaction SDK installed, step 3 also adds hand grab and controller grab along the
panel's edges, plus ray and poke on the canvas so its buttons keep working. Your scene needs the Meta
interaction rig (for example the **Interaction Rig** building block, or the Interaction SDK's
**Add Interaction Rig** quick action).

## How to tear

| Gesture | What you do |
| --- | --- |
| **Pull apart** | Pinch the panel's edge with both hands and pull your hands away from each other. |
| **Shear** | Pinch with both hands and move one hand down and the other up, or move just one of them. |
| **Paper twist** | Pinch one edge with both hands side by side, then move one hand toward you and the other away. |
| **Steer** | While the crack is opening, turn your hands to curve the tear. |
| **Carry** | One hand, or both hands moving together, moves the panel without tearing it. |

Either hand, or both, can do the moving: only the movement of your hands against each other counts. A
tear starts after about 1.2 cm of movement and completes at about 6.5 cm (half that per hand when both
move). Let go before it completes and the crack closes again. After a tear, each hand carries its own
piece.

With controllers, grab the edge with the grip button on each controller and use the same gestures.

## Demo scene

With the Meta XR SDK installed, choose **Tools > Tearable UI VR > Build Demo Scene (Meta Quest)**. It
builds a scene with passthrough, hand and controller interaction and three everyday panels, each in its
own style, all made tearable with the same one-step setup:

- **Quick settings**, built from the Meta Interaction SDK UI Set (shelf buttons, switches, sliders).
- **Game pause menu** with Resume, Restart, Settings and Quit (navy and gold).
- **Music player** in a light daylight style.

A **New panels** button swaps in fresh, untorn copies. **Tools > Tearable UI VR > Build Demo APK (Meta
Quest)** builds just the demo scene into its own app (`Builds/TearableUI_Demo.apk`). It doesn't change
your Build Settings scene list, and it puts your app id and product name back afterwards.

When the package is installed from a Git URL it is read-only, so the demo scene goes into
`Assets/Tearable UI VR Demo/`.

## Documentation

- [Getting started](Documentation~/getting-started.md): install, set up a panel, set up the Meta rig.
- [Content and layout](Documentation~/content-and-layout.md): how controls are shared between pieces.
- [Settings](Documentation~/settings.md): every gesture, look and reflow setting.
- [Scripting and custom input](Documentation~/scripting.md): events, the tearing API and input adapters.
- [Troubleshooting](Documentation~/troubleshooting.md): common problems and fixes.

## How it works

- `TornMask.shader` writes the torn outline into the stencil buffer through a uGUI `Mask`, so all of the
  panel's own graphics are clipped by it without changing them.
- `TornRim.shader` draws the visible edge on top. Both share `TearEdge.hlsl`, which describes each edge
  as straight or torn with a seed, a phase and a course, so the two pieces of a tear always line up.
- `TearableUI_PaperBack.shadergraph` calls the same functions through a Custom Function node.
- Everything is in canvas units, so it works at any canvas scale.

## Contributing

Issues and pull requests are welcome. Please describe the headset, Unity version and input (hands or
controllers) when you report a tearing problem.

## License

MIT. See [LICENSE.md](LICENSE.md).
