# Portrait browser showcase

Source: main 488f0c2 (P05). Run the Godot .NET import/build, then set ARKA_SHOWCASE_OUT to an external output folder and run --headless -- --kampung --quality=low --showcase-export. In showcase/, npm ci; node prepare.mjs <world.glb> <prepared.glb> <world.json>; node node_modules/gltfpack/cli.js -i <prepared.glb> -o public/world.glb -kn -cc -si 0.6 -se 0.01 -vp 15; copy world.json into public/; node node_modules/vite/bin/vite.js build --base ./.

Movement-only portrait demo using original geometry and baked navigation; original Forward+ shader effects, full physics and story systems are not available in WebGL. Test with verify.mjs against a local vite preview and a screenshot path. Distribute dist only, including library licenses. No changes to main.
