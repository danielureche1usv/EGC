// Varianta A: o scenă de noapte
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class ScenaDeNoapte : Scene
{
    private const string ToggleLamps = "felinare: aprinde / stinge pe rând";
    private const string ToggleFlashlight = "lanterna: pornită / oprită";

    private const int LampCount = 4;
    private const float LampFade = 0.8f;
    private const float LampDelay = 0.35f;
    private const float FlashlightFade = 0.5f;
    private const float PoleHeight = 3.2f;

    private static readonly Vector3 LampColor = new(1.0f, 0.78f, 0.45f);

    private Material _night = null!;
    private readonly Vector3[] _lampPositions = new Vector3[LampCount];
    private readonly Tween[] _lampPower = new Tween[LampCount];
    private readonly float[] _lampDelay = new float[LampCount];
    private readonly bool[] _lampPending = new bool[LampCount];
    private readonly SceneObject[] _bulbs = new SceneObject[LampCount];
    private bool _lampsOn = true;

    private Tween _flashlight = null!;
    private bool _flashlightOn = true;

    public override string Name => "tema – scenă de noapte";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleFlashlight };

    public override string Status =>
        $"felinare {(_lampsOn ? "aprinse" : "stinse")} | lanternă {(_flashlightOn ? "pornită" : "oprită")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 6.0f, 15.0f);
        CameraTarget = new Vector3(0.0f, 1.0f, -1.0f);

        input.Bind(ToggleLamps, Keys.J);
        input.Bind(ToggleFlashlight, Keys.Space);

        _night = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uMoonStrength", 0.0f, 1.0f, 0.35f)
            .Param("uSpotAngle", 8.0f, 40.0f, 18.0f)
            .Param("uKs", 0.0f, 1.5f, 0.4f)
            .Param("uShininess", 2.0f, 128.0f, 24.0f);
        _night.Uniforms.Set("uAmbient", new Vector3(0.03f, 0.035f, 0.06f));
        _night.Uniforms.Set("uMoonDir", new Vector3(0.4f, -1.0f, 0.3f));
        _night.Uniforms.Set("uMoonColor", new Vector3(0.55f, 0.65f, 1.0f));
        _night.Uniforms.Set("uLampColor", LampColor);

        Mesh cube = AddMesh(Shapes.Cube());
        Mesh ground = AddMesh(Shapes.Quad(26.0f, 26.0f));
        Mesh pole = AddMesh(Shapes.Cylinder(0.08f, PoleHeight, 16));
        Mesh bulb = AddMesh(Shapes.Sphere(0.18f, 16, 8));
        Mesh basin = AddMesh(Shapes.Cylinder(1.6f, 0.5f, 48));
        Mesh rim = AddMesh(Shapes.Torus(1.6f, 0.12f, 48, 16));
        Mesh ball = AddMesh(Shapes.Sphere(0.5f, 32, 16));

        SceneObject floor = AddObject("pavaj", ground, _night);
        floor.Transform.Rotation = new Vector3(-90.0f, 0.0f, 0.0f);
        floor.Tint = new Color4(0.55f, 0.55f, 0.6f, 1.0f);
        floor.ShowNormals = false;

        AddHouse(cube, new Vector3(-7.0f, 0.0f, -7.0f), new Vector3(4.0f, 3.0f, 3.0f), new Color4(0.85f, 0.7f, 0.55f, 1.0f));
        AddHouse(cube, new Vector3(0.0f, 0.0f, -8.5f), new Vector3(5.0f, 4.0f, 3.0f), new Color4(0.75f, 0.8f, 0.85f, 1.0f));
        AddHouse(cube, new Vector3(7.0f, 0.0f, -6.5f), new Vector3(3.0f, 2.5f, 4.0f), new Color4(0.9f, 0.85f, 0.7f, 1.0f));

        SceneObject fountain = AddObject("fântână", basin, _night);
        fountain.Transform.Position = new Vector3(0.0f, 0.25f, 0.0f);
        fountain.Tint = new Color4(0.6f, 0.62f, 0.68f, 1.0f);

        SceneObject fountainRim = AddObject("marginea fântânii", rim, _night);
        fountainRim.Transform.Position = new Vector3(0.0f, 0.5f, 0.0f);
        fountainRim.Tint = new Color4(0.7f, 0.72f, 0.78f, 1.0f);

        SceneObject statue = AddObject("statuie", ball, _night);
        statue.Transform.Position = new Vector3(0.0f, 1.2f, 0.0f);
        statue.Transform.Scale = new Vector3(0.8f, 1.4f, 0.8f);
        statue.Tint = new Color4(0.8f, 0.65f, 0.35f, 1.0f);

        foreach (float x in new[] { -3.5f, 3.5f })
        {
            SceneObject bench = AddObject("bancă", cube, _night);
            bench.Transform.Position = new Vector3(x, 0.35f, 3.0f);
            bench.Transform.Scale = new Vector3(2.0f, 0.15f, 0.6f);
            bench.Tint = new Color4(0.55f, 0.35f, 0.2f, 1.0f);
        }

        Vector2[] corners = { new(-5.0f, -3.0f), new(5.0f, -3.0f), new(5.0f, 4.5f), new(-5.0f, 4.5f) };
        for (int i = 0; i < LampCount; i++)
        {
            SceneObject post = AddObject($"stâlp {i + 1}", pole, _night);
            post.Transform.Position = new Vector3(corners[i].X, PoleHeight / 2.0f, corners[i].Y);
            post.Tint = new Color4(0.2f, 0.22f, 0.25f, 1.0f);

            _lampPositions[i] = new Vector3(corners[i].X, PoleHeight + 0.15f, corners[i].Y);
            _lampPower[i] = Tween.Float(1.0f, 1.0f, LampFade, Easing.EaseInOut);

            _bulbs[i] = AddObject($"bec {i + 1}", bulb);
            _bulbs[i].Transform.Position = _lampPositions[i];
            _bulbs[i].ShowNormals = false;

            _night.Uniforms.Set($"uLampPos[{i}]", _lampPositions[i]);
        }

        _flashlight = Tween.Float(1.0f, 1.0f, FlashlightFade, Easing.EaseInOut);

        UpdateUniforms();
    }

    private void AddHouse(Mesh cube, Vector3 position, Vector3 size, Color4 color)
    {
        SceneObject walls = AddObject("casă", cube, _night);
        walls.Transform.Position = position + new Vector3(0.0f, size.Y / 2.0f, 0.0f);
        walls.Transform.Scale = size;
        walls.Tint = color;

        float half = size.X / 2.0f;
        float side = half * MathF.Sqrt(2.0f);
        SceneObject roof = AddObject("acoperiș", cube, _night);
        roof.Transform.Position = position + new Vector3(0.0f, size.Y, 0.0f);
        roof.Transform.Scale = new Vector3(side, side, size.Z * 1.05f);
        roof.Transform.Rotation = new Vector3(0.0f, 0.0f, 45.0f);
        roof.Tint = new Color4(0.55f, 0.2f, 0.15f, 1.0f);
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            for (int i = 0; i < LampCount; i++)
            {
                _lampDelay[i] = i * LampDelay;
                _lampPending[i] = true;
            }
            ConsolePanel.PrintMessage($"felinarele se {(_lampsOn ? "aprind" : "sting")} pe rând");
        }

        if (input.WasPressed(ToggleFlashlight))
        {
            _flashlightOn = !_flashlightOn;
            _flashlight.GoTo(_flashlightOn ? 1.0f : 0.0f, FlashlightFade);
            ConsolePanel.PrintMessage($"lanterna: {(_flashlightOn ? "pornită" : "oprită")}");
        }

        for (int i = 0; i < LampCount; i++)
        {
            if (_lampPending[i])
            {
                _lampDelay[i] -= dt;
                if (_lampDelay[i] <= 0.0f)
                {
                    _lampPending[i] = false;
                    _lampPower[i].GoTo(_lampsOn ? 1.0f : 0.0f, LampFade);
                }
            }
            _lampPower[i].Update(dt);
        }
        _flashlight.Update(dt);

        UpdateUniforms();
    }

    private void UpdateUniforms()
    {
        for (int i = 0; i < LampCount; i++)
        {
            float power = _lampPower[i].Scalar;
            _night.Uniforms.Set($"uLampPower[{i}]", power);

            float glow = 0.2f + 0.8f * power;
            _bulbs[i].Tint = new Color4(LampColor.X * glow + 0.1f, LampColor.Y * glow + 0.1f, LampColor.Z * glow + 0.1f, 1.0f);
        }

        _night.Uniforms.Set("uSpotPos", Camera.Position);
        _night.Uniforms.Set("uSpotDir", Vector3.Normalize(Camera.Target - Camera.Position));
        _night.Uniforms.Set("uSpotPower", _flashlight.Scalar);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Felinare        : {string.Join("  ", _lampPower.Select((t, i) => $"#{i + 1} {t.Scalar:0.00}"))}";
        yield return $"Lanternă        : intensitate {_flashlight.Scalar:0.00}, unghi {_night.Uniforms.Get<float>("uSpotAngle"):0.#}°";
        yield return $"Lună            : intensitate {_night.Uniforms.Get<float>("uMoonStrength"):0.00}";
    }
}
