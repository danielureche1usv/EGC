using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Egc;

public sealed class Mesh : IDisposable
{
    public const int FloatsPerVertex = 11;

    public const int PositionOffset = 0;
    public const int ColorOffset = 3;
    public const int UVOffset = 6;
    public const int NormalOffset = 8;

    public float[] Vertices { get; }

    public uint[] Indices { get; }

    public PrimitiveType Primitive { get; set; }

    public int VertexCount => Vertices.Length / FloatsPerVertex;

    public int TriangleCount => Primitive == PrimitiveType.Triangles ? Indices.Length / 3 : 0;

    public int Version { get; private set; }

    private readonly int _vao;
    private readonly int _vbo;
    private readonly int _ebo;

    public Mesh(float[] vertices, uint[] indices, PrimitiveType primitive = PrimitiveType.Triangles)
    {
        if (vertices.Length % FloatsPerVertex != 0)
        {
            throw new ArgumentException($"Lungimea tabloului de vârfuri trebuie să fie multiplu de {FloatsPerVertex}.");
        }

        Vertices = vertices;
        Indices = indices;
        Primitive = primitive;

        _vao = GL.GenVertexArray();
        _vbo = GL.GenBuffer();
        _ebo = GL.GenBuffer();

        GL.BindVertexArray(_vao);

        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, Vertices.Length * sizeof(float),
                      Vertices, BufferUsageHint.DynamicDraw);

        GL.BindBuffer(BufferTarget.ElementArrayBuffer, _ebo);
        GL.BufferData(BufferTarget.ElementArrayBuffer, Indices.Length * sizeof(uint),
                      Indices, BufferUsageHint.StaticDraw);

        int stride = FloatsPerVertex * sizeof(float);
        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, PositionOffset * sizeof(float));
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, ColorOffset * sizeof(float));
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, stride, UVOffset * sizeof(float));
        GL.EnableVertexAttribArray(2);
        GL.VertexAttribPointer(3, 3, VertexAttribPointerType.Float, false, stride, NormalOffset * sizeof(float));
        GL.EnableVertexAttribArray(3);

        GL.BindVertexArray(0);
        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
    }

    public Vector3 GetPosition(int vertex)
    {
        int i = vertex * FloatsPerVertex + PositionOffset;
        return new Vector3(Vertices[i], Vertices[i + 1], Vertices[i + 2]);
    }

    public Vector3 GetNormal(int vertex)
    {
        int i = vertex * FloatsPerVertex + NormalOffset;
        return new Vector3(Vertices[i], Vertices[i + 1], Vertices[i + 2]);
    }

    public void SetNormal(int vertex, Vector3 normal)
    {
        int i = vertex * FloatsPerVertex + NormalOffset;
        Vertices[i] = normal.X;
        Vertices[i + 1] = normal.Y;
        Vertices[i + 2] = normal.Z;
    }

    public void SetColor(int vertex, float r, float g, float b)
    {
        int i = vertex * FloatsPerVertex + ColorOffset;
        Vertices[i] = r;
        Vertices[i + 1] = g;
        Vertices[i + 2] = b;
    }

    public void ComputeNormals()
    {
        if (Primitive != PrimitiveType.Triangles) return;

        var normals = new Vector3[VertexCount];
        for (int t = 0; t + 2 < Indices.Length; t += 3)
        {
            int a = (int)Indices[t], b = (int)Indices[t + 1], c = (int)Indices[t + 2];
            Vector3 pa = GetPosition(a), pb = GetPosition(b), pc = GetPosition(c);
            Vector3 face = Vector3.Cross(pb - pa, pc - pa);
            normals[a] += face;
            normals[b] += face;
            normals[c] += face;
        }

        for (int v = 0; v < VertexCount; v++)
        {
            float length = normals[v].Length;
            SetNormal(v, length > 1e-8f ? normals[v] / length : Vector3.UnitY);
        }

        UpdateVertices();
    }

    public void UpdateVertices()
    {
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero,
                         Vertices.Length * sizeof(float), Vertices);
        Version++;
    }

    public void Draw()
    {
        GL.BindVertexArray(_vao);
        GL.DrawElements(Primitive, Indices.Length, DrawElementsType.UnsignedInt, 0);
    }

    public void Dispose()
    {
        GL.DeleteBuffer(_vbo);
        GL.DeleteBuffer(_ebo);
        GL.DeleteVertexArray(_vao);
    }
}
