using Godot;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private PanelContainer dialogue = null!;
    private Control hud = null!;
    private Label hints = null!;
    private Texture2D portraits = null!;
    private readonly SystemFont display = new() { FontNames = ["Georgia", "Liberation Serif", "DejaVu Serif"] };
    private float zoom = 16.3f;
    private Vector3 overview;
    private readonly ShaderMaterial edge = new();
    private Vector2 groundCenter;

    private Label Type(Control parent, string copy, int size, string ink, bool serif = false, bool wrap = false)
    {
        var label = new Label { Text = copy, VerticalAlignment = VerticalAlignment.Center };
        if (wrap) label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (serif) label.AddThemeFontOverride("font", display);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(ink));
        label.AddThemeColorOverride("font_shadow_color", new Color("#081516ba"));
        label.AddThemeConstantOverride("shadow_offset_y", 1);
        parent.AddChild(label);
        return label;
    }

    private void Portrait(Control parent, int index, int side)
    {
        int cell = portraits.GetWidth() / 3;
        parent.AddChild(new TextureRect
        {
            Texture = new AtlasTexture
            {
                Atlas = portraits, Region = new Rect2(index * cell, 0, cell, portraits.GetHeight()),
                FilterClip = true
            },
            CustomMinimumSize = new Vector2(side, side),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
        });
    }

    private static void Rule(Control parent, string ink)
    {
        parent.AddChild(new ColorRect { Color = new Color(ink), CustomMinimumSize = new Vector2(0, 2) });
    }

    private void BuildUI()
    {
        portraits = GD.Load<Texture2D>("res://assets/family.webp");
        var ui = new CanvasLayer();
        AddChild(ui);
        hud = new Control { Name = "FieldNotes" };
        ui.AddChild(hud);
        hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        edge.Shader = GD.Load<Shader>("res://assets/edge.gdshader");
        var shade = new ColorRect { Material = edge };
        // Explicit terrain identity: the road is not the terrain footprint.
        var terrain = world.GetNodeOrNull<MeshInstance3D>("TerrainSurface");
        var footprint = terrain != null ? TerrainFootprint(terrain) : new Rect2(-10000,-10000,20000,20000);
        groundCenter = footprint.GetCenter();
        edge.SetShaderParameter("half_extent", footprint.Size / 2);
        hud.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var location = new VBoxContainer { Position = new Vector2(30, 20) };
        hud.AddChild(location);
        location.AddThemeConstantOverride("separation", 1);
        Type(location, "DAY  01     /     OVERCAST", 13, "#f4d19a");
        Type(location, "Klinik", 38, "#fff1d6", true);
        Rule(location, "#ce8964");

        var party = new HBoxContainer { Name = "Family" };
        hud.AddChild(party);
        party.AddThemeConstantOverride("separation", 24);
        foreach (var (index, name, state, color) in new[] {
            (0, "MOTHER", "Tired", "#f5a38b"), (1, "ARKA", "On watch", "#9ddbd1"), (2, "CITRA", "Uneasy", "#f1c47e") })
        {
            Portrait(party, index, 60);
            var text = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            party.AddChild(text);
            text.AddThemeConstantOverride("separation", 1);
            Type(text, name, 13, color);
            Type(text, state, 18, "#fff2db", true);
        }
        party.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        party.OffsetLeft = 30;
        party.OffsetTop = -84;
        party.OffsetBottom = -24;
        hints = Type(hud, "R   Roof       D   Dialogue       Wheel   Zoom", 14, "#efe5d2");
        hints.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        hints.Position -= new Vector2(30, 31);

        BuildDialogue();
        if(mobileMode){location.Hide();party.Hide();hints.Hide();}
        overview = camera.Position;
        if (detail)
        {
            overview += new Vector3(0, 0, -2.2f);
            zoom = 10.6f;
        }
        hud.Resized += Layout;
        Layout();
        UpdateFraming(1);
    }

    private static Rect2 TerrainFootprint(MeshInstance3D terrain)
    {
        var b = terrain.GetAabb();
        Vector2 lo = new(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 hi = new(float.NegativeInfinity, float.NegativeInfinity);
        for (int i=0;i<8;i++)
        {
            var local = b.Position + new Vector3((i&1)!=0?b.Size.X:0,(i&2)!=0?b.Size.Y:0,(i&4)!=0?b.Size.Z:0);
            var p = terrain.GlobalTransform * local;
            lo = new Vector2(Mathf.Min(lo.X,p.X),Mathf.Min(lo.Y,p.Z));
            hi = new Vector2(Mathf.Max(hi.X,p.X),Mathf.Max(hi.Y,p.Z));
        }
        return new Rect2(lo,hi-lo);
    }

    private float TerrainMargin(Vector2 point)
    {
        var half = edge.GetShaderParameter("half_extent").AsVector2();
        var local = (point-groundCenter).Abs();
        return Mathf.Min(half.X-local.X,half.Y-local.Y);
    }

    private void BuildDialogue()
    {
        dialogue = new PanelContainer { Visible = false, Name = "Conversation" };
        hud.AddChild(dialogue);
        dialogue.SetAnchorsPreset(Control.LayoutPreset.CenterRight);
        dialogue.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#122124f5"), BorderColor = new Color("#c58d61"), BorderWidthLeft = 3,
            ContentMarginLeft = 28, ContentMarginRight = 28, ContentMarginTop = 24, ContentMarginBottom = 24,
            ShadowSize = 16, ShadowColor = new Color("#08111255")
        });
        var column = new VBoxContainer();
        dialogue.AddChild(column);
        column.AddThemeConstantOverride("separation", 15);
        var speaker = new HBoxContainer();
        column.AddChild(speaker);
        speaker.AddThemeConstantOverride("separation", 18);
        Portrait(speaker, 1, 94);
        Type(speaker, "Arka", 34, "#f6e5c7", true);
        Type(speaker, "/   16", 14, "#9ddbd1");
        Type(column, "Bu... tempat ini terlalu sepi. Apa kita harus tetap di sini?", 24, "#fff3db", true, true);
        Rule(column, "#856e50");
        int number = 0;
        foreach (string line in new[] { "We need medicine.", "You are right. We should leave.", "What are you afraid of?" })
        {
            var row = new HBoxContainer();
            column.AddChild(row);
            row.AddThemeConstantOverride("separation", 15);
            Type(row, $"0{++number}", 14, "#e8b57b");
            Type(row, line, 17, "#e1e7dc", wrap: true).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        Rule(column, "#506261");
        Type(column, "D   Close       /       Dialogue preview", 13, "#a8c9c1");
    }

    private void Layout()
    {
        if(mobileMode)
        {
            dialogue.SetAnchorsPreset(Control.LayoutPreset.TopWide);
            dialogue.OffsetLeft=hud.Size.X*.05f; dialogue.OffsetRight=-hud.Size.X*.05f;
            dialogue.OffsetTop=hud.Size.Y*.35f; dialogue.OffsetBottom=hud.Size.Y*.80f;
            hints.Hide();return;
        }
        float width = Mathf.Clamp(hud.Size.X * .36f, 370, 450);
        dialogue.OffsetLeft = -width - 28;
        dialogue.OffsetRight = -28;
        dialogue.OffsetTop = -236;
        dialogue.OffsetBottom = 236;
        hints.Visible = !dialogue.Visible && hud.Size.X >= 900;
    }

    private void UpdateFraming(float delta)
    {
        if (hud.Size.Y <= 0 || hud.Size.X <= 0) return;
        float blend = 1 - Mathf.Exp(-10 * delta);
        float aspect = hud.Size.X / Mathf.Max(hud.Size.Y, 1);
        float size = zoom * Mathf.Max(1, 1.18f / aspect);
        camera.Size = Mathf.Lerp(camera.Size, size, blend);
        float shift = dialogue.Visible && !mobileMode ? size * (28 - dialogue.OffsetLeft) / (2 * hud.Size.Y) : 0;
        camera.Position = camera.Position.Lerp(overview + camera.Basis.X * shift, blend);

        // Orthographic rays are parallel, so three ground intersections define the entire matte.
        Vector2 Ground(Vector2 pixel)
        {
            var ray = camera.ProjectRayNormal(pixel);
            var start = camera.ProjectRayOrigin(pixel);
            var hit = start - ray * (start.Y / ray.Y);
            return new Vector2(hit.X, hit.Z);
        }
        var origin = Ground(Vector2.Zero);
        edge.SetShaderParameter("ground_origin", origin - groundCenter);
        edge.SetShaderParameter("ground_right", Ground(new Vector2(hud.Size.X, 0)) - origin);
        edge.SetShaderParameter("ground_down", Ground(new Vector2(0, hud.Size.Y)) - origin);
    }

    public override void _UnhandledInput(InputEvent ev)
    {
        if (kampung) { KampungInput(ev); return; }
        if (ev is InputEventKey { Pressed:true, Keycode:Key.F3 }) { OpenKampung(); return; }
        if (ev is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.R) occluders.Visible = !occluders.Visible;
            if (key.Keycode == Key.D)
            {
                dialogue.Visible = !dialogue.Visible;
                Layout();
            }
        }
        if (ev is InputEventMouseButton { Pressed: true } mouse)
        {
            if (mouse.ButtonIndex == MouseButton.WheelUp) zoom = Mathf.Max(10, zoom - 1);
            if (mouse.ButtonIndex == MouseButton.WheelDown) zoom = Mathf.Min(18, zoom + 1);
        }
    }
}
