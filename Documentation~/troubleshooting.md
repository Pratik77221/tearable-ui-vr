# Troubleshooting

## Grabbing and tearing

**Only one hand tears; the other seems ignored.**
Make sure the panel's grabs go to `MetaTearGrab`: run **Tools > Tearable UI VR > Meta > Add Meta Input to
Selected Panel** again. With your own input adapter, send the real hand pose every frame (see
[Custom input](scripting.md#custom-input)).

**Pinching the panel clicks buttons instead of grabbing it.**
Grab near an edge: the grab bands run along the four edges. Make them wider with **Grab Band** in the
settings.

**It is hard to tear.**
Lower **Full Shear** (for example 0.05) in the settings. Check that your hands are at least
**Min Hand Gap** apart when you grab, and that the piece is at least twice **Min Piece Size** wide.

**The crack flickers.**
Lower **Gesture Smoothing** to smooth more, or check hand tracking quality (lighting, hands in view).

**Nothing happens when I tear a small piece.**
A tear that would leave a piece narrower than **Min Piece Size** is refused. Lower it to allow smaller
pieces.

## Look

**Pink or missing torn edges in a build.**
The shaders were stripped. Run **Tools > Tearable UI VR > Create or Repair Default Settings**, and make
sure the panel uses a Tear Settings asset with **Torn Mask Shader** and **Torn Rim Shader** set.

**Background corners show along a tear.**
Raise **Torn Overscan**, or mark the background with a **Tear Shell**.

**A panel's own shadow is cut off.**
Raise **Edge Margin**.

## Content

**A control ends up on the wrong piece.**
Blocks go to the piece their centre is on. Split large blocks into smaller ones, or set
`TearablePanel > Layout Mode` to **Crop** to cut the panel like paper.

**Text overflows on narrow pieces.**
Give the block a compact form with **Tear Block > Compact Below**, or turn on **Grow To Fit Content**.

**The setup picked the wrong content root.**
Set `TearablePanel > Content Root` yourself.

## Package

**I can't change the default settings.**
A package installed from a Git URL is read-only. Create your own Tear Settings asset and assign it to your
panels.

**The Meta menu items are missing.**
They appear only when the Meta XR Interaction SDK (`com.meta.xr.sdk.interaction`) is installed.
