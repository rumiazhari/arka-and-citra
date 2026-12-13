# P02 integrated artistic environment and presentation

Integrates art/environment 9e8255813b0a91a6e4ea05f6d87043dd56590799 and art/presentation 434a5a9c5369a4d4e8f878f03cb4ac2bb17ca397. The GDD and gameplay rules are unchanged. Both branches remain intact. The terrain matte previously selected the largest BoxMesh, which became the road after the terrain was changed to an ArrayMesh; this obscured the clinic. The actual terrain now has an explicit TerrainSurface identity, and the matte uses the transformed eight-corner AABB. Six regression checks cover the actual terrain, shader parameters, clinic/van interior margins, outer fade, and translated/rotated bounds. Source and packaged CI require the new marker and P02B marker.

## Evidence
Local Godot 4.8 .NET build: zero warnings/errors; 33/33 checks (P00 7, P01 10, P02 6, P02B 4, ARTINT 6). Scene: 513 mesh instances, 94 materials, 112 custom meshes, 41028 foliage leaves. Actual 1280x720 D3D12 Forward+ captures on RTX 5060 Laptop GPU, visually inspected in four modes; median frame intervals 6.07–6.09 ms, p95 6.25 ms (not uncapped GPU timing). Captures were taken with isolated review user data settings only; those settings are excluded from the commit. Reproduce using --integrated-capture=overview, detail, dialogue or roof (one argument after --). Windows package is gated by CI before main integration.

- [Overview](qa/integrated-overview.png)
- [Clinic detail](qa/integrated-detail.png)
- [Dialogue preview](qa/integrated-dialogue.png)
- [Roof](qa/integrated-roof.png)

Remaining art limitations: repetitive ground/road brush pattern, simplified static character meshes and provisional AI portraits; dialogue text and choices are static, roof manually toggled. This is a visual study, not final artistic parity or completed gameplay.
