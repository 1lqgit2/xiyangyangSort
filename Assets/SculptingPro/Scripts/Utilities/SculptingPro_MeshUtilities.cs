using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SculptingPro
{
    /// <summary>
    /// Global mesh utilities ready for 3rd party operations
    /// 
    /// Written by Matej Vanco 2021
    /// https://matejvanco.com
    /// </summary>
    public class SculptingPro_MeshUtilities
    {
        public struct SculptingAttributes
        {
            public Vector3 worldPoint;
            public float radius;

            public Vector3 transPos;
            public Quaternion transRot;
            public Vector3 transScale;

            public bool includeWholeMesh;
        }

        /// <summary>
        /// Essential model data that every SculptingPro_Model uses
        /// </summary>
        [Serializable]
        public class ModelData
        {
            public bool m_set;
            public string m_name;
            public Vector3[] m_vertices;
            public Vector2Int[] m_seams;
            public int[] m_triangles;
            public Vector3[] m_normals;
            public Vector2[] m_uvs;
            public Vector2[] m_uvs2;
            public Vector2[] m_uvs3;
            //Max 3 uv sets

            public ModelData Copy(ModelData copy)
            {
                ModelData md = new ModelData();
                md.m_name = copy.m_name;
                md.m_vertices = new Vector3[copy.m_vertices.Length];
                md.m_triangles = new int[copy.m_triangles.Length];
                md.m_normals = new Vector3[copy.m_normals.Length];
                md.m_uvs = new Vector2[copy.m_uvs.Length];
                if (copy.m_uvs2 != null)
                    md.m_uvs2 = new Vector2[copy.m_uvs2.Length];
                if (copy.m_uvs3 != null)
                    md.m_uvs3 = new Vector2[copy.m_uvs3.Length];
                md.m_set = copy.m_set;

                Array.Copy(copy.m_vertices, md.m_vertices, copy.m_vertices.Length);
                md.CopySeams(copy.m_seams);
                Array.Copy(copy.m_triangles, md.m_triangles, copy.m_triangles.Length);
                Array.Copy(copy.m_normals, md.m_normals, copy.m_normals.Length);
                if (copy.m_uvs == null || copy.m_uvs.Length == 0)
                    SculptingPro_Debug.Debug(null, "UVs could not be initialized, because the mesh doesn't have any!", SculptingPro_Debug.DebugType.Information);
                else
                    Array.Copy(copy.m_uvs, md.m_uvs, copy.m_uvs.Length);
                if (copy.m_uvs2 != null)
                    Array.Copy(copy.m_uvs2, md.m_uvs2, copy.m_uvs2.Length);
                if (copy.m_uvs3 != null)
                    Array.Copy(copy.m_uvs3, md.m_uvs3, copy.m_uvs3.Length);
                return md;
            }

            /// <summary>
            /// External copy method for seams (called from model separately)
            /// </summary>
            public void CopySeams(Vector2Int[] seams)
            {
                if(seams == null)
                {
                    m_seams = null;
                    return;
                }
                m_seams = new Vector2Int[seams.Length];
                Array.Copy(seams, m_seams, seams.Length);
            }
        }

        //Geometry related

        /// <summary>
        /// Group of smoothing filter algorithms - Laplacian Filter & Humphrey's Filter
        /// </summary>
        public class SmoothingFilters
        {
            /// <summary>
            /// Laplacian filter algorithm of mesh smoothing
            /// </summary>
            public class LaplacianFilterAlgo
            {
                /// <summary>
                /// Returns smooth calculation of Laplacian method
                /// </summary>
                /// <param name="vertices">Input vertices</param>
                /// <param name="triangles">Input triangles</param>
                /// <param name="intensity">Smoothing multiplier</param>
                /// <returns>Returns list of calculated vertices</returns>
                public static Vector3[] LaplacianFilter(Vector3[] vertices, int[] triangles, float intensity)
                {
                    return LaplacianFilter(VertConnections.ReturnConnections(triangles), vertices, intensity, new SculptingAttributes() { includeWholeMesh = true });
                }

                /// <summary>
                /// Returns smooth calculation of Laplacian method, specifically built for sculpting attributes
                /// </summary>
                /// <param name="vertices">Input vertices</param>
                /// <param name="triangles">Input triangles</param>
                /// <param name="intensity">Smoothing multiplier</param>
                /// <param name="atr">Input sculpting attributes</param>
                /// <returns>Returns array of calculated vertices</returns>
                public static Vector3[] LaplacianFilter(Vector3[] vertices, int[] triangles, float intensity, SculptingAttributes atr)
                {
                    return LaplacianFilter(VertConnections.ReturnConnections(triangles), vertices, intensity, atr);
                }

                private static Vector3[] LaplacianFilter(Dictionary<int, VertConnections> network, Vector3[] origin, float intensity, SculptingAttributes atr)
                {
                    intensity = Mathf.Clamp01(intensity);
                    Vector3[] vertices = new Vector3[origin.Length];
                    for (int i = 0, n = origin.Length; i < n; i++)
                    {
                        if (!atr.includeWholeMesh)
                        {
                            if (Vector3.Distance(TransformPoint(atr.transPos, atr.transRot, atr.transScale, origin[i]), atr.worldPoint) > atr.radius)
                            {
                                vertices[i] = origin[i];
                                continue;
                            }
                        }

                        HashSet<int> connection = network[i].Connection;
                        Vector3 v = vertices[i];
                        foreach (int adj in connection) v += origin[adj];
                        vertices[i] = Vector3.Lerp(origin[i], (v / connection.Count), intensity * 0.15f);
                    }
                    return vertices;
                }

                public class VertConnections
                {
                    public HashSet<int> Connection { get; }
                    public VertConnections()
                    {
                        this.Connection = new HashSet<int>();
                    }

                    public void Connect(int to)
                    {
                        Connection.Add(to);
                    }
                    public static Dictionary<int, VertConnections> ReturnConnections(int[] triangles)
                    {
                        var table = new Dictionary<int, VertConnections>();
                        for (int i = 0, n = triangles.Length; i < n; i += 3) //n+3 (tris=3)
                        {
                            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                            if (!table.ContainsKey(a)) table.Add(a, new VertConnections());
                            if (!table.ContainsKey(b)) table.Add(b, new VertConnections());
                            if (!table.ContainsKey(c)) table.Add(c, new VertConnections());
                            table[a].Connect(b); table[a].Connect(c);
                            table[b].Connect(a); table[b].Connect(c);
                            table[c].Connect(a); table[c].Connect(b);
                        }
                        return table;
                    }
                }
            }

            /// <summary>
            /// Humphrey's [HC] filter algorithm of mesh smoothing
            /// </summary>
            public class HCFilterAlgo
            {
                /// <summary>
                /// Returns smooth calculation of HC Filter method, specifically built for sculpting attributes
                /// </summary>
                /// <returns>Returns calculated vertices</returns>
                public static Vector3[] HCFilter(Vector3[] inVerts, int[] inTris, SculptingAttributes atr, float intensity = 1)
                {
                    Vector3[] originalVerts = new Vector3[inVerts.Length];
                    Vector3[] workingVerts = GetWeightedVertices(inVerts, inTris, atr);
                    float alpha = 0.8f;
                    float beta = 0.94f;

                    for (int i = 0; i < workingVerts.Length; i++)
                    {
                        originalVerts[i].x = workingVerts[i].x - (alpha * inVerts[i].x + (1 - alpha) * inVerts[i].x);
                        originalVerts[i].y = workingVerts[i].y - (alpha * inVerts[i].y + (1 - alpha) * inVerts[i].y);
                        originalVerts[i].z = workingVerts[i].z - (alpha * inVerts[i].z + (1 - alpha) * inVerts[i].z);
                    }

                    float dx;
                    float dy;
                    float dz;

                    for (int j = 0; j < originalVerts.Length; j++)
                    {
                        Vector3 v0 = TransformPoint(atr.transPos, atr.transRot, atr.transScale, originalVerts[j]);
                        Vector3 v1 = atr.worldPoint;
                        if (Vector3.Distance(v0, v1) > atr.radius)
                            continue;

                        List<int> AdjIndex = FindAdjTris(inVerts, inTris, inVerts[j], atr);

                        dx = 0.0f;
                        dy = 0.0f;
                        dz = 0.0f;

                        for (int k = 0; k < AdjIndex.Count; k++)
                        {
                            dx += originalVerts[AdjIndex[k]].x;
                            dy += originalVerts[AdjIndex[k]].y;
                            dz += originalVerts[AdjIndex[k]].z;
                        }

                        Vector3 vvert = workingVerts[j];
                        vvert.x -= beta * originalVerts[j].x + ((1 - beta) / AdjIndex.Count) * dx;
                        vvert.y -= beta * originalVerts[j].y + ((1 - beta) / AdjIndex.Count) * dy;
                        vvert.z -= beta * originalVerts[j].z + ((1 - beta) / AdjIndex.Count) * dz;
                        workingVerts[j] = Vector3.Lerp(workingVerts[j], vvert, Mathf.Clamp01(intensity));
                    }
                    return workingVerts;
                }

                /// <summary>
                /// Returns smooth calculation of HC Filter method
                /// </summary>
                /// <returns>Returns calculated vertices</returns>
                public static Vector3[] HCFilter(Vector3[] inVerts, int[] inTris, float intensity = 1)
                {
                    Vector3[] originalVerts = new Vector3[inVerts.Length];
                    Vector3[] workingVerts = GetWeightedVertices(inVerts, inTris, new SculptingAttributes() { includeWholeMesh = true });
                    float alpha = 0.8f;
                    float beta = 0.94f;

                    for (int i = 0; i < workingVerts.Length; i++)
                    {
                        originalVerts[i].x = workingVerts[i].x - (alpha * inVerts[i].x + (1 - alpha) * inVerts[i].x);
                        originalVerts[i].y = workingVerts[i].y - (alpha * inVerts[i].y + (1 - alpha) * inVerts[i].y);
                        originalVerts[i].z = workingVerts[i].z - (alpha * inVerts[i].z + (1 - alpha) * inVerts[i].z);
                    }

                    float dx;
                    float dy;
                    float dz;

                    for (int j = 0; j < originalVerts.Length; j++)
                    {
                        List<int> AdjIndex = FindAdjTris(inVerts, inTris, inVerts[j], new SculptingAttributes() { includeWholeMesh = true });

                        dx = 0.0f;
                        dy = 0.0f;
                        dz = 0.0f;

                        for (int k = 0; k < AdjIndex.Count; k++)
                        {
                            dx += originalVerts[AdjIndex[k]].x;
                            dy += originalVerts[AdjIndex[k]].y;
                            dz += originalVerts[AdjIndex[k]].z;
                        }

                        Vector3 vvert = workingVerts[j];
                        vvert.x -= beta * originalVerts[j].x + ((1 - beta) / AdjIndex.Count) * dx;
                        vvert.y -= beta * originalVerts[j].y + ((1 - beta) / AdjIndex.Count) * dy;
                        vvert.z -= beta * originalVerts[j].z + ((1 - beta) / AdjIndex.Count) * dz;
                        workingVerts[j] = Vector3.Lerp(workingVerts[j], vvert, Mathf.Clamp01(intensity));
                    }
                    return workingVerts;
                }

                private static Vector3[] GetWeightedVertices(Vector3[] sv, int[] t, SculptingAttributes atr)
                {
                    Vector3[] verts = new Vector3[sv.Length];

                    float dx;
                    float dy;
                    float dz;

                    for (int vi = 0; vi < sv.Length; vi++)
                    {
                        if (!atr.includeWholeMesh)
                        {
                            Vector3 v0 = TransformPoint(atr.transPos, atr.transRot, atr.transScale, sv[vi]);
                            Vector3 v1 = atr.worldPoint;
                            if (Vector3.Distance(v0, v1) > atr.radius)
                            { verts[vi] = sv[vi]; continue; }
                        }

                        List<Vector3> adjVerts = FindAdjVerts(sv, t, sv[vi], atr);

                        if (adjVerts.Count == 0) continue;

                        dx = 0.0f;
                        dy = 0.0f;
                        dz = 0.0f;

                        for (int j = 0; j < adjVerts.Count; j++)
                        {
                            dx += adjVerts[j].x;
                            dy += adjVerts[j].y;
                            dz += adjVerts[j].z;
                        }

                        verts[vi].x = dx / adjVerts.Count;
                        verts[vi].y = dy / adjVerts.Count;
                        verts[vi].z = dz / adjVerts.Count;
                    }

                    return verts;
                }

                private static List<Vector3> FindAdjVerts(Vector3[] v, int[] t, Vector3 vertex, SculptingAttributes atr)
                {
                    List<Vector3> Vertex = new List<Vector3>();
                    HashSet<int> FaceCreator = new HashSet<int>();
                    int FaceLength = 0;

                    for (int i = 0; i < v.Length; i++)
                    {
                        if (!atr.includeWholeMesh)
                        {
                            Vector3 v0 = TransformPoint(atr.transPos, atr.transRot, atr.transScale, v[i]);
                            Vector3 v1 = atr.worldPoint;
                            if (Vector3.Distance(v0, v1) > atr.radius)
                            { continue; }
                        }

                        if (Mathf.Approximately(vertex.x, v[i].x) &&
                            Mathf.Approximately(vertex.y, v[i].y) &&
                            Mathf.Approximately(vertex.z, v[i].z))
                        {
                            int v1;
                            int v2;
                            bool marker;

                            for (int k = 0; k < t.Length; k = k + 3)
                            {
                                if (FaceCreator.Contains(k) == false)
                                {
                                    v1 = 0;
                                    v2 = 0;
                                    marker = false;

                                    if (i == t[k])
                                    {
                                        v1 = t[k + 1];
                                        v2 = t[k + 2];
                                        marker = true;
                                    }

                                    if (i == t[k + 1])
                                    {
                                        v1 = t[k];
                                        v2 = t[k + 2];
                                        marker = true;
                                    }

                                    if (i == t[k + 2])
                                    {
                                        v1 = t[k];
                                        v2 = t[k + 1];
                                        marker = true;
                                    }

                                    FaceLength++;
                                    if (marker)
                                    {
                                        FaceCreator.Add(k);
                                        if (DVertExist(Vertex, v[v1]) == false) Vertex.Add(v[v1]);
                                        if (DVertExist(Vertex, v[v2]) == false) Vertex.Add(v[v2]);
                                    }
                                }
                            }
                        }
                    }

                    return Vertex;
                }
                private static List<int> FindAdjTris(Vector3[] v, int[] t, Vector3 vertex, SculptingAttributes atr)
                {
                    List<int> AdjIndex = new List<int>();
                    List<Vector3> AdjVertex = new List<Vector3>();
                    HashSet<int> AdjFace = new HashSet<int>();
                    int FaceLength = 0;

                    for (int i = 0; i < v.Length; i++)
                    {
                        if (!atr.includeWholeMesh)
                        {
                            Vector3 v0 = TransformPoint(atr.transPos, atr.transRot, atr.transScale, v[i]);
                            Vector3 v1 = atr.worldPoint;
                            if (Vector3.Distance(v0, v1) > atr.radius)
                            { continue; }
                        }

                        if (Mathf.Approximately(vertex.x, v[i].x) &&
                            Mathf.Approximately(vertex.y, v[i].y) &&
                            Mathf.Approximately(vertex.z, v[i].z))
                        {
                            int v1;
                            int v2;
                            bool marker;

                            for (int k = 0; k < t.Length; k = k + 3)
                                if (AdjFace.Contains(k) == false)
                                {
                                    v1 = 0;
                                    v2 = 0;
                                    marker = false;

                                    if (i == t[k])
                                    {
                                        v1 = t[k + 1];
                                        v2 = t[k + 2];
                                        marker = true;
                                    }

                                    if (i == t[k + 1])
                                    {
                                        v1 = t[k];
                                        v2 = t[k + 2];
                                        marker = true;
                                    }

                                    if (i == t[k + 2])
                                    {
                                        v1 = t[k];
                                        v2 = t[k + 1];
                                        marker = true;
                                    }

                                    FaceLength++;
                                    if (marker)
                                    {
                                        AdjFace.Add(k);

                                        if (DVertExist(AdjVertex, v[v1]) == false)
                                        {
                                            AdjVertex.Add(v[v1]);
                                            AdjIndex.Add(v1);
                                        }

                                        if (DVertExist(AdjVertex, v[v2]) == false)
                                        {
                                            AdjVertex.Add(v[v2]);
                                            AdjIndex.Add(v2);
                                        }
                                    }
                                }
                        }
                    }

                    return AdjIndex;
                }

                private static bool DVertExist(List<Vector3> adjVert, Vector3 v)
                {
                    for (int i = 0; i < adjVert.Count; i++)
                    {
                        if (Mathf.Approximately(adjVert[i].x, v.x) && Mathf.Approximately(adjVert[i].y, v.y) && Mathf.Approximately(adjVert[i].z, v.z)) return true;
                    }
                    return false;
                }
            }
        }

        /// <summary>
        /// Group of essential geometry algorithms - subdivision, vertex flip & seam closing
        /// </summary>
        public class GeometryModification
        {
            /// <summary>
            /// Geometry subdivision class
            /// </summary>
            public class VertexSubdivision
            {
                private static List<Vector3> vertices;
                private static List<Vector3> normals;
                private static List<Color> colors;
                private static List<Vector2> uv;
                private static List<Vector2> uv2;
                private static List<Vector2> uv3;

                private static List<int> indices;
                private static Dictionary<uint, int> newVerts;

                /// <summary>
                /// Main subdivision method - increases count of vertices on the mesh
                /// </summary>
                public static void Subdivide(Mesh mesh)
                {
                    newVerts = new Dictionary<uint, int>();

                    vertices = new List<Vector3>(mesh.vertices);
                    normals = new List<Vector3>(mesh.normals);
                    colors = new List<Color>(mesh.colors);
                    uv = new List<Vector2>(mesh.uv);
                    uv2 = new List<Vector2>(mesh.uv2);
                    uv3 = new List<Vector2>(mesh.uv3);
                    indices = new List<int>();

                    int[] triangles = mesh.triangles;
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        int i1 = triangles[i + 0];
                        int i2 = triangles[i + 1];
                        int i3 = triangles[i + 2];

                        int a = GetNewVertex4(i1, i2);
                        int b = GetNewVertex4(i2, i3);
                        int c = GetNewVertex4(i3, i1);
                        indices.Add(i1); indices.Add(a); indices.Add(c);
                        indices.Add(i2); indices.Add(b); indices.Add(a);
                        indices.Add(i3); indices.Add(c); indices.Add(b);
                        indices.Add(a); indices.Add(b); indices.Add(c); // center triangle
                    }
                    if (vertices.Count > 90000)
                    {
                        SculptingPro_Debug.Debug(null, "The Subdivision couldn't be proceeded due to Unity mesh limitations. The mesh [" + vertices.Count + "] would have more than 90k vertices");
                        return;
                    }

                    mesh.vertices = vertices.ToArray();
                    if (normals.Count > 0)
                        mesh.normals = normals.ToArray();
                    if (colors.Count > 0)
                        mesh.colors = colors.ToArray();
                    if (uv.Count > 0)
                        mesh.uv = uv.ToArray();
                    if (uv2.Count > 0)
                        mesh.uv2 = uv2.ToArray();
                    if (uv3.Count > 0)
                        mesh.uv3 = uv3.ToArray();

                    mesh.triangles = indices.ToArray();
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    mesh.RecalculateTangents();

                    vertices = null;
                    normals = null;
                    colors = null;
                    uv = null;
                    uv2 = null;
                    uv3 = null;
                    indices = null;
                }

                private static int GetNewVertex4(int i1, int i2)
                {
                    int newIndex = vertices.Count;
                    uint t1 = ((uint)i1 << 16) | (uint)i2;
                    uint t2 = ((uint)i2 << 16) | (uint)i1;
                    if (newVerts.ContainsKey(t2))
                        return newVerts[t2];
                    if (newVerts.ContainsKey(t1))
                        return newVerts[t1];

                    newVerts.Add(t1, newIndex);

                    vertices.Add((vertices[i1] + vertices[i2]) * 0.5f);
                    if (normals.Count > 0)
                        normals.Add((normals[i1] + normals[i2]).normalized);
                    if (colors.Count > 0)
                        colors.Add((colors[i1] + colors[i2]) * 0.5f);
                    if (uv.Count > 0)
                        uv.Add((uv[i1] + uv[i2]) * 0.5f);
                    if (uv2.Count > 0)
                        uv2.Add((uv2[i1] + uv2[i2]) * 0.5f);
                    if (uv3.Count > 0)
                        uv3.Add((uv3[i1] + uv3[i2]) * 0.5f);

                    return newIndex;
                }
            }

            /// <summary>
            /// Mesh flip method by reversing triangles
            /// </summary>
            /// <returns>Returns complete reversed triangles</returns>
            public static int[] FlipMesh(int[] tris)
            {
                return tris.Reverse().ToArray();
            }

            /// <summary>
            /// Try to close open seams by specific vertices & distance
            /// </summary>
            /// <returns>Returns try-closed seams of the vertices</returns>
            public static Vector3[] TryCloseSeams(Vector3[] vertices, float lookingDistance = 0.01f, bool viaThread = false)
            {
                if(vertices.Length > 7500 && !viaThread)
                {
                    SculptingPro_Debug.Debug(null, "The input vertice count is higher than maximum recommended (7k). The 'TryCloseSeams' method will be terminated");
                    return vertices;
                }
                Vector3[] verts = new Vector3[vertices.Length];
                Array.Copy(vertices, verts, verts.Length);

                for (int i = 0; i < verts.Length; i++)
                {
                    for (int x = 0; x < vertices.Length; x++)
                    {
                        if (verts[i] == vertices[x]) continue;
                        if ((verts[i] - vertices[x]).magnitude < lookingDistance)
                            verts[i] = vertices[x];
                    }
                }
                return verts;
            }

            /// <summary>
            /// Alternative normal recalculation based on threshold and angles
            /// </summary>
            public class AlternativeNormalCalculation
            {
                public struct NormalData
                {
                    public Vector3[] vertices;
                    public int[] triangles;
                    public Vector3[] normals;
                }

                /// <summary>
                /// Recalculate the normals in alternative way - requires specific angle and threshold. 90 degrees is a default, smooth value. Use 0 degrees for flat smoothing.
                /// </summary>
                public static void RecalculateNormals(Mesh mesh, float angle = 90)
                {
                    NormalData nd = new NormalData() { normals = mesh.normals, triangles = mesh.triangles, vertices = mesh.vertices };
                    mesh.normals = RecalculateNormals(nd, angle);
                }

                /// <summary>
                /// Recalculate the normals in alternative way - requires specific angle and threshold. 90 degrees is a default, smooth value. Use 0 degrees for flat smoothing.
                /// </summary>
                public static Vector3[] RecalculateNormals(NormalData nd, float angle = 90)
                {
                    float cosineThreshold = Mathf.Cos(angle * Mathf.Deg2Rad);

                    Vector3[] vertices = nd.vertices;
                    Vector3[] normals = new Vector3[vertices.Length];
                    int[] triangles = nd.triangles;

                    Vector3[][] triNormals = new Vector3[1][];
                    Dictionary<VertexKey, List<VertexEntry>> dictionary = new Dictionary<VertexKey, List<VertexEntry>>(vertices.Length);

                    triNormals[0] = new Vector3[triangles.Length / 3];

                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        int i1 = triangles[i];
                        int i2 = triangles[i + 1];
                        int i3 = triangles[i + 2];

                        Vector3 p1 = vertices[i2] - vertices[i1];
                        Vector3 p2 = vertices[i3] - vertices[i1];
                        Vector3 normal = Vector3.Cross(p1, p2).normalized;
                        int triIndex = i / 3;
                        triNormals[0][triIndex] = normal;

                        VertexKey key;

                        if (!dictionary.TryGetValue(key = new VertexKey(vertices[i1]), out List<VertexEntry> entry))
                        {
                            entry = new List<VertexEntry>(4);
                            dictionary.Add(key, entry);
                        }
                        entry.Add(new VertexEntry(0, triIndex, i1));

                        if (!dictionary.TryGetValue(key = new VertexKey(vertices[i2]), out entry))
                        {
                            entry = new List<VertexEntry>();
                            dictionary.Add(key, entry);
                        }
                        entry.Add(new VertexEntry(0, triIndex, i2));

                        if (!dictionary.TryGetValue(key = new VertexKey(vertices[i3]), out entry))
                        {
                            entry = new List<VertexEntry>();
                            dictionary.Add(key, entry);
                        }
                        entry.Add(new VertexEntry(0, triIndex, i3));
                    }

                    foreach (var vertList in dictionary.Values)
                    {
                        for (int i = 0; i < vertList.Count; ++i)
                        {
                            Vector3 sum = new Vector3();
                            VertexEntry lhsEntry = vertList[i];

                            for (int j = 0; j < vertList.Count; ++j)
                            {
                                VertexEntry rhsEntry = vertList[j];
                                if (lhsEntry.VertexIndex == rhsEntry.VertexIndex)
                                    sum += triNormals[rhsEntry.MeshIndex][rhsEntry.TriangleIndex];
                                else
                                {
                                    // The dot product is the cosine of the angle between the two triangles.
                                    // A larger cosine means a smaller angle.
                                    var dot = Vector3.Dot(
                                        triNormals[lhsEntry.MeshIndex][lhsEntry.TriangleIndex],
                                        triNormals[rhsEntry.MeshIndex][rhsEntry.TriangleIndex]);
                                    if (dot >= cosineThreshold)
                                    {
                                        sum += triNormals[rhsEntry.MeshIndex][rhsEntry.TriangleIndex];
                                    }
                                }
                            }
                            normals[lhsEntry.VertexIndex] = sum.normalized;
                        }
                    }

                    return normals;
                }

                private struct VertexKey
                {
                    private readonly long _x;
                    private readonly long _y;
                    private readonly long _z;

                    // Change this if you require a different precision.
                    private const int Tolerance = 100000;

                    // Magic FNV values. Do not change these.
                    private const long FNV32Init = 0x811c9dc5;
                    private const long FNV32Prime = 0x01000193;

                    public VertexKey(Vector3 position)
                    {
                        _x = (long)(Mathf.Round(position.x * Tolerance));
                        _y = (long)(Mathf.Round(position.y * Tolerance));
                        _z = (long)(Mathf.Round(position.z * Tolerance));
                    }

                    public override bool Equals(object obj)
                    {
                        var key = (VertexKey)obj;
                        return _x == key._x && _y == key._y && _z == key._z;
                    }

                    public override int GetHashCode()
                    {
                        long rv = FNV32Init;
                        rv ^= _x;
                        rv *= FNV32Prime;
                        rv ^= _y;
                        rv *= FNV32Prime;
                        rv ^= _z;
                        rv *= FNV32Prime;
                        return rv.GetHashCode();
                    }
                }

                private struct VertexEntry
                {
                    public int MeshIndex;
                    public int TriangleIndex;
                    public int VertexIndex;

                    public VertexEntry(int meshIndex, int triIndex, int vertIndex)
                    {
                        MeshIndex = meshIndex;
                        TriangleIndex = triIndex;
                        VertexIndex = vertIndex;
                    }
                }
            }
        }       

        //Abstracts

        /// <summary>
        /// Procedural perlin noise generation
        /// Big thanks to Clark for huge research and resources
        /// </summary>
        public class Perlin
        {
            private const int B = 0x100;
            private const int BM = 0xff;
            private const int N = 0x1000;

            private readonly int[] p = new int[B + B + 2];
            private readonly float[,] g3 = new float[B + B + 2, 3];
            private readonly float[,] g2 = new float[B + B + 2, 2];
            private readonly float[] g1 = new float[B + B + 2];

            /// <summary>
            /// Simplest noise generation
            /// </summary>
            public float Noise(float arg)
            {
                int bx0, bx1;
                float rx0, rx1, sx, u, v;
                Setup(arg, out bx0, out bx1, out rx0, out rx1);

                sx = Scurve(rx0);
                u = rx0 * g1[p[bx0]];
                v = rx1 * g1[p[bx1]];

                return (Lerp(sx, u, v));
            }

            /// <summary>
            /// 2D noise generation
            /// </summary>
            public float Noise(float x, float y)
            {
                int bx0, bx1, by0, by1, b00, b10, b01, b11;
                float rx0, rx1, ry0, ry1, sx, sy, a, b, u, v;
                int i, j;

                Setup(x, out bx0, out bx1, out rx0, out rx1);
                Setup(y, out by0, out by1, out ry0, out ry1);

                i = p[bx0];
                j = p[bx1];

                b00 = p[i + by0];
                b10 = p[j + by0];
                b01 = p[i + by1];
                b11 = p[j + by1];

                sx = Scurve(rx0);
                sy = Scurve(ry0);

                u = At2(rx0, ry0, g2[b00, 0], g2[b00, 1]);
                v = At2(rx1, ry0, g2[b10, 0], g2[b10, 1]);
                a = Lerp(sx, u, v);

                u = At2(rx0, ry1, g2[b01, 0], g2[b01, 1]);
                v = At2(rx1, ry1, g2[b11, 0], g2[b11, 1]);
                b = Lerp(sx, u, v);

                return Lerp(sy, a, b);
            }

            /// <summary>
            /// 3D noise generation
            /// </summary>
            public float Noise(float x, float y, float z)
            {
                int bx0, bx1, by0, by1, bz0, bz1, b00, b10, b01, b11;
                float rx0, rx1, ry0, ry1, rz0, rz1, sy, sz, a, b, c, d, t, u, v;
                int i, j;

                Setup(x, out bx0, out bx1, out rx0, out rx1);
                Setup(y, out by0, out by1, out ry0, out ry1);
                Setup(z, out bz0, out bz1, out rz0, out rz1);

                i = p[bx0];
                j = p[bx1];

                b00 = p[i + by0];
                b10 = p[j + by0];
                b01 = p[i + by1];
                b11 = p[j + by1];

                t = Scurve(rx0);
                sy = Scurve(ry0);
                sz = Scurve(rz0);

                u = At3(rx0, ry0, rz0, g3[b00 + bz0, 0], g3[b00 + bz0, 1], g3[b00 + bz0, 2]);
                v = At3(rx1, ry0, rz0, g3[b10 + bz0, 0], g3[b10 + bz0, 1], g3[b10 + bz0, 2]);
                a = Lerp(t, u, v);

                u = At3(rx0, ry1, rz0, g3[b01 + bz0, 0], g3[b01 + bz0, 1], g3[b01 + bz0, 2]);
                v = At3(rx1, ry1, rz0, g3[b11 + bz0, 0], g3[b11 + bz0, 1], g3[b11 + bz0, 2]);
                b = Lerp(t, u, v);

                c = Lerp(sy, a, b);

                u = At3(rx0, ry0, rz1, g3[b00 + bz1, 0], g3[b00 + bz1, 2], g3[b00 + bz1, 2]);
                v = At3(rx1, ry0, rz1, g3[b10 + bz1, 0], g3[b10 + bz1, 1], g3[b10 + bz1, 2]);
                a = Lerp(t, u, v);

                u = At3(rx0, ry1, rz1, g3[b01 + bz1, 0], g3[b01 + bz1, 1], g3[b01 + bz1, 2]);
                v = At3(rx1, ry1, rz1, g3[b11 + bz1, 0], g3[b11 + bz1, 1], g3[b11 + bz1, 2]);
                b = Lerp(t, u, v);

                d = Lerp(sy, a, b);

                return Lerp(sz, c, d);
            }

            private float Scurve(float t)
            {
                return t * t * (3.0F - 2.0F * t);
            }

            private float Lerp(float t, float a, float b)
            {
                return a + t * (b - a);
            }

            private void Setup(float value, out int b0, out int b1, out float r0, out float r1)
            {
                float t = value + N;
                b0 = ((int)t) & BM;
                b1 = (b0 + 1) & BM;
                r0 = t - (int)t;
                r1 = r0 - 1.0F;
            }

            private float At2(float rx, float ry, float x, float y) { return rx * x + ry * y; }
            private float At3(float rx, float ry, float rz, float x, float y, float z) { return rx * x + ry * y + rz * z; }         

            private void Normalize2(ref float x, ref float y)
            {
                float s;
                s = (float)Math.Sqrt(x * x + y * y);
                x = y / s;
                y = y / s;
            }

            private void Normalize3(ref float x, ref float y, ref float z)
            {
                float s;
                s = (float)Math.Sqrt(x * x + y * y + z * z);
                x = y / s;
                y = y / s;
                z = z / s;
            }

            public Perlin()
            {
                int i, j, k;
                System.Random rnd = new System.Random();

                for (i = 0; i < B; i++)
                {
                    p[i] = i;
                    g1[i] = (float)(rnd.Next(B + B) - B) / B;

                    for (j = 0; j < 2; j++)
                        g2[i, j] = (float)(rnd.Next(B + B) - B) / B;
                    Normalize2(ref g2[i, 0], ref g2[i, 1]);

                    for (j = 0; j < 3; j++)
                        g3[i, j] = (float)(rnd.Next(B + B) - B) / B;

                    Normalize3(ref g3[i, 0], ref g3[i, 1], ref g3[i, 2]);
                }

                while (--i != 0)
                {
                    k = p[i];
                    p[i] = p[j = rnd.Next(B)];
                    p[j] = k;
                }

                for (i = 0; i < B + 2; i++)
                {
                    p[B + i] = p[i];
                    g1[B + i] = g1[i];
                    for (j = 0; j < 2; j++)
                        g2[B + i, j] = g2[i, j];
                    for (j = 0; j < 3; j++)
                        g3[B + i, j] = g3[i, j];
                }
            }
        }

        private static readonly System.Random interRand = new System.Random();
        /// <summary>
        /// Returns random number between minimum & maximum
        /// </summary>
        public static double GetRandomNumber(double minimum, double maximum)
        {
            return interRand.NextDouble() * (maximum - minimum) + minimum;
        }

        //Mesh-Specifics related

        /// <summary>
        /// Create brand new mesh reference, returns new mesh
        /// </summary>
        /// <param name="entryMesh">Mesh entry</param>
        /// <returns>Returns brand new mesh reference with all refreshed attributes</returns>
        public static Mesh CreateNewMeshReference(Mesh entryMesh, bool recalculateBounds = true, bool recalculateNormals = true, bool recalculateTangents = true)
        {
            Mesh newMesh = new Mesh();
            newMesh.name = entryMesh.name;
            newMesh.indexFormat = entryMesh.indexFormat;
            newMesh.vertices = entryMesh.vertices;
            newMesh.triangles = entryMesh.triangles;
            newMesh.tangents = entryMesh.tangents;
            newMesh.normals = entryMesh.normals;
            newMesh.bounds = entryMesh.bounds;
            newMesh.colors = entryMesh.colors;
            newMesh.uv = entryMesh.uv;
            newMesh.uv2 = entryMesh.uv2;
            newMesh.uv3 = entryMesh.uv3;
            newMesh.uv4 = entryMesh.uv4;
            newMesh.uv5 = entryMesh.uv5;
            newMesh.uv6 = entryMesh.uv6;
            newMesh.uv7 = entryMesh.uv7;
            newMesh.uv8 = entryMesh.uv8;
            newMesh.subMeshCount = entryMesh.subMeshCount;
            newMesh.MarkDynamic();

            if (recalculateTangents) newMesh.RecalculateTangents();
            if (recalculateNormals) GeometryModification.AlternativeNormalCalculation.RecalculateNormals(newMesh);
            if (recalculateBounds) newMesh.RecalculateBounds();

            return newMesh;
        }

        /// <summary>
        /// Create brand new mesh reference, does some additional work (if shared mesh exists)
        /// </summary>
        public static void CreateNewMeshReference(MeshFilter entryMeshFilter, bool recalculateBounds = true, bool recalculateNormals = true, bool recalculateTangents = true)
        {
            if (entryMeshFilter == null)
            {
                SculptingPro_Debug.Debug(null, "Creating a new mesh reference was unsuccessful. The object entry was empty!");
                return;
            }
            if (entryMeshFilter.sharedMesh == null)
            {
                SculptingPro_Debug.Debug(null, "Creating a new mesh reference of object " + entryMeshFilter.name + " was unsuccessful. The shared mesh was empty!");
                return;
            }
            entryMeshFilter.sharedMesh = CreateNewMeshReference(entryMeshFilter.sharedMesh, recalculateBounds, recalculateNormals, recalculateTangents);
        }
                
        //Global matrix calculations

        /// <summary>
        /// Convert point from local space to world space
        /// </summary>
        public static Vector3 TransformPoint(Vector3 WorldPos, Quaternion WorldRot, Vector3 WorldScale, Vector3 Point)
		{
			var localToWorldMatrix = Matrix4x4.TRS(WorldPos, WorldRot, WorldScale);
			return localToWorldMatrix.MultiplyPoint3x4(Point);
		}

        /// <summary>
        /// Convert point from local space to world space by specified model
        /// </summary>
        public static Vector3 TransformPoint(SculptingPro_Thread.SculptingInputData.TransformModelData m, Vector3 Point)
        {
            var localToWorldMatrix = Matrix4x4.TRS(m.pos, m.rot, m.sca);
            return localToWorldMatrix.MultiplyPoint3x4(Point);
        }

        /// <summary>
        /// Convert point from world space to local space
        /// </summary>
        public static Vector3 TransformPointInverse(Vector3 WorldPos, Quaternion WorldRot, Vector3 WorldScale, Vector3 Point)
		{
			var localToWorldMatrix = Matrix4x4.TRS(WorldPos, WorldRot, WorldScale).inverse;
			return localToWorldMatrix.MultiplyPoint3x4(Point);
		}

        /// <summary>
        /// Convert point from world space to local space by specified model
        /// </summary>
        public static Vector3 TransformPointInverse(SculptingPro_Thread.SculptingInputData.TransformModelData m, Vector3 Point)
        {
            var localToWorldMatrix = Matrix4x4.TRS(m.pos, m.rot, m.sca).inverse;
            return localToWorldMatrix.MultiplyPoint3x4(Point);
        }

        /// <summary>
        /// Convert point direction from local space to world space
        /// </summary>
        public static Vector3 TransformDirection(Vector3 WorldPos, Quaternion WorldRot, Vector3 WorldScale, Vector3 Point)
		{
			var localToWorldMatrix = Matrix4x4.TRS(WorldPos, WorldRot, WorldScale);
			return localToWorldMatrix.MultiplyVector(Point);
		}

        /// <summary>
        /// Convert point direction from local space to world space by specified model
        /// </summary>
        public static Vector3 TransformDirection(SculptingPro_Thread.SculptingInputData.TransformModelData m, Vector3 Point)
        {
            var localToWorldMatrix = Matrix4x4.TRS(m.pos, m.rot, m.sca);
            return localToWorldMatrix.MultiplyVector(Point);
        }

        /// <summary>
        /// Custom linear interpolation between A to B
        /// </summary>
        public static Vector3 CustomLerp(Vector3 a, Vector3 b, float t)
		{
			return ((1 - t) * a + t * b);
		}
	}
}