using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using SculptingPro;
using UnityEditor;
#endif

namespace SculptingPro
{
    /// <summary>
    /// Collection of basic procedural primitives
    /// 
    /// Written by Matej Vanco 2021
    /// https://matejvanco.com
    /// </summary>
    [ExecuteInEditMode]
    public class SculptingPro_ProceduralPrimitives : MonoBehaviour
    {
        public enum ShapeType { Plane, Cube, Sphere, Torus };
        public ShapeType shapeType;
        public bool updateEveryFrame = true;
        public SculptingPro_Model model;

        //Plane params
        public float priv_planeLength = 1;
        public float priv_planeWidth = 1;
        [Range(2, 200)]
        public int priv_planeRes = 2;

        //Cube params
        public float priv_cubeLength = 1;
        public float priv_cubeWidth = 1;
        public float priv_cubeHeight = 1;
        [Range(2, 100)]
        public int priv_cubeRes = 2;

        //Sphere params
        public float priv_sphereRadius = 1f;
        [Range(3, 100)]
        public int priv_sphereSegments = 12;
        [Range(3, 100)]
        public int priv_sphereStacks = 18;
        [Range(0, 360)]
        public int priv_sphereHorizSlice = 360;
        [Range(0, 180)]
        public int priv_sphereVertSlide = 180;

        //Torus params
        public float priv_torusRadius0 = 1;
        public float priv_torusRadius1 = 0.3f;
        [Range(3, 220)]
        public int priv_torusSegments = 24;
        [Range(3, 220)]
        public int priv_torusSides = 18;

        private MeshFilter meshFilter;

        /// <summary>
        /// Generate new gameObject with procedural primitives component
        /// </summary>
#if UNITY_EDITOR
        [MenuItem("GameObject/3D Object" + SculptingPro_Preferences.PACKAGENAME + "/Procedural Primitives")]
#endif
        public static GameObject Generate()
        {
            GameObject newGM = new GameObject();
            newGM.AddComponent<MeshRenderer>();
            newGM.AddComponent<MeshFilter>();
            newGM.AddComponent<SculptingPro_ProceduralPrimitives>().ProcedShapes_Generate(ShapeType.Plane);
            newGM.name = "Procedural_Shape";
            Shader shad = null;
            shad = Shader.Find("Standard");

            Material mat = new Material(shad);
            newGM.GetComponent<Renderer>().material = mat;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Selection.activeGameObject = newGM.transform.gameObject;
                newGM.transform.position = SceneView.lastActiveSceneView.camera.transform.position + SceneView.lastActiveSceneView.camera.transform.forward * 3f;
            }
#endif
            return newGM;
        }

        private void Awake()
        {
            if (!meshFilter)
            {
                meshFilter = GetComponent<MeshFilter>();
                if (GetComponent<SculptingPro_Model>())
                    model = GetComponent<SculptingPro_Model>();
            }
        }

        private void Update()
        {
            if (!updateEveryFrame) return;
            if (model) return;

            ProcedShapes_Generate(shapeType);
        }

        /// <summary>
        /// Generate specific shape
        /// </summary>
        public void ProcedShapes_Generate(ShapeType shape)
        {
            shapeType = shape;
            switch (shape)
            {
                case ShapeType.Plane: GeneratePlane(priv_planeLength, priv_planeWidth, priv_planeRes); break;
                case ShapeType.Cube: GenerateCube(priv_cubeLength, priv_cubeWidth, priv_cubeHeight, priv_cubeRes); break;
                case ShapeType.Torus: GenerateTorus(priv_torusRadius0, priv_torusRadius1, priv_torusSegments, priv_torusSides); break;
                case ShapeType.Sphere: GenerateSphere(priv_sphereRadius, priv_sphereSegments, priv_sphereStacks, priv_sphereHorizSlice, priv_sphereVertSlide); break;
            }

            if (model)
            {
                model.RegisterModel(true);
                model.RefreshMeshCollider();
                model.ClearHistory();
            }
        }

        private void ReturnProceduralQuad(out Vector3[] vertices, out int[] triangles, out Vector3[] normals, out Vector2[] uvs, int side, int res, int off, float length = 1, float width = 1, float height = 1)
        {
            vertices = new Vector3[res * res];

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float pA = (float)y / (res - 1) - 0.5f;
                    float pB = (float)x / (res - 1) - 0.5f;
                    switch (side)
                    {
                        //Back
                        case 0: vertices[(x + (y * res))] = new Vector3(pB * width, pA * height, -length * 0.5f); break;
                        //Right
                        case 1: vertices[(x + (y * res))] = new Vector3(width * 0.5f, pA * height, pB * length); break;
                        //Front
                        case 2: vertices[(x + (y * res))] = new Vector3(pB * width, pA * height, length * 0.5f); break;
                        //Left
                        case 3: vertices[(x + (y * res))] = new Vector3(-width * 0.5f, pA * height, pB * length); break;
                        //Top
                        case 4: vertices[(x + (y * res))] = new Vector3(pB * width, height * 0.5f, pA * length); break;
                        //Bot
                        case 5: vertices[(x + (y * res))] = new Vector3(pB * width, -height * 0.5f, pA * length); break;
                        //Mid
                        case 6: vertices[(x + (y * res))] = new Vector3(pB * width, 0.0f, pA * length); break;
                    }
                }
            }

            int faces = ((int)Mathf.Pow(res - 1, 2));
            triangles = new int[faces * 6];
            int t = 0;
            for (int f = 0; f < faces; f++)
            {
                int i = (f % (res - 1) + ((f / (res - 1)) * res)) + off;
                triangles[t] = side == 2 || side == 3 || side == 5 ? i + res : i + 1;
                triangles[t + 1] = i;
                triangles[t + 2] = side == 2 || side == 3 || side == 5 ? i + 1 : i + res;

                triangles[t + 3] = side == 2 || side == 3 || side == 5 ? i + 1 : i + res;
                triangles[t + 4] = i + res + 1;
                triangles[t + 5] = side == 2 || side == 3 || side == 5 ? i + res : i + 1;
                t += 6;
            }

            normals = new Vector3[vertices.Length];
            for (int n = 0; n < normals.Length; n++)
            {
                switch (side)
                {
                    //Back
                    case 0: normals[n] = Vector3.back; break;
                    //Right
                    case 1: normals[n] = Vector3.right; break;
                    //Front
                    case 2: normals[n] = Vector3.forward; break;
                    //Left
                    case 3: normals[n] = Vector3.left; break;
                    //Top
                    case 4: normals[n] = Vector3.up; break;
                    //Bot
                    case 5: normals[n] = Vector3.down; break;

                    default: normals[n] = Vector3.up; break;
                }
            }

            uvs = new Vector2[vertices.Length];
            for (int v = 0; v < res; v++)
            {
                for (int u = 0; u < res; u++)
                    uvs[u + v * res] = new Vector2((float)u / (res - 1), (float)v / (res - 1));
            }
        }

        private void GeneratePlane(float length, float width, int res)
        {
            Mesh mesh = new Mesh();
            length = Mathf.Clamp(length, 0.01f, length);
            width = Mathf.Clamp(width, 0.01f, width);
            res = Mathf.Clamp(res, 2, res);

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector3> norms = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();

            ReturnProceduralQuad(out Vector3[] verts_back, out int[] tris_back, out Vector3[] norm_back, out Vector2[] uvs_back, 6, res, 0, length, width);
            verts.AddRange(verts_back);
            tris.AddRange(tris_back);
            norms.AddRange(norm_back);
            uvs.AddRange(uvs_back);

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateBounds();
            meshFilter.sharedMesh = mesh;
        }

        private void GenerateCube(float length, float width, float height, int res)
        {
            Mesh mesh = new Mesh();
            res = Mathf.Clamp(res, 1, res);

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector3> norms = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();

            ReturnProceduralQuad(out Vector3[] verts_back, out int[] tris_back, out Vector3[] norm_back, out Vector2[] uvs_back, 0, res, 0, length, width, height);
            verts.AddRange(verts_back);
            tris.AddRange(tris_back);
            norms.AddRange(norm_back);
            uvs.AddRange(uvs_back);
            ReturnProceduralQuad(out Vector3[] verts_right, out int[] tris_right, out Vector3[] norm_right, out Vector2[] uvs_right, 1, res, res * res, length, width, height);
            verts.AddRange(verts_right);
            tris.AddRange(tris_right);
            norms.AddRange(norm_right);
            uvs.AddRange(uvs_right);
            ReturnProceduralQuad(out Vector3[] verts_front, out int[] tris_front, out Vector3[] norm_front, out Vector2[] uvs_front, 2, res, (res * res) * 2, length, width, height);
            verts.AddRange(verts_front);
            tris.AddRange(tris_front);
            norms.AddRange(norm_front);
            uvs.AddRange(uvs_front);
            ReturnProceduralQuad(out Vector3[] verts_left, out int[] tris_left, out Vector3[] norm_left, out Vector2[] uvs_left, 3, res, (res * res) * 3, length, width, height);
            verts.AddRange(verts_left);
            tris.AddRange(tris_left);
            norms.AddRange(norm_left);
            uvs.AddRange(uvs_left);
            ReturnProceduralQuad(out Vector3[] verts_up, out int[] tris_up, out Vector3[] norm_up, out Vector2[] uvs_up, 4, res, (res * res) * 4, length, width, height);
            verts.AddRange(verts_up);
            tris.AddRange(tris_up);
            norms.AddRange(norm_up);
            uvs.AddRange(uvs_up);
            ReturnProceduralQuad(out Vector3[] verts_d, out int[] tris_d, out Vector3[] norm_d, out Vector2[] uvs_d, 5, res, (res * res) * 5, length, width, height);
            verts.AddRange(verts_d);
            tris.AddRange(tris_d);
            norms.AddRange(norm_d);
            uvs.AddRange(uvs_d);

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);

            mesh.RecalculateBounds();
            meshFilter.sharedMesh = mesh;
        }

        private void GenerateTorus(float radius0, float radius1, int segments, int sides)
        {
            Mesh mesh = new Mesh();

            radius0 = Mathf.Clamp(radius0, 0.01f, radius0);
            radius1 = Mathf.Clamp(radius1, 0.01f, radius1);
            segments = Mathf.Clamp(segments, 1, segments);
            sides = Mathf.Clamp(sides, 1, sides);

            Vector3[] vertices = new Vector3[(segments + 1) * (sides + 1)];
            float _2pi = Mathf.PI * 2f;
            for (int seg = 0; seg <= segments; seg++)
            {
                int currSeg = seg == segments ? 0 : seg;

                float t1 = (float)currSeg / segments * _2pi;
                Vector3 r1 = new Vector3(Mathf.Cos(t1) * radius0, 0f, Mathf.Sin(t1) * radius0);

                for (int side = 0; side <= sides; side++)
                {
                    int currSide = side == sides ? 0 : side;

                    float t2 = (float)currSide / sides * _2pi;
                    Vector3 r2 = Quaternion.AngleAxis(-t1 * Mathf.Rad2Deg, Vector3.up) * new Vector3(Mathf.Sin(t2) * radius1, Mathf.Cos(t2) * radius1);

                    vertices[side + seg * (sides + 1)] = r1 + r2;
                }
            }

            Vector3[] normals = new Vector3[vertices.Length];
            for (int seg = 0; seg <= segments; seg++)
            {
                int currSeg = seg == segments ? 0 : seg;

                float t1 = (float)currSeg / segments * _2pi;
                Vector3 r1 = new Vector3(Mathf.Cos(t1) * radius0, 0f, Mathf.Sin(t1) * radius0);

                for (int side = 0; side <= sides; side++)
                    normals[side + seg * (sides + 1)] = (vertices[side + seg * (sides + 1)] - r1).normalized;
            }

            Vector2[] uvs = new Vector2[vertices.Length];
            for (int seg = 0; seg <= segments; seg++)
                for (int side = 0; side <= sides; side++)
                    uvs[side + seg * (sides + 1)] = new Vector2((float)seg / segments, (float)side / sides);

            int nbFaces = vertices.Length;
            int nbTriangles = nbFaces * 2;
            int nbIndexes = nbTriangles * 3;
            int[] triangles = new int[nbIndexes];

            int i = 0;
            for (int seg = 0; seg <= segments; seg++)
            {
                for (int side = 0; side <= sides - 1; side++)
                {
                    int current = side + seg * (sides + 1);
                    int next = side + (seg < (segments) ? (seg + 1) * (sides + 1) : 0);

                    if (i < triangles.Length - 6)
                    {
                        triangles[i++] = current;
                        triangles[i++] = next;
                        triangles[i++] = next + 1;

                        triangles[i++] = current;
                        triangles[i++] = next + 1;
                        triangles[i++] = current + 1;
                    }
                }
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            meshFilter.sharedMesh = mesh;
        }

        private void GenerateSphere(float radius, int segments, int stacks, float slicesMax, float verticalMax)
        {
            Mesh m = new Mesh();

            if (segments < 3) segments = 3;
            if (stacks < 3) stacks = 3;

            int vertexCapacity = (segments + 1) * (stacks + 1);

            List<Vector3> vertices = new List<Vector3>(vertexCapacity);
            List<int> indices = new List<int>(segments * stacks * 6);
            List<Vector3> normals = new List<Vector3>(vertexCapacity);
            List<Vector2> uvs = new List<Vector2>(vertexCapacity);

            float stacksAngle = verticalMax * Mathf.Deg2Rad;
            float slicesAngle = slicesMax * Mathf.Deg2Rad;
            float phiStep = stacksAngle / stacks;
            float thetaStep = slicesAngle / segments;

            for (int i = 0; i <= stacks; ++i)
            {
                float phi = i * phiStep;

                for (int j = 0; j <= segments; ++j)
                {
                    float theta = j * thetaStep;

                    Vector3 position = new Vector3(radius * Mathf.Sin(phi) * Mathf.Cos(theta), radius * Mathf.Cos(phi), radius * Mathf.Sin(phi) * Mathf.Sin(theta));
                    vertices.Add(position);
                    normals.Add(position.normalized);
                    uvs.Add(new Vector2(theta / slicesAngle, 1f - phi / stacksAngle));
                }
            }

            int ringVertexCount = segments + 1;
            for (int i = 0; i < stacks; ++i)
            {
                for (int j = 0; j < segments; ++j)
                {
                    indices.Add(i * ringVertexCount + j);
                    indices.Add(i * ringVertexCount + j + 1);
                    indices.Add((i + 1) * ringVertexCount + j);

                    indices.Add((i + 1) * ringVertexCount + j);
                    indices.Add(i * ringVertexCount + j + 1);
                    indices.Add((i + 1) * ringVertexCount + j + 1);
                }
            }

            m.SetVertices(vertices);
            m.SetIndices(indices.ToArray(), MeshTopology.Triangles, 0);
            m.SetNormals(normals);
            m.SetUVs(0, uvs);
            m.RecalculateBounds();
            meshFilter.sharedMesh = m;
        }
    }
}

#if UNITY_EDITOR
namespace SculptingProEditor
{
    [CustomEditor(typeof(SculptingPro_ProceduralPrimitives))]
    public class SP_ProceduralPrimitives_Editor : SculptingPro_EditorUtilities
    {
        private SculptingPro_ProceduralPrimitives spps;

        private void OnEnable()
        {
            spps = (SculptingPro_ProceduralPrimitives)target;
        }

        public override void OnInspectorGUI()
        {
            S();
            V();
            V();
            DrawProperty("shapeType", "Shape Type");
            Ve();
            if (spps.model)
            {
                if (spps.updateEveryFrame)
                    spps.updateEveryFrame = false;
                Hb("The object contains SculptingPro_Model component which stores current mesh data. In this case, you have to update the mesh manually to prevent performance issues");
            }
            else
            {
                EditorGUI.indentLevel++;
                DrawProperty("updateEveryFrame", "Update Every Frame");
                EditorGUI.indentLevel--;
            }
            if (!spps.updateEveryFrame)
            {
                if (B("Update Mesh"))
                    spps.ProcedShapes_Generate(spps.shapeType);
            }
            Ve();
            S();
            V();
            switch (spps.shapeType)
            {
                case SculptingPro_ProceduralPrimitives.ShapeType.Plane:
                    DrawProperty("priv_planeWidth", "Width");
                    DrawProperty("priv_planeLength", "Length");
                    S(5);
                    DrawProperty("priv_planeRes", "Resolution");
                    break;

                case SculptingPro_ProceduralPrimitives.ShapeType.Cube:
                    DrawProperty("priv_cubeWidth", "Width");
                    DrawProperty("priv_cubeLength", "Length");
                    DrawProperty("priv_cubeHeight", "Height");
                    S(5);
                    DrawProperty("priv_cubeRes", "Resolution");
                    break;

                case SculptingPro_ProceduralPrimitives.ShapeType.Sphere:
                    DrawProperty("priv_sphereRadius", "Radius");
                    DrawProperty("priv_sphereSegments", "Segments");
                    DrawProperty("priv_sphereStacks", "Stacks");
                    S(5);
                    DrawProperty("priv_sphereHorizSlice", "Horizontal Slice");
                    DrawProperty("priv_sphereVertSlide", "Vertical Slice");
                    break;

                case SculptingPro_ProceduralPrimitives.ShapeType.Torus:
                    DrawProperty("priv_torusRadius0", "Radius - Length");
                    DrawProperty("priv_torusRadius1", "Radius - Size");
                    S(5);
                    DrawProperty("priv_torusSegments", "Count Of Segments");
                    DrawProperty("priv_torusSides", "Count Of Sides");
                    break;
            }
            Ve();
            S();
        }
    }
}
#endif