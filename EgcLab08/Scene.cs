using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Egc;

public abstract class Scene : IDisposable
{
    private readonly List<Mesh> _meshes = new();
    private readonly Dictionary<Mesh, (int Version, Mesh Lines)> _normalLines = new();
    private Shader _normalsShader = null!;

    public List<SceneObject> Objects { get; } = new();

    public List<Material> Materials { get; } = new();

    public Light Light { get; } = new();

    public bool ShowNormals { get; set; }
    public float NormalLength { get; set; } = 0.2f;

    protected OrbitCamera Camera { get; private set; } = null!;

    protected ShaderLibrary Shaders { get; private set; } = null!;

    protected Material Basic { get; private set; } = null!;

    public abstract string Name { get; }

    public Vector3 CameraPosition { get; protected set; } = new(0.0f, 6.0f, 12.0f);
    public Vector3 CameraTarget { get; protected set; } = Vector3.Zero;

    public virtual string Status => "";

    public virtual IEnumerable<string> ActionNames => Array.Empty<string>();

    public IEnumerable<UniformParam> Params => Materials.SelectMany(m => m.Params);

    public void Init(Input input, ShaderLibrary shaders, OrbitCamera camera)
    {
        Shaders = shaders;
        Camera = camera;
        Basic = new Material("bază", shaders.Get("basic.vert", "basic.frag"));
        _normalsShader = shaders.Get("normals.vert", "normals.frag");
        Load(input);
    }

    protected abstract void Load(Input input);

    public virtual void Update(float dt, Input input)
    {
        Light.Update(dt);
        foreach (SceneObject obj in Objects)
        {
            obj.Update(dt);
        }
    }

    public virtual void SetFrameUniforms(UniformSet frame)
    {
        frame.Set("uLightPos", Light.Position);
        frame.Set("uLightColor", Light.Color);
        frame.Set("uAttenuation", Light.Attenuation);
    }

    public virtual IEnumerable<string> Describe()
    {
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Lumina         : poziția ({Light.Position.X:0.0}, {Light.Position.Y:0.0}, {Light.Position.Z:0.0}), " +
                     $"rotire {(Light.Orbiting ? "pornită" : "oprită")}";
    }

    public void Draw(UniformSet frame)
    {
        Shader? active = null;
        foreach (bool transparentPass in new[] { false, true })
        {
            if (transparentPass)
            {
                GL.Enable(EnableCap.Blend);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                GL.DepthMask(false);
            }

            foreach (SceneObject obj in Objects)
            {
                if (obj.Mesh == null || !obj.Visible) continue;
                Material material = obj.Material ?? Basic;
                if (material.Transparent != transparentPass) continue;

                if (material.Shader != active)
                {
                    active = material.Shader;
                    active.Use();
                    frame.Apply(active);
                }
                material.Uniforms.Apply(active);
                Matrix4 model = obj.WorldMatrix;
                active.SetMatrix4("uModel", model);
                active.SetMatrix3("uNormalMatrix", NormalMatrix(model));
                active.SetColor("uTint", obj.Tint);
                obj.Mesh.Draw();
            }
        }
        GL.DepthMask(true);
        GL.Disable(EnableCap.Blend);

        if (ShowNormals) DrawNormals(frame);
    }

    public static Matrix3 NormalMatrix(Matrix4 model)
    {
        Matrix3 linear = new Matrix3(model);
        return Matrix3.Transpose(Matrix3.Invert(linear));
    }

    private void DrawNormals(UniformSet frame)
    {
        _normalsShader.Use();
        frame.Apply(_normalsShader);
        _normalsShader.SetFloat("uNormalLength", NormalLength);
        foreach (SceneObject obj in Objects)
        {
            if (obj.Mesh == null || !obj.Visible || !obj.ShowNormals || obj.Mesh.Primitive != PrimitiveType.Triangles) continue;

            if (!_normalLines.TryGetValue(obj.Mesh, out var entry) || entry.Version != obj.Mesh.Version)
            {
                entry.Lines?.Dispose();
                entry = (obj.Mesh.Version, Shapes.NormalLines(obj.Mesh));
                _normalLines[obj.Mesh] = entry;
            }
            Matrix4 model = obj.WorldMatrix;
            _normalsShader.SetMatrix4("uModel", model);
            _normalsShader.SetMatrix3("uNormalMatrix", NormalMatrix(model));
            entry.Lines.Draw();
        }
    }

    protected Mesh AddMesh(Mesh mesh)
    {
        _meshes.Add(mesh);
        return mesh;
    }

    protected Mesh ReplaceMesh(Mesh old, Mesh mesh)
    {
        foreach (SceneObject obj in Objects)
        {
            if (obj.Mesh == old) obj.Mesh = mesh;
        }
        if (_normalLines.Remove(old, out var entry)) entry.Lines.Dispose();
        _meshes.Remove(old);
        old.Dispose();
        return AddMesh(mesh);
    }

    protected Material AddMaterial(string name, string vertexFile, string fragmentFile)
    {
        var material = new Material(name, Shaders.Get(vertexFile, fragmentFile));
        Materials.Add(material);
        return material;
    }

    protected SceneObject AddObject(string name, Mesh? mesh, SceneObject? parent = null)
    {
        var obj = new SceneObject(name, mesh, parent);
        Objects.Add(obj);
        return obj;
    }

    protected SceneObject AddObject(string name, Mesh mesh, Material material)
    {
        SceneObject obj = AddObject(name, mesh);
        obj.Material = material;
        return obj;
    }

    public void Dispose()
    {
        foreach (Mesh mesh in _meshes)
        {
            mesh.Dispose();
        }
        foreach (var entry in _normalLines.Values)
        {
            entry.Lines.Dispose();
        }
        _meshes.Clear();
        _normalLines.Clear();
        Objects.Clear();
    }
}
