// Varianta A: ceasul
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class Ceas : Scene
{
    private const string DayNight = "ceas: zi / noapte";
    private const string RealTime = "ceas: ora reală";

    private const float TickDuration = 0.25f;
    private const float ThemeDuration = 1.5f;

    private Material _clock = null!;
    private Tween _night = null!;
    private bool _isNight;
    private double _seconds;

    public override string Name => "tema – ceasul";

    public override IEnumerable<string> ActionNames => new[] { DayNight, RealTime };

    public override string Status => $"{FormatTime()} | {(_isNight ? "noapte" : "zi")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 0.0f, 7.0f);
        CameraTarget = Vector3.Zero;

        input.Bind(DayNight, Keys.Space);
        input.Bind(RealTime, Keys.T);

        Mesh quad = AddMesh(Shapes.Quad(4.0f, 4.0f));

        _clock = AddMaterial("ceas", "procedural.vert", "clock.frag")
            .Param("uRimWidth", 0.02f, 0.2f, 0.07f)
            .Param("uHandWidth", 0.5f, 2.5f, 1.0f);
        _clock.Transparent = true;

        _clock.Uniforms.Set("uFaceDay", new Vector3(0.96f, 0.94f, 0.88f));
        _clock.Uniforms.Set("uFaceNight", new Vector3(0.08f, 0.10f, 0.16f));
        _clock.Uniforms.Set("uInkDay", new Vector3(0.10f, 0.10f, 0.12f));
        _clock.Uniforms.Set("uInkNight", new Vector3(0.85f, 0.90f, 1.00f));
        _clock.Uniforms.Set("uRimColor", new Vector3(0.62f, 0.50f, 0.30f));
        _clock.Uniforms.Set("uSecondColor", new Vector3(0.90f, 0.20f, 0.15f));

        _night = Tween.Float(0.0f, 0.0f, ThemeDuration, Easing.EaseInOut);

        AddObject("ceas", quad, _clock);

        SyncWithRealTime();
        UpdateUniforms();
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(DayNight))
        {
            _isNight = !_isNight;
            _night.GoTo(_isNight ? 1.0f : 0.0f, ThemeDuration);
            ConsolePanel.PrintMessage($"tema: {(_isNight ? "noapte" : "zi")}");
        }

        if (input.WasPressed(RealTime))
        {
            SyncWithRealTime();
            ConsolePanel.PrintMessage($"ora reală: {FormatTime()}");
        }

        _seconds = (_seconds + dt) % 86400.0;
        _night.Update(dt);

        UpdateUniforms();
    }

    private void SyncWithRealTime()
    {
        _seconds = DateTime.Now.TimeOfDay.TotalSeconds;
    }

    private void UpdateUniforms()
    {
        double wholeSeconds = Math.Floor(_seconds);
        float fraction = (float)(_seconds - wholeSeconds);
        float jump = Easing.EaseOut(MathF.Min(fraction / TickDuration, 1.0f));
        float secondHand = (float)(wholeSeconds % 60.0) - 1.0f + jump;

        float minutes = (float)(_seconds / 60.0 % 60.0);
        float hours = (float)(_seconds / 3600.0 % 12.0);

        _clock.Uniforms.Set("uSecondAngle", secondHand / 60.0f * MathHelper.TwoPi);
        _clock.Uniforms.Set("uMinuteAngle", minutes / 60.0f * MathHelper.TwoPi);
        _clock.Uniforms.Set("uHourAngle", hours / 12.0f * MathHelper.TwoPi);
        _clock.Uniforms.Set("uNight", _night.Scalar);
    }

    private string FormatTime()
    {
        var time = TimeSpan.FromSeconds(Math.Floor(_seconds));
        return $"{time.Hours:00}:{time.Minutes:00}:{time.Seconds:00}";
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Ora ceasului   : {FormatTime()}";
        yield return $"Tema           : {(_isNight ? "noapte" : "zi")}   uNight = {_night.Scalar:0.##}";
    }
}
