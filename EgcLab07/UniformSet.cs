using OpenTK.Mathematics;

namespace Egc;

public sealed class UniformSet
{
    private readonly Dictionary<string, object> _values = new();
    private static readonly HashSet<Type> Unsupported = new();

    public void Set(string name, float value) => _values[name] = value;
    public void Set(string name, int value) => _values[name] = value;
    public void Set(string name, bool value) => _values[name] = value;
    public void Set(string name, Vector2 value) => _values[name] = value;
    public void Set(string name, Vector3 value) => _values[name] = value;
    public void Set(string name, Color4 value) => _values[name] = value;
    public void Set(string name, Matrix4 value) => _values[name] = value;

    public T Get<T>(string name) => _values.TryGetValue(name, out object? v) && v is T t ? t : default!;

    public bool Contains(string name) => _values.ContainsKey(name);

    public IEnumerable<KeyValuePair<string, object>> Values => _values;

    public void Apply(Shader shader)
    {
        foreach ((string name, object value) in _values)
        {
            switch (value)
            {
                case float f:
                    shader.SetFloat(name, f);
                    break;
                case int i:
                    shader.SetInt(name, i);
                    break;
                case Color4 c:
                    shader.SetColor(name, c);
                    break;
                case Matrix4 m:
                    shader.SetMatrix4(name, m);
                    break;
                case Vector2 v2:
                    shader.SetVector2(name, v2);
                    break;
                case Vector3 v3:
                    shader.SetVector3(name, v3);
                    break;
                case bool b:
                    shader.SetInt(name, b ? 1 : 0);
                    break;
                default:
                    if (Unsupported.Add(value.GetType()))
                    {
                        ConsolePanel.PrintMessage($"UniformSet.Apply: tipul {value.GetType().Name} nu este tratat ({name})");
                    }
                    break;
            }
        }
    }

    public static string Format(object value) => value switch
    {
        float f => f.ToString("0.###"),
        bool b => b ? "true" : "false",
        Vector2 v => $"({v.X:0.##}, {v.Y:0.##})",
        Vector3 v => $"({v.X:0.##}, {v.Y:0.##}, {v.Z:0.##})",
        Color4 c => $"({c.R:0.##}, {c.G:0.##}, {c.B:0.##}, {c.A:0.##})",
        Matrix4 => "mat4",
        _ => value.ToString() ?? "",
    };
}
