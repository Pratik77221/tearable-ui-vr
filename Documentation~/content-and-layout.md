# Content and layout

When a panel tears, its content is shared between the two pieces, and each piece lays out what it got.

## Blocks

A **block** is a direct child of the panel's **content root**. The setup finds the content root for you
(set it yourself on `TearablePanel > Content Root` if it picks the wrong one).

Each block goes to the piece its centre is on. A block the tear line runs through goes to the piece that
has less content, so the pieces stay balanced. Blocks keep their reading order.

Components inside blocks are **moved**, not copied, so references between your scripts and your
controls keep working after a tear.

## Layout modes

Choose one on `TearablePanel > Layout Mode`:

| Mode | What happens after a tear |
| --- | --- |
| **Auto** | Keep Layout Group if the content root has one, otherwise Flow. |
| **Flow** | Blocks fill rows left to right in their original reading order, stretch to fill each row and slide into place. Edge-to-edge blocks (header bars) keep a full row. |
| **Keep Layout Group** | Your own Horizontal, Vertical or Grid Layout Group arranges the blocks. |
| **Crop** | Nothing moves. Both pieces keep everything and show only what is on them, like real paper. |

`Flow Padding` and `Flow Spacing` control the space around and between blocks in Flow
mode (in canvas units).

When a tear is curved, blocks are kept clear of the curve, so a control is never cut by the torn edge.

## Tear Block

Add a **Tear Block** component to a block to tune it:

| Setting | What it does |
| --- | --- |
| **Order** | Placement order after a tear. 0 keeps the original reading order. |
| **Stretch** | Let the block widen to fill its row. |
| **Compact Below** | Below this width (m) the block switches to its compact form. 0 means never. |
| **Hide When Compact** | Objects hidden while the block is compact (long labels, secondary text). |
| **Show When Compact** | Objects shown only while the block is compact (an icon-only version). |

`onCompactChanged` is raised when the block switches, so your own scripts can react too.

Blocks that contain a Layout Group or a text component are measured at their new width, so text that
wraps makes its block taller. With **Grow To Fit Content** on (in the settings), a piece grows taller when
its content needs more room.

## Tear Shell

A **Tear Shell** marks a child as part of the paper itself: a frame, a background, a watermark. Every
piece gets its own copy instead of one piece getting it. The setup marks full-size backgrounds as shells
for you; add the component by hand to anything else.

Backgrounds reach a little past each torn edge (`Torn Overscan` in the settings), so their rounded
corners never show along a tear.

## Tips for panels that tear well

- Keep controls in separate blocks (cards, rows, buttons) rather than one big block.
- Leave a little space between blocks; tears look best running through gaps.
- Give long text blocks a compact form with **Compact Below** so narrow pieces still read well.
- Turn on **Snap To Gap** in the settings if you want hand tears through a control to move to the nearest
  gap instead.
- Turn off `TearablePanel > Tearable` on panels that must never tear; pieces made from them inherit it.
