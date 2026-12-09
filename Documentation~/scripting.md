# Scripting and custom input

Everything is in the `TearableUI` namespace.

## Events

```csharp
panel.onTearStarted      // a crack started opening
panel.onTearProgress     // float 0..1 while the crack opens
panel.onTearCancelled    // the hands let go before the tear finished
panel.onTorn             // (piece kept by this panel, new piece)

TearablePanel.AnyTorn    // static event: every tear in the scene
TearablePanel.All        // every panel and piece that is enabled
panel.Resized            // a piece changed size (after a tear, or growing to fit its content)
```

The `onTear...` events are UnityEvents, so you can also wire them in the Inspector.

## Tearing from code

```csharp
using TearableUI;

panel.Tear(TearAxis.Vertical, 0.5f);         // animated tear down the middle
panel.Tear(TearAxis.Horizontal, 0.3f, 0.6f); // across, 30% up, over 0.6 s

TearablePanel piece = panel.TearNow(TearAxis.Vertical, 0.4f); // instant; null if not allowed

bool ok = panel.CanTear(TearAxis.Vertical, 0.2f); // would that tear be allowed?
```

`TearAxis.Vertical` is a vertical tear line: it splits a panel into a left and a right piece.
`TearAxis.Horizontal` splits it into a bottom and a top piece. The position is 0..1 across the panel.

A tear is refused when either piece would be narrower than **Min Piece Size**, or when
`panel.tearable` is off.

## Useful properties

| Property | What it gives |
| --- | --- |
| `TearProgress` | Progress of the crack opening right now (0 when none). |
| `HoldCount` | How many hands or controllers hold this piece. |
| `Generation` | 0 for an untorn panel, +1 for each tear that led to this piece. |
| `Settings` | The Tear Settings in use (the panel's own, or the project default). |
| `WorldToPaper` / `PaperToWorld` | Convert between world space and the panel's paper space (canvas units, origin at the bottom left). |

A new piece is a copy of its panel, so components on the canvas object come along to the piece. Use
`onTorn` or `AnyTorn` to set up anything a new piece needs.

## Custom input

The core knows nothing about any input system. An input adapter only calls three methods, with a
stable id per hand or controller and the grab pose in world space:

```csharp
panel.BeginHold(id, pose);   // a hand or controller grabbed the panel
panel.UpdateHold(id, pose);  // every frame while it holds
panel.EndHold(id);           // it let go
```

- One hold moves the panel with that hand.
- Two holds moved against each other tear it. After the tear, each hand carries its own piece.
  `UpdateHold` and `EndHold` calls for the hand that took the new piece are sent on to that piece for
  you, so keep calling them on the panel the hand first grabbed.
- `ReleaseAll()` drops every hold (for example when the app loses focus).

Send the **real** hand position every frame. Don't send a pose that eases toward the hand or snaps to
the panel: tearing compares the two hands, and a lagging pose makes one hand count less than the other.

### Example: XR Interaction Toolkit

```csharp
using TearableUI;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Written for XR Interaction Toolkit 3.x.
[RequireComponent(typeof(XRSimpleInteractable))]
public class XriTearGrab : MonoBehaviour
{
    TearablePanel _panel;
    XRSimpleInteractable _interactable;

    void Awake()
    {
        _panel = GetComponentInParent<TearablePanel>();
        _interactable = GetComponent<XRSimpleInteractable>();
        _interactable.selectMode = InteractableSelectMode.Multiple; // two hands at once
        _interactable.selectEntered.AddListener(e => _panel.BeginHold(Id(e.interactorObject), Pose(e.interactorObject)));
        _interactable.selectExited.AddListener(e => _panel.EndHold(Id(e.interactorObject)));
    }

    void Update()
    {
        foreach (var i in _interactable.interactorsSelecting) _panel.UpdateHold(Id(i), Pose(i));
    }

    static int Id(IXRSelectInteractor i) => i.transform.GetInstanceID();

    // The interactor's attach point follows the hand or controller directly.
    static Pose Pose(IXRSelectInteractor i)
    {
        var t = i.GetAttachTransform(null);
        return new Pose(t.position, t.rotation);
    }
}
```

Put it on an object with colliders along the panel's edges (the setup's `TearGrabZones` work).

### How the Meta adapter works

`MetaTearGrab` (in `Scripts/Meta`) is a `PointableElement` that the panel's `HandGrabInteractable` and
`GrabInteractable` send their grabs to. On a grab it records the hand's wrist pose and the pinch point.
After that it reads the pinch point from the tracked wrist every frame, not from the SDK's pointer pose,
because the pointer pose eases toward the hand and restarts when the second hand grabs. It also turns off
`ResetGrabOnGrabsUpdated` and hand snapping on those interactables, and plays controller haptics while a
crack opens. It is about 200 lines and a good template for other adapters.
