using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using SculptingPro;
#endif

namespace SculptingPro
{
    [ExecuteInEditMode]
    [AddComponentMenu(SculptingPro_Preferences.ORGANISATION + SculptingPro_Preferences.PACKAGENAME + "SculptingPro Model")]
    /// <summary>
    /// Essential component for sculpting-ready meshes.
    /// 
    /// Written by Matej Vanco 2021
    /// https://matejvanco.com
    /// </summary>
    public class SculptingPro_Model : MonoBehaviour
    {
        /// <summary>
        /// Actual dynamic model data
        /// </summary>
        public SculptingPro_MeshUtilities.ModelData workingModelData;
        /// <summary>
        /// Stored model data for history purpose
        /// </summary>
        public SculptingPro_MeshUtilities.ModelData storedModelData;
        /// <summary>
        /// Initial model data which was the model born with
        /// </summary>
        public SculptingPro_MeshUtilities.ModelData initialModelData;

        public List<(Vector3[] v, int[] t, Vector3[] n, Vector2[] u, bool r)> historyRecords = new List<(Vector3[], int[], Vector3[], Vector2[], bool)>();

        public MeshFilter meshFilter;
        public MeshCollider meshCollider;

        public bool recalculateNormals = true;
        public float normalsAngle = 90.0f;
        public bool createNewReference = true;
        public bool allowSeams = true;

        private void Awake()
        {
            if (workingModelData != null && workingModelData.m_set) return;
            if (GetComponent<SculptingPro_ProceduralPrimitives>()) GetComponent<SculptingPro_ProceduralPrimitives>().model = this;

            //Remove any other collider
            Collider c = GetComponent<Collider>();
            if (c && !Application.isPlaying) DestroyImmediate(c);
            else if (c && Application.isPlaying) Destroy(c);

            recalculateNormals = SculptingPro_Preferences.pref_RecalculateNormalsAsDefault;
            createNewReference = SculptingPro_Preferences.pref_CreateNewReferenceAsDefault;

            RegisterModel(true);
        }

        /// <summary>
        /// Reset current model once again and register its initial data
        /// </summary>
        [ContextMenu("> Manual Reset")]
        public void ManuallyResetComponent()
        {
            workingModelData = null;
            Awake();
            RefreshMeshCollider();
        }

        //Model Register

        /// <summary>
        /// Initialize & register current model for successful sculpting (required method to make the sculpting work properly)
        /// </summary>
        /// <param name="includeInitialData">Include initial data - if enabled, the very initial data will be set</param>
        /// <param name="recalculateNormals">Recalculate normals automatically?</param>
        public void RegisterModel(bool includeInitialData = false)
        {
            workingModelData = new SculptingPro_MeshUtilities.ModelData();

            meshFilter = GetComponent<MeshFilter>();
            if (!meshFilter)
            {
                SculptingPro_Debug.Debug(this, "Object doesn't contain MeshFilter component. SculptingPro_Model will be destroyed", SculptingPro_Debug.DebugType.Error);
                DestroyImmediate(this);
                return;
            }

            if (createNewReference)
            {
                meshFilter.sharedMesh.name = "SculptingMesh" + Random.Range(999, 999999).ToString();
                SculptingPro_MeshUtilities.CreateNewMeshReference(meshFilter, true, this.recalculateNormals);
            }

            workingModelData.m_name = meshFilter.sharedMesh.name;
            workingModelData.m_vertices = meshFilter.sharedMesh.vertices;
            workingModelData.m_triangles = meshFilter.sharedMesh.triangles;
            workingModelData.m_normals = meshFilter.sharedMesh.normals;
            workingModelData.m_uvs = meshFilter.sharedMesh.uv;
            if (meshFilter.sharedMesh.uv2.Length > 0) workingModelData.m_uvs2 = meshFilter.sharedMesh.uv2;
            if (meshFilter.sharedMesh.uv3.Length > 0) workingModelData.m_uvs3 = meshFilter.sharedMesh.uv3;

            storedModelData = workingModelData.Copy(workingModelData);

            workingModelData.m_set = true;
            storedModelData.m_set = true;
            if(includeInitialData)
                initialModelData = storedModelData.Copy(storedModelData);

            //Register seams
            RegisterSeams(true);

            if (!GetComponent<MeshCollider>())
                meshCollider = gameObject.AddComponent<MeshCollider>();
            else if (!meshCollider) meshCollider = GetComponent<MeshCollider>();
        }

        /// <summary>
        /// Register vertex seams - While manipulating with mesh, the seams might run away and the mesh may open. If the field is enabled, the vertices will try to connect with neighbours (Takes more performance, but much better results)
        /// </summary>
        /// <param name="includeInitialData">Initialize very initial data?</param>
        public void RegisterSeams(bool includeInitialData = false)
        {
            if(!allowSeams)
            {
                workingModelData.m_seams = null;
                storedModelData.CopySeams(workingModelData.m_seams);
                initialModelData.CopySeams(workingModelData.m_seams);
                return;
            }

            if(workingModelData.m_vertices.Length > 20000)
            {
                if(Application.isPlaying)
                {
                    SculptingPro_Debug.Debug(this, "Unable to register vertex seams. The mesh has more than 20k vertices and it could rapidly influence the performance. Please process this action rather in editor.");
                    workingModelData.m_seams = null;
                    storedModelData.CopySeams(workingModelData.m_seams);
                    initialModelData.CopySeams(workingModelData.m_seams);
                    return;
                }
#if UNITY_EDITOR
                if (EditorUtility.DisplayDialog("Warning", "The mesh has more than 20k vertices and it could rapidly influence the editor performance for a while. Are you sure to register vertex seams? [If the object is planar, you can press 'No'. Seam-handler is useful with spatial meshes]", "Yes", "No") == false)
                {
                    workingModelData.m_seams = null;
                    storedModelData.CopySeams(workingModelData.m_seams);
                    initialModelData.CopySeams(workingModelData.m_seams);
                    return;
                }
#endif
            }

            List<Vector2Int> seams = new List<Vector2Int>();
            for (int i = 0; i < workingModelData.m_vertices.Length; i++)
            {
                bool contains = false;
                foreach (Vector2Int s in seams)
                {
                    if (i == s.x)
                    {
                        contains = true;
                        break;
                    }
                }
                if (contains) continue;
                for (int z = 0; z < workingModelData.m_vertices.Length; z++)
                {
                    if (i == z) continue;
                    if (workingModelData.m_vertices[i] == workingModelData.m_vertices[z])
                        seams.Add(new Vector2Int(i, z));
                }
            }
            workingModelData.m_seams = new Vector2Int[seams.Count];
            for (int i = 0; i < seams.Count; i++)
                workingModelData.m_seams[i] = seams[i];

            storedModelData.CopySeams(workingModelData.m_seams);
            if(includeInitialData)
                initialModelData.CopySeams(workingModelData.m_seams);
        }

        //History

        /// <summary>
        /// Record current mesh state to the history list
        /// </summary>
        /// <param name="deepHistory">If enabled - record vertices, triangles, normals, uvs</param>
        /// <param name="restore">Was the mesh restored? Record 'restore' action</param>
        public void RecordHistory(bool deepHistory = false, bool restore = false)
        {
            Vector3[] newVerts = new Vector3[workingModelData.m_vertices.Length];
            System.Array.Copy(workingModelData.m_vertices, newVerts, workingModelData.m_vertices.Length);
            if(deepHistory)
            {
                Vector3[] newNormals = new Vector3[workingModelData.m_normals.Length];
                System.Array.Copy(workingModelData.m_normals, newNormals, workingModelData.m_normals.Length);
                int[] newTris = new int[workingModelData.m_triangles.Length];
                System.Array.Copy(workingModelData.m_triangles, newTris, workingModelData.m_triangles.Length);
                Vector2[] newUvs = new Vector2[workingModelData.m_uvs.Length];
                System.Array.Copy(workingModelData.m_uvs, newUvs, workingModelData.m_uvs.Length);
                historyRecords.Add((newVerts, newTris, newNormals, newUvs, restore));
            }
            else
                historyRecords.Add((newVerts, null, null, null, false));

            if (historyRecords.Count > SculptingPro_Preferences.pref_MaxHistoryRecords)
                historyRecords.RemoveAt(0);
        }

        /// <summary>
        /// Make a step back in history list (if possible)
        /// </summary>
        public void UndoHistory()
        {
            if (historyRecords.Count == 0)
                return;
            bool register = false;
            if(historyRecords[historyRecords.Count - 1].t == null)
                workingModelData.m_vertices = historyRecords[historyRecords.Count - 1].v;
            else
            {
                int c = workingModelData.m_vertices.Length;
                workingModelData.m_triangles = historyRecords[historyRecords.Count - 1].t;
                workingModelData.m_vertices = historyRecords[historyRecords.Count - 1].v;
                workingModelData.m_normals = historyRecords[historyRecords.Count - 1].n;
                workingModelData.m_uvs = historyRecords[historyRecords.Count - 1].u;
                register = c != historyRecords[historyRecords.Count - 1].v.Length;
            }
            if (register)
            {
                RefreshEntireMesh(!historyRecords[historyRecords.Count - 1].r);
                RegisterModel();
            }
            else RefreshEntireMesh();

            historyRecords.RemoveAt(historyRecords.Count - 1);
        }

        /// <summary>
        /// Clear whole history list
        /// </summary>
        public void ClearHistory()
        {
            historyRecords = new List<(Vector3[] v, int[] t, Vector3[] n, Vector2[] u, bool r)>();
        }

        //Mesh Essentials

        /// <summary>
        /// Refresh current mesh vertices
        /// </summary>
        public void RefreshVertices()
        {
            meshFilter.sharedMesh.SetVertices(workingModelData.m_vertices);
        }

        /// <summary>
        /// Refresh current mesh normals
        /// </summary>
        /// <param name="forceRecalculateNormals">if enabled, the normals will be recalculated even the 'recalculateNormals' field is disabled</param>
        public void RefreshNormals(bool forceRecalculateNormals = false)
        {
            if (recalculateNormals || forceRecalculateNormals)
                meshFilter.sharedMesh.SetNormals(workingModelData.m_normals);
        }


        /// <summary>
        /// Recalculate current mesh bounds
        /// </summary>
        public void RecalculateBounds()
        {
            meshFilter.sharedMesh.RecalculateBounds();
        }

        /// <summary>
        /// Recalculate current mesh normals
        /// </summary>
        /// <param name="forceRecalculateNormals">if enabled, the normals will be recalculated even the 'recalculateNormals' field is disabled</param>
        public void RecalculateNormals(bool forceRecalculateNormals = false)
        {
            if (recalculateNormals || forceRecalculateNormals)
            {
                if (!SculptingPro_Preferences.pref_RecalculateNormalsOptimized)
                    SculptingPro_MeshUtilities.GeometryModification.AlternativeNormalCalculation.RecalculateNormals(meshFilter.sharedMesh, normalsAngle);
                else
                    meshFilter.sharedMesh.RecalculateNormals();
            }
        }


        /// <summary>
        /// Refresh entire mesh with triangles, uvs etc
        /// </summary>
        /// <param name="trisGoFirst">If enabled, triangles will be set before vertices</param>
        public void RefreshEntireMesh(bool trisGoFirst = true)
        {
            if (trisGoFirst) meshFilter.sharedMesh.SetTriangles(workingModelData.m_triangles, 0);
            RefreshVertices();
            if (!trisGoFirst) meshFilter.sharedMesh.SetTriangles(workingModelData.m_triangles, 0);

            if (meshFilter.sharedMesh.vertexCount == workingModelData.m_normals.Length)
                meshFilter.sharedMesh.SetNormals(workingModelData.m_normals);
            if(meshFilter.sharedMesh.vertexCount == workingModelData.m_uvs.Length)
                meshFilter.sharedMesh.SetUVs(0, workingModelData.m_uvs);
            if (workingModelData.m_uvs2 != null && meshFilter.sharedMesh.vertexCount == workingModelData.m_uvs2.Length && workingModelData.m_uvs2.Length > 0)
                meshFilter.sharedMesh.SetUVs(1, workingModelData.m_uvs2);
            if (workingModelData.m_uvs3 != null && meshFilter.sharedMesh.vertexCount == workingModelData.m_uvs3.Length && workingModelData.m_uvs3.Length > 0)
                meshFilter.sharedMesh.SetUVs(2, workingModelData.m_uvs3);
            RecalculateBounds();
            RecalculateNormals();
            RefreshMeshCollider();
        }

        /// <summary>
        /// Try to update the mesh collider
        /// </summary>
        public void RefreshMeshCollider()
        {
            if (meshCollider)
            {
                try
                {
                    meshCollider.sharedMesh = meshFilter.sharedMesh;
                }
                catch{}
            }
        }

        /// <summary>
        /// Restore current mesh status to its original/initial state
        /// </summary>
        public void RestoreOriginalMesh()
        {
            workingModelData = initialModelData.Copy(initialModelData);
            storedModelData = initialModelData.Copy(initialModelData);

            RefreshEntireMesh();
        }
    }
}

#if UNITY_EDITOR
namespace SculptingProEditor
{
    [CustomEditor(typeof(SculptingPro_Model))]
    public class SculptingPro_Model_Editor : SculptingPro_EditorUtilities
    {
        private SculptingPro_Model spm;

        private void OnEnable()
        {
            spm = (SculptingPro_Model)target;
        }

        public override void OnInspectorGUI()
        {
            S(5);
            Hb("The object is ready for sculpting");
            V();
            L("Vertices: " + spm.workingModelData.m_vertices.Length.ToString());
            if (spm.allowSeams)
            {
                if (spm.workingModelData.m_seams != null)
                    L("Seams: " + spm.workingModelData.m_seams.Length.ToString());
                else
                {
                    H(false);
                    L("Seams not available");
                    if (B("Register Seams"))
                        spm.RegisterSeams();
                    He();
                }
            }
            L("Triangles: " + spm.workingModelData.m_triangles.Length.ToString());
            L("Normals: " + spm.workingModelData.m_normals.Length.ToString());
            if(spm.workingModelData.m_uvs != null)
                L("UVs: " + spm.workingModelData.m_uvs.Length.ToString());
            Ve();
            S(5);
            H(false);
            DrawProperty("createNewReference", "Create New Reference", "If enabled, the object will create a new reference on every deep-mesh change. To keep the original mesh reference, go to 'Sculpting Pro Preferences' and disable Create New Reference");
            if (B("Create New Reference", 190))
            {
                if (EditorUtility.DisplayDialog("Question", "You are about to create a new mesh reference. All the history and shared mesh data will be removed from the current mesh. Are you sure?", "Yes", "No"))
                {
                    SculptingPro_MeshUtilities.CreateNewMeshReference(spm.meshFilter, true, spm.recalculateNormals);
                    spm.RegisterModel(true);
                }
            }
            He();
            H(false);
            DrawProperty("recalculateNormals", "Auto Recalculate Normals", "If enabled, the component will automatically recalculate normals. The performance might increase by disabling the field (So you can recalculate normals manually)");
            if (!SculptingPro_Preferences.pref_RecalculateNormalsOptimized)
            {
                float lw = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 40.0f;
                DrawProperty("normalsAngle", "Angle", "Smoothing angle of the normals. The lower the angle is, the flatter the surface evaluates");
                EditorGUIUtility.labelWidth = lw;
            }
            if (B("Recalculate Normals", 190))
                spm.RecalculateNormals(true);
            He();
            DrawProperty("allowSeams", "Allow Seams", "Allow automatic vertex-seams refresh. The performance might increase by disabling the field, but worse results may appear");
            S(5);
            GUI.color = SculptingPro_Preferences.COLOR_LOCKED;
            V();
            if (B("Sculpt This Mesh In Editor Scene"))
                SculptingPro_Editor.Enable();
            if(SculptingPro_Editor.editorRunning)
            {
                if (B("Exit Sculpting Editor"))
                    SculptingPro_Editor.Disable();
            }
            GUI.color = Color.white;
            if (B("Save Mesh To Assets"))
                SculptingPro_Editor.SaveMeshToAssets(spm.meshFilter);
            if (B("Restore Original Mesh"))
            {
                spm.RestoreOriginalMesh();
                spm.ClearHistory();
            }
            Ve();
        }
    }
}
#endif