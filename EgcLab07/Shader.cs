using System.Text.RegularExpressions;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Egc;

public sealed class Shader : IDisposable
{
    public string Name { get; }

    public int Handle { get; private set; }

    public bool IsFallback { get; private set; }

    public string VertexPath { get; }
    public string FragmentPath { get; }

    private readonly Dictionary<string, int> _uniformLocations = new();

    private readonly HashSet<string> _missing = new();
    private readonly HashSet<string> _reported = new();

    private static readonly HashSet<string> Optional = new()
    {
        "uModel", "uView", "uProjection", "uTint", "uTime", "uShowUV", "uResolution",
    };

    private DateTime _stamp;

    public Shader(string vertexPath, string fragmentPath)
    {
        VertexPath = vertexPath;
        FragmentPath = fragmentPath;
        Name = Path.GetFileName(fragmentPath);
        _stamp = FilesTimestamp();

        if (TryBuild(out int handle))
        {
            Handle = handle;
        }
        else
        {
            Handle = Link(Compile(ShaderType.VertexShader, FallbackVertex, "rezervă.vert"),
                          Compile(ShaderType.FragmentShader, FallbackFragment, "rezervă.frag"));
            IsFallback = true;
            ConsolePanel.PrintMessage($"{Name}: folosesc shaderul de rezervă (magenta) până la corectarea erorii.");
        }
    }

    public bool Reload()
    {
        if (!TryBuild(out int newHandle))
        {
            return false;
        }

        GL.DeleteProgram(Handle);
        Handle = newHandle;
        IsFallback = false;

        _uniformLocations.Clear();
        _missing.Clear();
        _reported.Clear();

        return true;
    }

    public bool FilesChanged()
    {
        DateTime now = FilesTimestamp();
        if (now == _stamp) return false;
        _stamp = now;
        return true;
    }

    public void Use() => GL.UseProgram(Handle);

    public void SetMatrix4(string name, Matrix4 value) => GL.UniformMatrix4(GetLocation(name), false, ref value);

    public void SetVector2(string name, Vector2 value) => GL.Uniform2(GetLocation(name), value.X, value.Y);

    public void SetVector3(string name, Vector3 value) => GL.Uniform3(GetLocation(name), value.X, value.Y, value.Z);

    public void SetColor(string name, Color4 value) => GL.Uniform4(GetLocation(name), value.R, value.G, value.B, value.A);

    public void SetFloat(string name, float value) => GL.Uniform1(GetLocation(name), value);

    public void SetInt(string name, int value) => GL.Uniform1(GetLocation(name), value);

    private int GetLocation(string name)
    {
        if (!_uniformLocations.TryGetValue(name, out int location))
        {
            location = GL.GetUniformLocation(Handle, name);
            _uniformLocations[name] = location;
            if (location < 0 && !Optional.Contains(name) && !IsFallback)
            {
                _missing.Add(name);
            }
        }
        return location;
    }

    public void ReportMissing()
    {
        string[] fresh = _missing.Where(n => !_reported.Contains(n)).OrderBy(n => n).ToArray();
        if (fresh.Length == 0) return;
        foreach (string n in fresh) _reported.Add(n);
        ConsolePanel.PrintMessage($"{Name}: uniforme inexistente sau nefolosite în shader: {string.Join(", ", fresh)}");
    }

    private bool TryBuild(out int handle)
    {
        handle = 0;
        int vertex = 0, fragment = 0;
        try
        {
            vertex = Compile(ShaderType.VertexShader, File.ReadAllText(VertexPath), Path.GetFileName(VertexPath));
            fragment = Compile(ShaderType.FragmentShader, File.ReadAllText(FragmentPath), Name);
            handle = Link(vertex, fragment);
            return true;
        }
        catch (Exception e) when (e is InvalidOperationException or IOException)
        {
            if (vertex != 0) GL.DeleteShader(vertex);
            if (fragment != 0) GL.DeleteShader(fragment);
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine();
            Console.WriteLine(e.Message);
            Console.ResetColor();
            return false;
        }
    }

    private static int Compile(ShaderType type, string source, string fileName)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);

        GL.GetShader(shader, ShaderParameter.CompileStatus, out int compiled);
        if (compiled == 0)
        {
            string log = GL.GetShaderInfoLog(shader);
            GL.DeleteShader(shader);
            throw new InvalidOperationException($" ✗ Eroare de compilare în {fileName}:\n{Explain(log, source)}");
        }
        return shader;
    }

    private static int Link(int vertex, int fragment)
    {
        int program = GL.CreateProgram();
        GL.AttachShader(program, vertex);
        GL.AttachShader(program, fragment);
        GL.LinkProgram(program);

        GL.DetachShader(program, vertex);
        GL.DetachShader(program, fragment);
        GL.DeleteShader(vertex);
        GL.DeleteShader(fragment);

        GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int linked);
        if (linked == 0)
        {
            string log = GL.GetProgramInfoLog(program);
            GL.DeleteProgram(program);
            throw new InvalidOperationException($" ✗ Eroare la legarea (link) programului:\n{log}");
        }
        return program;
    }

    private static readonly Regex LineNumber = new(@"\b\d+[:(](\d+)\b");

    private static string Explain(string log, string source)
    {
        string[] lines = source.Replace("\r\n", "\n").Split('\n');
        var result = new List<string>();
        foreach (string message in log.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            result.Add("   " + message.TrimEnd());
            Match match = LineNumber.Match(message);
            if (match.Success && int.TryParse(match.Groups[1].Value, out int n) && n >= 1 && n <= lines.Length)
            {
                result.Add($"   {n,4} | {lines[n - 1].Trim()}");
            }
        }
        return string.Join("\n", result);
    }

    private DateTime FilesTimestamp()
    {
        try
        {
            DateTime v = File.GetLastWriteTimeUtc(VertexPath), f = File.GetLastWriteTimeUtc(FragmentPath);
            return v > f ? v : f;
        }
        catch (IOException)
        {
            return _stamp;
        }
    }

    private const string FallbackVertex = @"#version 330 core
layout (location = 0) in vec3 aPosition;
uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
void main() { gl_Position = uProjection * uView * uModel * vec4(aPosition, 1.0); }";

    private const string FallbackFragment = @"#version 330 core
out vec4 FragColor;
void main()
{
    bool odd = mod(floor(gl_FragCoord.x / 8.0) + floor(gl_FragCoord.y / 8.0), 2.0) > 0.5;
    FragColor = odd ? vec4(1.0, 0.0, 1.0, 1.0) : vec4(0.25, 0.0, 0.25, 1.0);
}";

    public void Dispose()
    {
        GL.DeleteProgram(Handle);
    }
}
