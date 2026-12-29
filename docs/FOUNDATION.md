# P00 technical foundation
Approved art: original Disco Elysium-inspired painterly realism, overcast daylight, 3D geometry and characters, orthographic camera, integrated dialogue. Existing GDD governs mechanics; its story was replaced by [LORE.md](LORE.md) on 30 December 2026.
Architecture: C# simulation logic separate from Godot presentation; future shared world state, deterministic simulation, versioned save schema and JSON narrative data. Four interfaces: exploration, atlas, van/camp and dialogue. No gameplay implemented by P00.
Pin Godot 4.8 stable .NET, Godot.NET.Sdk 4.8.0, .NET 10.0.404 with patch roll-forward. Forward+ with D3D12 on Windows. Windows x64 primary; no browser build promised.
Validation: compile, import, engine smoke test, Windows export and packaged smoke test; real GPU visual QA separately. Keep artifacts private. Git LFS for binary asset sources; do not commit caches or exports.
Original editor icon retained until final branding; custom boot splash. Include applicable Godot MIT and third-party notices in distributions.
