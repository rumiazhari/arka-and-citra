# Integrated environment (P11–P14, P16–P17)

Merged terrain/ecology `d356d16` and architecture/art `be59718` on their shared architecture base `e9da6ae`. Both sets of regression checks and independent review modes are retained. Ecology takes precedence if both new review flags are passed together. The optional `--benchmark` extends the ecology sample to 120 frames after 30 warm-up frames. Existing worktrees and Android branch were not modified.

## Actual RTX review

Godot 4.8 stable .NET, D3D12 Forward+, NVIDIA GeForce RTX 5060 Laptop GPU, 1280 x 720 high, vsync disabled, stationary views. Eight ecology screenshots, 24 art screenshots and two canal screenshots, all captured successfully. Review of representative frames confirms both vegetation and architecture/stock details are rendered together. Night streets are very dark, some paving and roof patterns remain repetitive and the edge scenery is stylized; this is not final art acceptance. Canal/field area remains non-walkable, and hydraulic simulation is not implemented.

120 rendered process intervals per view after 30 warm-up frames, no fixed simulation rate: 4.06–6.89 ms, median 5.19 ms. These are short stationary scene wall-clock frame samples, not GPU-only timings, sustained gameplay FPS or a matched baseline comparison. See `qa/environment-integrated/benchmark/render.txt`. The separate art review includes rendering-server draw counts (up to 14158). Further profiling on live movement and mobile is needed.

Full `scripts/verify.ps1` passed after the merge and benchmark addition: P00, P01, P02, P02B, ARTINT, P03, P03B. 889 flora placements, 62 downhill segments, 57 physical trunk contacts, 35/35 stock supports, 192/192 fixture approaches, 60/60 routes, 57/57 interior approaches, 32/32 live crossings. Compilation 0 warnings and errors. See the filtered regression record.

Run `-- --kampung` for the settlement; V switches cameras. For QA run `-- --kampung --world-review --ecology --benchmark --quality=high --still` or `-- --kampung --world-review --art-review --quality=high --still` with a fresh writable ARKA_REVIEW_DIR. The separate Windows export initially failed because the matching Windows export templates were not installed; Android export templates were present. Source runtime is verified on RTX. P15 and Android integration are outside this merge.

Windows export resolved: downloaded only four official Windows x64 templates by HTTP byte ranges from the Godot 4.8 stable .NET release; each decompressed file was checked against ZIP CRC32, size and PE signature, preserving Android templates. Full archive SHA256 was not checked because the full archive was not downloaded. Windows release EXE/PCK/.NET runtime export succeeded. Packaged P03 headless smoke test exited 0 with PASS failures=0.
