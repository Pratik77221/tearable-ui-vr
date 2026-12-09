# Getting started

## 1. Install

Tearable UI VR needs Unity 6, URP 17+ with Shader Graph, and uGUI 2.0. For hand and controller input,
install the Meta XR Interaction SDK (`com.meta.xr.sdk.interaction.ovr`) as well.

In **Window > Package Manager**, click **+ > Install package from git URL** and enter:

```
https://github.com/Pratik77221/tearable-ui-vr.git
```

Add `#v0.1.0` (or another tag) to the end to lock a version. To edit the package instead, copy the
repository folder into your project's `Assets` folder.

## 2. Set up the scene for Meta Quest

Skip this if your scene already has the Meta interaction rig.

1. Delete the default **Main Camera**.
2. Add the Meta interaction rig. Either use **Meta XR Tools > Building Blocks** and add **Camera Rig**
   and **Interaction Rig** (add **Passthrough** for mixed reality), or use the Interaction SDK's
   **Add Interaction Rig** quick action.
3. In **Edit > Project Settings > Meta XR**, make sure hand tracking is supported
   (**Hand Tracking Support**: *Controllers and Hands* or *Hands Only*).

## 3. Make a panel tearable

1. Make a **world-space canvas**, about arm's length away, or use one you have. A canvas scale of
   `0.001` (1 canvas unit = 1 mm) is a good start.
2. Select the canvas, or any object inside it.
3. Choose **Tools > Tearable UI VR > Make Selected Panel Tearable**.

The setup changes the panel like this:

- Its visible children move under a `TearSurface` object that masks them with the torn outline.
- It finds the **content root**: the object whose children are the blocks that get shared out after a
  tear. It walks down through full-size wrappers, so `Canvas > Panel > Content` finds `Content`.
- Full-size backgrounds become **shells**: every piece gets its own copy.
- It adds a `TearRim` (the torn edge), grab zones along the four edges, the paper back and the sound.
- With the Meta XR Interaction SDK installed, it also adds:
  - hand grab and controller grab on the edges, sent to the tear (not to a Grabbable that would move
    the panel on its own),
  - ray and poke on the canvas, so its buttons, toggles and sliders keep working.

Undo reverts all of it.

From code, add the component and call `Configure()`. A panel also configures itself in `Awake` if
nobody did:

```csharp
var panel = canvas.gameObject.AddComponent<TearableUI.TearablePanel>();
panel.Configure();
```

## 4. Tear it

Press Play with Quest Link, or build to the headset.

1. Pinch the panel near an edge with both hands. Side by side on one edge works, as does one hand on
   each side.
2. Pull your hands apart, move one up and the other down, or twist (one hand toward you, the other away).
   Moving one hand is enough; moving both is quicker.
3. Turn your hands while the crack opens to curve the tear.
4. Each hand now carries its own piece. Tear the pieces again if you like.

Moving both hands the same way carries the panel. Letting go before the tear completes closes the crack.

## 5. Try the demo

**Tools > Tearable UI VR > Build Demo Scene (Meta Quest)** builds a ready-made scene with three panels.
**Tools > Tearable UI VR > Build Demo APK (Meta Quest)** builds it into its own app,
`Builds/TearableUI_Demo.apk`, without changing your Build Settings scene list.

## Next

- [Content and layout](content-and-layout.md) to control what each piece gets.
- [Settings](settings.md) to tune how easily panels tear and how the edges look.
- [Scripting and custom input](scripting.md) for events, tearing from code and other input systems.
