# Act I dense art experiment

Base: 2bf2cdd, environment/act1-riverbank-integrated. Separate branch and worktree, no changes to story, character systems, population or simulation. The 60 surveyed buildings, all original 32 plots, 28 installed riverbank houses, eight new open interiors and the 250-person planning capacity remain unchanged.

## Implementation

Added 12 separately identified unoccupied/closed infill structures (DI-01 through DI-12) across three levels: five on ridge, four on middle terrace, three on lower bank. 72 authored district buildings total, excluding distant scenery; 354.37 m2 additional ground footprint, a 20% increase in count. Four new roof profiles (transverse gable, shed, flat concrete with rooftop enclosure, longitudinal gable); one to three storeys. Six labelled storefront/service buildings and six domestic-style closed structures, with masonry/wood/sheet materials, shuttered doors, window grilles, narrow decorative upper balconies, laundry, service pipes and roof tanks. Small paving repair panels and improved existing peripheral facade details. No new entrances into interiors of DI buildings; these are deliberately opaque and locked. Upper balcony decoration is non-walkable. Main settlement survey and capacity are unchanged; DI data live in the separate authored DenseSites catalogue.

## Validation

Full verify.ps1 passed P00, P01, P02, P02B, ARTINT, P03, P03B and RiverAtlas. All 12 disjoint foundation checks, public approach routes and front-wall collision rays passed; 28 existing river paths, 15 open new floors and 74 bay routes passed. Windows export and packaged P03 passed. Real RTX 5060 Forward+ D3D12 at 1280x720 High, vsync disabled, 120 frame intervals per view after 30 warm-up frames. 16 final images and no renderer errors. Timing is stationary scene sampling, not moving gameplay FPS, and the different QA viewpoints prevent a direct performance comparison with prior branch. No exhaustive collision check of every decorative triangle or mobile test. More irregular district-wide street layout, clutter at ground level and skyline fidelity remain future artistic opportunities. No long-duration environmental simulation added.

Launch with -- --kampung --day=0 --sun=day --weather=overcast --quality=high. Follow the existing southern passages and stairs. V toggles camera. Reproduce paired screenshots with -- --kampung --world-review --river-review --dense-review --benchmark --still --day=0 --weather=overcast --quality=high and a writable ARKA_REVIEW_DIR.
