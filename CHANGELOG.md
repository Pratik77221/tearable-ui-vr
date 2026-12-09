# Changelog

All notable changes to Tearable UI VR are listed here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/).

## [0.1.0] - 2026-12-09

First public release.

### Tearing

- `TearablePanel`: tear any world-space uGUI canvas with two hands; one hand carries it.
- Either hand, or both, can tear: pull apart, shear, or twist like paper.
- Tear from anywhere: the rip starts where you pinch and curves as you turn your hands.
- Pieces can be torn again, down to a minimum piece size.
- Tearing from code with `Tear`, `TearNow` and `CanTear`, plus tear events.
- Input-agnostic core: any input system needs only `BeginHold`, `UpdateHold` and `EndHold`.

### Look

- Torn-paper shaders (stencil mask, and a rim with fibres, shadow and crack-tip glow) sharing
  `TearEdge.hlsl`, so both pieces of a tear line up exactly.
- Hand-torn edges: a wandering line with teeth and fibres, not a straight cut.
- A Shader Graph paper back with the same torn outline.
- Procedural tearing sound.

### Content

- Content reflow: Flow, Keep Layout Group and Crop modes; balanced sharing of blocks the tear runs
  through; blocks kept clear of curved edges.
- `TearBlock` (order, stretch, compact form) and `TearShell` (parts copied onto every piece).

### Meta Quest

- Meta Interaction SDK adapter (`MetaTearGrab`): hand grab and controller grab on the edges, live hand
  poses for both hands, controller haptics.
- One-step editor setup that also adds ray and poke so buttons keep working.
- Demo scene builder and demo APK builder for Meta Quest.
