using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using SculptingPro;
#endif

namespace SculptingPro
{
    [AddComponentMenu(SculptingPro_Preferences.ORGANISATION + SculptingPro_Preferences.PACKAGENAME + "SculptingPro Realtime")]
    /// <summary>
    /// Full solution of sculpting at runtime only.
    /// 
    /// Written by Matej Vanco 2021
    /// https://matejvanco.com
    /// </summary>
    public class SculptingPro_Realtime : MonoBehaviour
    {
        public SculptingPro_Thread.SculptingInputData sid;

        #region Essential variables

        //Very essentials
        public enum TargetPlatform { PC, Mobile, VR };
        public TargetPlatform targetPlatform = TargetPlatform.PC;

        public bool customSculpting = false;
        public bool useMultithreading = true;

        public Camera mainCamera; //PC/Mobile
        public Transform mainController; //VR

        //Visual params - brush
        public Transform targetBrush;
        private GameObject targetBrushRenderer;

        //Raycast conditions
        public LayerMask allowedLayers = ~0;
        public string allowedTag = "";
        public bool ignoreUI = false;
        public float rayDistance = 10; //VR
        public bool raycastFromCursor = true;

        //Locked sculpting params
        public bool lockedSculpting = false;
        public SculptingPro_Model lockedModelTarget;

        //Advanced - seams
        public bool tryAutoCloseSeams = true;

        #endregion

        #region Private variables

        private bool casting = false;
        private bool historyRecorded = false;
        private bool alreadyGrabbing = false;

        #endregion

        private void Awake()
        {
            if (!Application.isPlaying) 
                return;

            if (customSculpting)
            {
                SPR_CheckThread(false);
                return;
            }

            if (!targetBrush)
            {
                SculptingPro_Debug.Debug(this, "Target brush object is missing. Please assign target brush field", SculptingPro_Debug.DebugType.Error);
                this.enabled = false;
                return;
            }
            targetBrushRenderer = targetBrush.gameObject;


            if (targetPlatform == TargetPlatform.VR)
            {
                if (!mainController)
                {
                    SculptingPro_Debug.Debug(this, "Target controller object is missing. Please assign target controller field", SculptingPro_Debug.DebugType.Error);
                    this.enabled = false;
                    return;
                }
            }
            else
            {
                if (!mainCamera)
                {
                    SculptingPro_Debug.Debug(this, "Main camera object is missing. Please assign main camera field", SculptingPro_Debug.DebugType.Error);
                    this.enabled = false;
                    return;
                }
            }

            if(lockedSculpting && !lockedModelTarget)
            {
                SculptingPro_Debug.Debug(this, "Model target object is missing. Please assign model target field to work with 'locked sculpting' feature", SculptingPro_Debug.DebugType.Error);
                this.enabled = false;
                return;
            }

            SPR_CheckThread(false);
        }

        private void Update()
        {
            if (!customSculpting)
                SPR_ProcessRaycast();
        }

        //Method macro - SPR = SculptingProRealtime

        /// <summary>
        /// Process raycast logic
        /// </summary>
        private void SPR_ProcessRaycast()
        {
            if (!alreadyGrabbing)
            {
                Ray r;
                if (targetPlatform == TargetPlatform.VR)
                    r = new Ray(mainController.position, mainController.forward);
                else
                {
                    if(raycastFromCursor)
                        r = mainCamera.ScreenPointToRay(Input.mousePosition);
                    else
                        r = new Ray(mainCamera.transform.position, mainCamera.transform.forward);
                }

                targetBrush.localScale = Vector3.one * (sid.radius * 2);

                if (!ignoreUI && UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                {
                    SPR_RefreshBrushData(false);
                    return;
                }

                if (Physics.Raycast(r, out RaycastHit hit, targetPlatform == TargetPlatform.VR ? rayDistance : Mathf.Infinity, allowedLayers))
                {
                    if (hit.collider)
                    {
                        if(!string.IsNullOrEmpty(allowedTag) && !hit.collider.CompareTag(allowedTag))
                        {
                            SPR_RefreshBrushData(false);
                            return;
                        }

                        SculptingPro_Model spm = hit.collider.GetComponent<SculptingPro_Model>();
                        if (spm)
                        {
                            if (lockedSculpting && lockedModelTarget != spm)
                            {
                                SPR_RefreshBrushData(false);
                                return;
                            }

                            SPR_RefreshBrushData(true);

                            targetBrush.position = hit.point;
                            targetBrush.rotation = Quaternion.FromToRotation(-Vector3.forward, hit.normal);

                            sid.modelInput = spm;

                            sid.worldPoint = hit.point;
                            sid.normalVector = hit.normal;
                            sid.modelTransformData = new SculptingPro_Thread.SculptingInputData.TransformModelData() { pos = spm.transform.position, rot = spm.transform.rotation, sca = spm.transform.localScale };
                        }
                        else SPR_RefreshBrushData(false);
                    }
                    else SPR_RefreshBrushData(false);
                }
                else SPR_RefreshBrushData(false);
            }

            //Grabbing is a separated feature
            if (sid.addParams.brushState == SculptingPro_Thread.BrushState.Grab && sid.keepRefreshing && sid.modelInput)
            {
                if (!alreadyGrabbing) alreadyGrabbing = true;

                targetBrush.position = sid.worldPoint;
                targetBrush.rotation = Quaternion.FromToRotation(-Vector3.forward, sid.normalVector);
                bool vr = targetPlatform == TargetPlatform.VR;
                if (!vr)
                    sid.addParams.grabDirection = mainCamera.transform.TransformDirection(new Vector3(Input.mousePosition.x - sid.addParams.grabOrigin.x, Input.mousePosition.y - sid.addParams.grabOrigin.y, 0));
                else
                    sid.addParams.grabDirection = ((mainController.position + mainController.forward) - sid.addParams.grabOrigin) * 400.0f;

                if (SculptingPro_Thread.Instance != null)
                {
                    sid.keepRefreshing = true;
                    SculptingPro_Thread.Instance.SP_PassData(sid);
                }
            }
        }

        /// <summary>
        /// Refresh current brush data (hide/show brush + additional function)
        /// </summary>
        private void SPR_RefreshBrushData(bool status)
        {
            casting = status;
            if (targetBrushRenderer != null && targetBrushRenderer.activeSelf != status)
                targetBrushRenderer.SetActive(status);

            if (!status && sid.keepRefreshing)
            {
                alreadyGrabbing = false;
                historyRecorded = false;
                sid.keepRefreshing = false;
                if (SculptingPro_Thread.Instance)
                {
                    if(useMultithreading)
                        SculptingPro_Thread.Instance.SP_PassData(sid);
                    else
                    {
                        SculptingPro_Thread.Instance.SP_ProcessVertices(sid);
                        sid.modelInput.RefreshVertices();
                        sid.modelInput.RecalculateBounds();
                        if (SculptingPro_Preferences.pref_RecalculateNormalsOptimized)
                            sid.modelInput.RecalculateNormals();
                        else
                            sid.modelInput.RefreshNormals();
                    }    
                }
            }
        }

        /// <summary>
        /// Essential SculptingThread checker - checks if SculptingPro_Thread object exists in the scene
        /// </summary>
        /// <param name="destroy">Destroy thread? If possible</param>
        private void SPR_CheckThread(bool destroy)
        {
            if (destroy)
            {
                if (SculptingPro_Thread.Instance != null)
                    Destroy(SculptingPro_Thread.Instance.gameObject);
                SculptingPro_Thread[] spt = FindObjectsOfType<SculptingPro_Thread>();
                if (spt != null && spt.Length >= 1)
                {
                    for (int i = spt.Length - 1; i >= 0; i--)
                        Destroy(spt[i].gameObject);
                }
            }
            else
            {
                if (!SculptingPro_Thread.Instance) new GameObject().AddComponent<SculptingPro_Thread>();
                SculptingPro_Thread.Instance.useMultithreading = useMultithreading;
                SculptingPro_Thread.Instance.SP_CheckThread(true);
            }
        }

        #region Public methods

        //Essential methods to make the magic happen

        /// <summary>
        /// Do sculpting by specified settings on this object
        /// </summary>
        public void SPR_OnProcessSculpting()
        {
            if (!sid.modelInput) return;
            if (!casting && !alreadyGrabbing)
            {
                SPR_OnStopSculpting();
                return;
            }

            if (SculptingPro_Thread.Instance != null)
            {
                if (!historyRecorded)
                {
                    historyRecorded = true;
                    sid.modelInput.RecordHistory();
                    bool vr = targetPlatform == TargetPlatform.VR;
                    if (vr)
                        sid.addParams.grabOrigin = mainController.position + mainController.forward;
                    else
                        sid.addParams.grabOrigin = new Vector3(Input.mousePosition.x, Input.mousePosition.y, 0);
                }

                sid.autoCloseSeams = tryAutoCloseSeams;
                sid.keepRefreshing = true;
                if (useMultithreading)
                    SculptingPro_Thread.Instance.SP_PassData(sid);
                else
                {
                    SculptingPro_Thread.Instance.SP_ProcessVertices(sid);
                    sid.modelInput.RefreshVertices();
                    sid.modelInput.RecalculateBounds();
                    if (SculptingPro_Preferences.pref_RecalculateNormalsOptimized)
                        sid.modelInput.RecalculateNormals();
                    else
                        sid.modelInput.RefreshNormals();
                }
            }
            else SculptingPro_Debug.Debug(this, "SculptingPro_Thread is missing!", SculptingPro_Debug.DebugType.Error);
        }

        /// <summary>
        /// Stop sculpting (used mostly on 'MouseUp' event) - releases & refreshes required components when user stops sculpting
        /// </summary>
        public void SPR_OnStopSculpting()
        {
            if (!casting) return;

            if (sid.modelInput)
            {
                sid.modelInput.RefreshMeshCollider();
                if (!SculptingPro_Preferences.pref_RecalculateNormalsOptimized && sid.modelInput && sid.modelInput.workingModelData.m_normals.Length >= 10000)
                    sid.modelInput.workingModelData.m_normals = SculptingPro_MeshUtilities.GeometryModification.AlternativeNormalCalculation.RecalculateNormals(new SculptingPro_MeshUtilities.GeometryModification.AlternativeNormalCalculation.NormalData()
                    {
                        vertices = sid.modelInput.workingModelData.m_vertices,
                        triangles = sid.modelInput.workingModelData.m_triangles,
                        normals = sid.modelInput.workingModelData.m_normals
                    }, sid.modelInput.normalsAngle);

                if (SculptingPro_Thread.Instance)
                    SculptingPro_Thread.Instance.SP_RecordGlobalHistory(sid.modelInput);
            }
            if(customSculpting)
                casting = false;
            SPR_RefreshBrushData(false);
        }

        /// <summary>
        /// Do custom sculpting by specified settings in the method brackets (Raise/Lower brush feature only)
        /// </summary>
        /// <param name="targetModel">Target model object</param>
        /// <param name="worldPoint">World point</param>
        /// <param name="worldNormal">World normal vector (mostly hit.normal)</param>
        /// <param name="raiseBrush">Raise brush feature or lower?</param>
        /// <param name="radius">Sculpting radius</param>
        /// <param name="intensity">Sculpting intensity</param>
        /// <param name="recordToHistory">Record current mesh data to history?</param>
        public void SPR_OnCustomSculpting(SculptingPro_Model targetModel, Vector3 worldPoint, Vector3 worldNormal, bool raiseBrush, float radius, float intensity, bool recordToHistory = true)
        {
            if (SculptingPro_Thread.Instance == null)
            {
                SculptingPro_Debug.Debug(this, "SculptingPro_Thread doesn't exist in the current scene!", SculptingPro_Debug.DebugType.Error);
                return;
            }
            sid = new SculptingPro_Thread.SculptingInputData();
            casting = true;
            sid.addParams.brushState = raiseBrush ? SculptingPro_Thread.BrushState.Raise : SculptingPro_Thread.BrushState.Lower;
            sid.modelInput = targetModel;
            sid.autoCloseSeams = tryAutoCloseSeams;

            sid.worldPoint = worldPoint;
            sid.normalVector = worldNormal;
            sid.modelTransformData = new SculptingPro_Thread.SculptingInputData.TransformModelData() { pos = targetModel.transform.position, rot = targetModel.transform.rotation, sca = targetModel.transform.localScale };

            sid.radius = radius;
            sid.intensity = intensity;
            if(recordToHistory)
                sid.modelInput.RecordHistory();

            sid.keepRefreshing = true;
            if (useMultithreading)
                SculptingPro_Thread.Instance.SP_PassData(sid);
            else
            {
                SculptingPro_Thread.Instance.SP_ProcessVertices(sid);
                sid.modelInput.RefreshVertices();
                sid.modelInput.RecalculateBounds();
                if (SculptingPro_Preferences.pref_RecalculateNormalsOptimized)
                    sid.modelInput.RecalculateNormals();
                else
                    sid.modelInput.RefreshNormals();
            }
        }

        /// <summary>
        /// Do custom sculpting by specified settings in the method backets (Completely custom 'SculptingInputData')
        /// </summary>
        /// <param name="sidData">Brand new sculpting input data</param>
        /// <param name="recordToHistory">Record current mesh data to history?</param>
        public void SPR_OnCustomSculpting(SculptingPro_Thread.SculptingInputData sidData, bool recordToHistory = true)
        {
            if (SculptingPro_Thread.Instance == null)
            {
                SculptingPro_Debug.Debug(this, "SculptingPro_Thread doesn't exist in the current scene!", SculptingPro_Debug.DebugType.Error);
                return;
            }
            casting = true;
            sid = sidData;
            if (recordToHistory)
                sid.modelInput.RecordHistory();

            sid.keepRefreshing = true;
            if (useMultithreading)
                SculptingPro_Thread.Instance.SP_PassData(sid);
            else
            {
                SculptingPro_Thread.Instance.SP_ProcessVertices(sid);
                sid.modelInput.RefreshVertices();
                sid.modelInput.RecalculateBounds();
                if (SculptingPro_Preferences.pref_RecalculateNormalsOptimized)
                    sid.modelInput.RecalculateNormals();
                else
                    sid.modelInput.RefreshNormals();
            }
        }

        /// <summary>
        /// Enable or Disable sculpting and overall script (safe way)
        /// </summary>
        public void SPR_OnEnableDisableSculpting(bool v)
        {
            targetBrushRenderer.SetActive(v);
            this.enabled = v;
        }

        //Essential variable-changing methods

        /// <summary>
        /// Change sculpting radius by custom value
        /// </summary>
        public void SPR_ChangeRadius(float v)
        {
            sid.radius = v;
        }

        /// <summary>
        /// Change sculpting radius by custom value
        /// </summary>
        public void SPR_ChangeRadius(UnityEngine.UI.Slider v)
        {
            sid.radius = v.value;
        }

        /// <summary>
        /// Add sculpting radius by custom value
        /// </summary>
        public void SPR_ChangeRadius_Add(float addVal)
        {
            sid.radius += addVal;
        }

        /// <summary>
        /// Subtract sculpting radius by custom value
        /// </summary>
        public void SPR_ChangeRadius_Sub(float subVal)
        {
            sid.radius -= subVal;
            if (sid.radius <= 0) sid.radius = 0;
        }

        /// <summary>
        /// Change sculpting intensity by custom value
        /// </summary>
        public void SPR_ChangeIntensity(float v)
        {
            sid.intensity = v;
        }

        /// <summary>
        /// Change sculpting intensity by custom value
        /// </summary>
        public void SPR_ChangeIntensity(UnityEngine.UI.Slider v)
        {
            sid.intensity = v.value;
        }

        /// <summary>
        /// Add sculpting Intensity by custom value
        /// </summary>
        public void SPR_ChangeIntensity_Add(float addVal)
        {
            sid.intensity += addVal;
        }

        /// <summary>
        /// Subtract sculpting Intensity by custom value
        /// </summary>
        public void SPR_ChangeIntensity_Sub(float subVal)
        {
            sid.intensity -= subVal;
            if (sid.intensity <= 0) sid.intensity = 0;
        }

        /// <summary>
        /// Change sculpting brush state by existing option
        /// </summary>
        /// <param name="v">None = 0, Raise = 1, Lower = 2, Revert = 3, Grab = 4, Noise = 5, Smooth = 6, Stylize = 7</param>
        public void SPR_ChangeBrushState(int v)
        {
            sid.addParams.brushState = (SculptingPro_Thread.BrushState)v;
        }

        //Advanced variable-changing methods (sculpting type, noise, smoothing...)

        /// <summary>
        /// Change sculpting type by existing option
        /// </summary>
        /// <param name="v">VertexNormal = 0, VertexDirection = 1, SurfaceNormal = 2, CustomDirection = 3, CustomObjectForwardDirection = 4</param>
        public void SPR_ChangeSculptingType(int v)
        {
            sid.addParams.sculptType = (SculptingPro_Thread.SculptType)v;
        }

        /// <summary>
        /// Change noise direction by existing option
        /// </summary>
        /// <param name="v">XYZ = 0, XZ = 1, XY = 2, YZ = 3, Z = 4, Y = 5, X = 6, Centrical = 7, VertexNormal = 8</param>
        public void SPR_ChangeNoiseDirection(int v)
        {
            sid.addParams.noiseDirections = (SculptingPro_Thread.NoiseDirections)v;
        }

        /// <summary>
        /// Change smoothing type by existing option
        /// </summary>
        /// <param name="v">LaplacianFilter = 0, HCFilter = 1</param>
        public void SPR_ChangeSmoothingType(int v)
        {
            sid.addParams.smoothingType = (SculptingPro_Thread.SmoothingType)v;
        }

        /// <summary>
        /// Change radius type by existing option
        /// </summary>
        /// <param name="v">Expontential = 0, Linear = 1</param>
        public void SPR_ChangeRadiusType(int v)
        {
            sid.addParams.radiusType = (SculptingPro_Thread.RadiusType)v;
        }

        /// <summary>
        /// Enable/ Disable distance limitation
        /// </summary>
        /// <param name="v">Enable/ Disable</param>
        public void SPR_EnableDisableDistanceLimit(bool v)
        {
            sid.addParams.distanceLimit = v;
        }

        /// <summary>
        /// Change distance limitation by custom value
        /// </summary>
        public void SPR_ChangeDistanceLimit(float v)
        {
            sid.addParams.distanceLimitUnits = v;
        }

        /// <summary>
        /// Change distance limitation by custom value
        /// </summary>
        public void SPR_ChangeDistanceLimit(UnityEngine.UI.Slider v)
        {
            sid.addParams.distanceLimitUnits = v.value;
        }

        //Advanced functions & other features

        /// <summary>
        /// Process undo action (if possible)
        /// </summary>
        public void SPR_OnUndo()
        {
            if (!SculptingPro_Thread.Instance) return;
            if (!lockedSculpting)
                SculptingPro_Thread.Instance.SP_UndoGlobalHistory();
            else if(lockedModelTarget)
                lockedModelTarget.UndoHistory();
        }

        /// <summary>
        /// Restore target to original/ initial mesh data
        /// </summary>
        public void SPR_OnRestoreTarget()
        {
            if (!lockedSculpting) return;

            if (lockedModelTarget) lockedModelTarget.RestoreOriginalMesh();
        }

        /// <summary>
        /// Process subdivision on locked target model
        /// </summary>
        public void SPR_SubdivideTarget()
        {
            if(lockedModelTarget == null)
            {
                SculptingPro_Debug.Debug(this, "Locked model target is missing. Subdivision will be terminated", SculptingPro_Debug.DebugType.Error);
                return;
            }
            lockedModelTarget.RecordHistory(true);
            SculptingPro_MeshUtilities.GeometryModification.VertexSubdivision.Subdivide(lockedModelTarget.meshFilter.sharedMesh);
            lockedModelTarget.RegisterModel();
            lockedModelTarget.RefreshEntireMesh();
        }

        /// <summary>
        /// Process smooth function on locked target model
        /// </summary>
        public void SPR_SmoothTarget()
        {
            if (lockedModelTarget == null)
            {
                SculptingPro_Debug.Debug(this, "Locked model target is missing. Smooth function will be terminated", SculptingPro_Debug.DebugType.Error);
                return;
            }
            lockedModelTarget.RecordHistory(true);
            if (lockedModelTarget.workingModelData.m_vertices.Length > 2000)
                lockedModelTarget.workingModelData.m_vertices = SculptingPro_MeshUtilities.SmoothingFilters.LaplacianFilterAlgo.LaplacianFilter(
                    lockedModelTarget.workingModelData.m_vertices, lockedModelTarget.workingModelData.m_triangles, 1.5f);
            else
                lockedModelTarget.workingModelData.m_vertices = SculptingPro_MeshUtilities.SmoothingFilters.HCFilterAlgo.HCFilter(
                lockedModelTarget.workingModelData.m_vertices, lockedModelTarget.workingModelData.m_triangles, 0.5f);
            if (SculptingPro_Thread.Instance && lockedModelTarget.workingModelData.m_vertices.Length < 10000)
                SculptingPro_Thread.Instance.SP_CloseSeams(sid);
            lockedModelTarget.RefreshEntireMesh();
        }

        /// <summary>
        /// Process flip function on locked target model
        /// </summary>
        public void SPR_FlipTarget()
        {
            if (lockedModelTarget == null)
            {
                SculptingPro_Debug.Debug(this, "Locked model target is missing. Flip function will be terminated", SculptingPro_Debug.DebugType.Error);
                return;
            }
            lockedModelTarget.RecordHistory(true);
            lockedModelTarget.workingModelData.m_triangles = SculptingPro_MeshUtilities.GeometryModification.FlipMesh(lockedModelTarget.meshFilter.sharedMesh.triangles);
            lockedModelTarget.RefreshEntireMesh();
        }

        /// <summary>
        /// Try to close broken seams on locked target model
        /// </summary>
        public void SPR_TryCloseSeamsTarget(float v)
        {
            if (lockedModelTarget == null)
            {
                SculptingPro_Debug.Debug(this, "Locked model target is missing. TryCloseSeams function will be terminated", SculptingPro_Debug.DebugType.Error);
                return;
            }
            lockedModelTarget.RecordHistory(true);
            lockedModelTarget.workingModelData.m_vertices = SculptingPro_MeshUtilities.GeometryModification.TryCloseSeams(lockedModelTarget.meshFilter.sharedMesh.vertices, v);
            lockedModelTarget.RefreshEntireMesh();
        }

        /// <summary>
        /// Try to auto-close broken seams on locked target model
        /// </summary>
        public void SPR_TryAutoCloseSeamsTarget(bool v)
        {
            tryAutoCloseSeams = v;
        }

        #endregion
    }
}

#if UNITY_EDITOR
namespace SculptingProEditor
{
    [CustomEditor(typeof(SculptingPro_Realtime))]
    public class SculptingPro_Realtime_Editor : SculptingPro_EditorUtilities
    {
        private SculptingPro_Realtime spr;

        public Texture realtimeImgEditor;

        private void OnEnable()
        {
            spr = (SculptingPro_Realtime)target;
            realtimeImgEditor = Resources.Load("eico_h_realtimeHeader", typeof(Texture)) as Texture;
        }

        public override void OnInspectorGUI()
        {
            S(5);
            if(realtimeImgEditor != null) L(realtimeImgEditor);
            H();
            if (B("Documentation"))
                SculptingPro_Editor.Support_Docs();
            if (B("Discord"))
                SculptingPro_Editor.Support_Discord();
            if (B("Contact"))
                SculptingPro_Editor.Support_Contact();
            He();
            Hb("Sculpting Pro realtime v" + SculptingPro_Preferences.VERSION + " ["+SculptingPro_Preferences.DATE+"]");
            S(5);

            L("> Essentials", true);
            V();
            V();
            DrawProperty("customSculpting", "Custom Sculpting", "If enabled, the custom sculpting feature will be enabled (Mostly used for internal purpose, ignore this field for default realtime sculpting with all the available fields below)");
            DrawProperty("useMultithreading", "Use Multithreading", "If enabled, the sculpting will be ready for complex meshes (50k+). Doesn't work for WebGL platforms");
#if UNITY_WEBGL
			if (spr.useMultithreading)
            	Hb("WebGL doesn't support multithreaded applications. Please disable 'Use Multithreading' field to prevent further issues...", MessageType.Error);
#endif
			if (!spr.useMultithreading)
                Hb("It's recommended to keep multithreading enabled due to performance stability. However if it's required to keep the multithreading disabled, keep the target meshes vertex count low (below 4k).", MessageType.Warning);
            DrawProperty("tryAutoCloseSeams", "Try Auto Close Seams", "While manipulating with mesh, the seams might run away and the mesh may open. If the field is enabled, the vertices will try to connect with neighbours. Used mostly for spatial meshes, planar meshes don't need this feature (Takes more performance, but evaluates much better results)");
            Ve();
            if (spr.customSculpting)
            {
                Ve();
                S(5);
                Hb("Custom Sculpting field is enabled. Custom Sculpting allows you to operate sculpting features from the code. Use 'SPR_OnCustomSculpting' method to access custom mesh features");
                S();
                return;
            }
            S(5);
            V();
            DrawProperty("targetPlatform", "Target Platform", "PC/Mobile/VR?");
            EditorGUI.indentLevel++;
            if(spr.targetPlatform == SculptingPro_Realtime.TargetPlatform.VR)
                DrawProperty("mainController", "*Target Controller", "Target controller object for sculpting");
            else
                DrawProperty("mainCamera", "*Target Camera", "Target camera object for sculpting");
            EditorGUI.indentLevel--;
            Ve();
            S();
            V();
            DrawProperty("targetBrush", "*Target Sculpting Brush", "Target sculpting brush for 'virtual' sculpting pointer. Can be any object. The best shape is sphere");
            Ve();
            Ve();

            S();

            L("> Raycast Conditions", true);
            V();
            DrawProperty("allowedLayers", "Allowed Layers", "Allowed raycast layers for sculpting (default:everything)");
            DrawProperty("allowedTag", "Allowed Tag", "Allowed raycast tag for sculpting (default:empty) = Leave the field empty if you would like to raycast all objects");
            DrawProperty("ignoreUI", "Ignore UI", "If disabled, the raycast will stop if cursor/ray hits any UI element. Otherwise the UI will be ignored");
            if (spr.targetPlatform != SculptingPro_Realtime.TargetPlatform.VR)
                DrawProperty("raycastFromCursor", "Raycast From Cursor", "If enabled, the raycast origin will be cursor/finger. Otherwise the origin will be camera's forward direction (center of the screen)");
            Ve();

            S();

            L("> Sculpting Parameters", true);
            V();
            V();
            DrawProperty("sid.radius", "Brush Radius", "Overall brush radius in virtual units");
            DrawProperty("sid.intensity", "Brush Intensity", "Overall brush intensity in virtual units");
            Ve();
            S(5);
            V();
            DrawProperty("sid.addParams.brushState", "Brush State", "Current brush state");
            if (spr.sid.addParams.brushState == SculptingPro_Thread.BrushState.Raise || spr.sid.addParams.brushState == SculptingPro_Thread.BrushState.Lower)
            {
                EditorGUI.indentLevel++;
                DrawProperty("sid.addParams.sculptType", "Sculpting Type", "Current sculpting type");
                if(spr.sid.addParams.sculptType == SculptingPro_Thread.SculptType.CustomDirection)
                    DrawProperty("sid.addParams.customDir", "Custom direction", "Custom Vector direction in which certain vertices will move");
                if (spr.sid.addParams.sculptType == SculptingPro_Thread.SculptType.CustomObjectForwardDirection)
                    DrawProperty("sid.addParams.customDirObj", "Custom Object Direction", "Custom object-local-forward direction in which certain vertices will move");
                if (spr.sid.addParams.sculptType == SculptingPro_Thread.SculptType.SurfaceNormal)
                    Hb("Calculated surface normal direction by brush & raycast");
                if (spr.sid.addParams.sculptType == SculptingPro_Thread.SculptType.VertexNormal)
                    Hb("Calculated direction by normal data from vertices");
                if (spr.sid.addParams.sculptType == SculptingPro_Thread.SculptType.VertexDirection)
                    Hb("Calculated 'natural' direction from vertices");
                EditorGUI.indentLevel--;
            }

            if (spr.sid.addParams.brushState == SculptingPro_Thread.BrushState.Raise || spr.sid.addParams.brushState == SculptingPro_Thread.BrushState.Lower
                || spr.sid.addParams.brushState == SculptingPro_Thread.BrushState.Grab)
            {
                EditorGUI.indentLevel++;
                DrawProperty("sid.addParams.radiusType", "Radius Type", "Current radius type, Exponential evaluates smoother results");
                EditorGUI.indentLevel--;
            }

            if (spr.sid.addParams.brushState == SculptingPro_Thread.BrushState.Noise)
            {
                EditorGUI.indentLevel++;
                DrawProperty("sid.addParams.noiseDirections", "Noise Direction", "Current noise direction type in which 'noised-vertices' will move");
                EditorGUI.indentLevel--;
            }
            if (spr.sid.addParams.brushState == SculptingPro_Thread.BrushState.Smooth)
            {
                EditorGUI.indentLevel++;
                DrawProperty("sid.addParams.smoothingType", "Smoothing Type", "Current smoothing type method");
                if (spr.sid.addParams.smoothingType == SculptingPro_Thread.SmoothingType.HCFilter)
                    Hb("HC Filter is built mostly for spatial meshes, takes more time to process (sphere, cube, generics...)");
                else
                    Hb("Laplacian Filter is built mostly for planar meshes, takes less time to process (plane, quad, terrains...)");
                EditorGUI.indentLevel--;
            }
            Ve();
            S(5);
            V();
            DrawProperty("sid.addParams.distanceLimit", "Distance Limitation", "Enable/Disable distance limitations");
            if (spr.sid.addParams.distanceLimit)
            {
                EditorGUI.indentLevel++;
                DrawProperty("sid.addParams.distanceLimitUnits", "Max Distance", "Max distance of processed vertices from initial state to the current");
                EditorGUI.indentLevel--;
            }
            Ve();
            Ve();

            S();

            L("> Locked Sculpting", true);
            Hb("If locked sculpting is enabled, you will be able to manipulate with just one specific model. Great feature for precise & clear sculpting.");
            V();
            DrawProperty("lockedSculpting", "Locked Sculpting", "If enabled, you will be able to manipulate with just one specific model");
            if (spr.lockedSculpting)
            {
                EditorGUI.indentLevel++;
                DrawProperty("lockedModelTarget", "Target Sculpting Model", "Specific target model for sculpting");
                EditorGUI.indentLevel--;
            }
            Ve();
            if(spr.targetPlatform != SculptingPro_Realtime.TargetPlatform.VR && !spr.GetComponent<SculptingPro_InputSample>())
            {
                S();
                if (B("Add Input Sample"))
                    spr.gameObject.AddComponent<SculptingPro_InputSample>();
            }
            S();
        }
    }
}
#endif