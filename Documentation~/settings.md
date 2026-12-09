# Settings

All tearing, look and reflow values live in a **Tear Settings** asset.

- The project default is `Resources/TearableUISettings` inside the package.
  **Tools > Tearable UI VR > Create or Repair Default Settings** recreates it if it goes missing.
- To change values for one panel, create your own asset (**Assets > Create > Tearable UI VR > Tear Settings**)
  and drag it into that panel's `TearablePanel > Settings` field. Pieces torn from it keep using it.
- If you installed from a Git URL, the default asset is read-only: create your own asset and assign it to
  your panels instead.

All distances are in metres, whatever the canvas scale.

## Gesture

| Setting | Default | What it does |
| --- | --- | --- |
| Start Shear | 0.012 | How far the hands must move against each other before a crack appears. |
| Full Shear | 0.065 | How far the hands must move against each other to finish the tear. Lower tears faster. |
| Gesture Smoothing | 22 | How quickly the tear follows the hands (per second). Lower is smoother but laggier; 0 turns it off. |
| Min Hand Gap | 0.025 | The hands must be at least this far apart to tear. Small, so both hands can pinch one edge side by side. |
| Twist Gain | 1.4 | How strongly a paper twist counts (one hand toward you, the other away). 0 turns it off. |
| Steering | 0.6 | How strongly turning the hands curves a tear. 0 keeps every tear straight. |
| Max Steer Angle | 35 | Steepest angle (degrees) a steered tear can turn to. |
| Max Curve | 0.035 | Furthest a steered tear can wander from where it started. |
| Min Piece Size | 0.06 | A tear that would leave a narrower piece is refused. |
| Snap To Gap | 0 | A hand tear through a control moves to the nearest gap between blocks within this distance. 0 tears exactly between the hands. |
| Grab Band | 0.05 | Width of the grab band along each edge. |
| Grab Depth | 0.05 | Depth of the grab band in front of and behind the panel. |

## Torn edge look

| Setting | Default | What it does |
| --- | --- | --- |
| Wander Amplitude | 0.008 | Slow drift of a torn line off its course, like hand-torn paper. 0 gives a cleaner cut. |
| Jag Amplitude / Wavelength | 0.0048 / 0.028 | Size and length of the wiggles along a torn edge. |
| Fibre Amplitude / Wavelength | 0.0008 / 0.0014 | Fine fibre roughness on top of the wiggle. |
| Rim Width | 0.0028 | Width of the exposed paper strip inside a torn edge. |
| Hair Length / Wavelength | 0.0022 / 0.0007 | Stray fibres sticking out of a torn edge. |
| Shadow Width | 0.005 | Soft contact shadow outside a torn edge. |
| Crack Opening | 0.007 | Half the width of a crack at the edge where it started, at full tear. |
| Edge Margin | 0.03 | Space kept around untorn edges so a panel's own drop shadow is not clipped. |
| Torn Overscan | 0.05 | How far backgrounds reach past a torn edge, so rounded corners never show along a tear. |
| Edge Color / Shadow Color | | Colours of the paper strip and the shadow. |

## Paper back

| Setting | What it does |
| --- | --- |
| Paper Back | Show a torn paper back on the rear of every panel (only seen from behind). |
| Paper Back Material | The Shader Graph material used for it (`Materials/TearableUI_PaperBack`). |
| Paper Back Color | Its colour. |

## After a tear

| Setting | Default | What it does |
| --- | --- | --- |
| Separation | 0.018 | How far the two pieces drift apart when the tear completes. |
| Reflow Duration | 0.5 | Seconds for blocks to slide into their new places. |
| Reflow Stagger | 0.035 | Delay between one block starting to move and the next. |
| Grow To Fit Content | on | Let a piece grow taller when its content needs more room. |

## Sound

| Setting | Default | What it does |
| --- | --- | --- |
| Sound | on | Play the procedural tearing sound. |
| Volume | 0.3 | Its volume. |

## Shaders

`Torn Mask Shader` and `Torn Rim Shader` hold references to the two shaders so that builds include them.
Leave them set.

## Making tearing easier or harder

- **Easier:** lower **Full Shear** (for example 0.05) and **Start Shear** (0.008), or raise **Grab Band**.
- **Harder or more deliberate:** raise **Full Shear** (0.09 or more).
- **Smoother on shaky tracking:** lower **Gesture Smoothing** (for example 14).
- **Straight tears only:** set **Steering** to 0 and **Wander Amplitude** to 0.
