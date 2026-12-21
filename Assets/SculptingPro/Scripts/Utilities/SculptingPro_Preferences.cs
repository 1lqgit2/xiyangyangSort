using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using SculptingPro;
#endif

namespace SculptingPro
{
    /// <summary>
    /// Global preferences for SculptingPro plugin
    /// 
    /// Written by Matej Vanco 2021
    /// https://matejvanco.com
    /// </summary>
    public class SculptingPro_Preferences
    {
        public const string ORGANISATION = "Matej Vanco";
        public const string PACKAGENAME = "/Sculpting Pro/";
        public const string VERSION = "1.0.1";
        //--dd/mm/yyyy
        public const string DATE = "13/09/2021";

        /// <summary>
        /// GUI color for locked sculpting
        /// </summary>
        public static readonly Color COLOR_LOCKED = new Color(1.0f, 0.6f, 0.1f) * 1.5f;
        /// <summary>
        /// GUI color for unlocked sculpting
        /// </summary>
        public static readonly Color COLOR_UNLOCKED = Color.white;

        //-----CUSTOMIZABLE PREFERENCES BELOW

        /// <summary>
        /// Stored value that history-process can hold [the lower the value is, the less memory usage]
        /// </summary>
        public static int pref_MaxHistoryRecords = 10;

        /// <summary>
        /// Recalculate normals set to default for global model initialization
        /// </summary>
        public static bool pref_RecalculateNormalsAsDefault = true;

        /// <summary>
        /// If enabled, the 'recalculate normals' method will be set to optimized - Unity's default normals recalculation, which evaluates worse results. Otherwise (if set to false), the 'angle' field will appear and the mesh will evaluate better results (But takes much more performance!)
        /// </summary>
        public static bool pref_RecalculateNormalsOptimized = true;

        /// <summary>
        /// Create new mesh reference set to default for global model initialization
        /// </summary>
        public static bool pref_CreateNewReferenceAsDefault = true;
    }

    /// <summary>
    /// Internal debug written for SculptingPro plugin
    /// 
    /// Written by Matej Vanco 2021
    /// https://matejvanco.com
    /// </summary>
    public class SculptingPro_Debug
    {
        public enum DebugType { Error, Warning, Information };
        public static void Debug(MonoBehaviour Sender, string Message, DebugType DType = DebugType.Information)
        {
            string senderName = !Sender ? "(Unknown sender)" : Sender.GetType().Name;
            string senderObjName = !Sender ? "(Unknown sender)" : Sender.gameObject.name;
            switch (DType)
            {
                case DebugType.Information: UnityEngine.Debug.Log(senderName + " [" + senderObjName + "]: " + Message); break;
                case DebugType.Warning: UnityEngine.Debug.LogWarning(senderName + " [" + senderObjName + "]: " + Message); break;
                case DebugType.Error: UnityEngine.Debug.LogError(senderName + " [" + senderObjName + "]: " + Message); break;
            }
        }
    }
}

#if UNITY_EDITOR
namespace SculptingProEditor
{
    [InitializeOnLoad]
    public class SculptingPro_PreferencesEditorWindow : SculptingPro_EditorWindowUtilities
    {
        static SculptingPro_PreferencesEditorWindow()
        {
            RefreshValues();
        }

        private static void RefreshValues()
        {
            SculptingPro_Preferences.pref_CreateNewReferenceAsDefault = SPPreference_CreateNewMeshReference;
            SculptingPro_Preferences.pref_MaxHistoryRecords = SPPreference_MaxHistoryRecords;
            SculptingPro_Preferences.pref_RecalculateNormalsAsDefault = SPPreference_RecalculateNormalsAsDefault;
            SculptingPro_Preferences.pref_RecalculateNormalsOptimized = SPPreference_RecalculateNormalsOptimized;
        }

        [MenuItem("Window/Sculpting Pro/Preferences")]
        private static void Init()
        {
            SculptingPro_PreferencesEditorWindow vt = (SculptingPro_PreferencesEditorWindow)GetWindow(typeof(SculptingPro_PreferencesEditorWindow));
            vt.maxSize = new Vector2(400, 300);
            vt.minSize = new Vector2(350, 250);
            vt.titleContent = new GUIContent("Sculpting Pro Preferences");
            vt.Show();
            RefreshValues();
        }

        #region Preferences

        private static bool spCreateNewReference = true;
        public static bool SPPreference_CreateNewMeshReference
        {
            get
            {
                if (EditorPrefs.HasKey("SPCreateNewReference"))
                    return EditorPrefs.GetBool("SPCreateNewReference");
                else
                    return spCreateNewReference;
            }
            set
            {
                spCreateNewReference = value;
                SculptingPro_Preferences.pref_CreateNewReferenceAsDefault = spCreateNewReference;
                EditorPrefs.SetBool("SPCreateNewReference", spCreateNewReference);
            }
        }

        private static bool spRecalculateNormalsAsDefault = true;
        public static bool SPPreference_RecalculateNormalsAsDefault
        {
            get
            {
                if (EditorPrefs.HasKey("SPRecalculateNormalsAsDefault"))
                    return EditorPrefs.GetBool("SPRecalculateNormalsAsDefault");
                else
                    return spRecalculateNormalsAsDefault;
            }
            set
            {
                spRecalculateNormalsAsDefault = value;
                SculptingPro_Preferences.pref_RecalculateNormalsAsDefault = spRecalculateNormalsAsDefault;
                EditorPrefs.SetBool("SPRecalculateNormalsAsDefault", spRecalculateNormalsAsDefault);
            }
        }

        private static bool spRecalculateNormalsOptimized = true;
        public static bool SPPreference_RecalculateNormalsOptimized
        {
            get
            {
                if (EditorPrefs.HasKey("SPRecalculateNormalsAsOptimized"))
                    return EditorPrefs.GetBool("SPRecalculateNormalsAsOptimized");
                else
                    return spRecalculateNormalsOptimized;
            }
            set
            {
                spRecalculateNormalsOptimized = value;
                SculptingPro_Preferences.pref_RecalculateNormalsOptimized = spRecalculateNormalsOptimized;
                EditorPrefs.SetBool("SPRecalculateNormalsAsOptimized", spRecalculateNormalsOptimized);
            }
        }

        private static int spMaxHistoryRecords = 10;
        public static int SPPreference_MaxHistoryRecords
        {
            get
            {
                if (EditorPrefs.HasKey("SPMaxHistoryRecords"))
                    return EditorPrefs.GetInt("SPMaxHistoryRecords");
                else
                    return spMaxHistoryRecords;
            }
            set
            {
                spMaxHistoryRecords = value;
                SculptingPro_Preferences.pref_MaxHistoryRecords = spMaxHistoryRecords;
                EditorPrefs.SetInt("SPMaxHistoryRecords", spMaxHistoryRecords);
            }
        }

        #endregion

        private void OnGUI()
        {
            S(20);
            L("Sculpting Pro - Preferences", true);
            S(15);
            V();
            V();
            SPPreference_CreateNewMeshReference = GUILayout.Toggle(SPPreference_CreateNewMeshReference, "Create New Mesh Reference as Default");
            if (!SPPreference_CreateNewMeshReference)
                Hb("This option is strongly recommended to keep enabled! You may easily lost your original mesh data. In such case, please duplicate your target mesh.", MessageType.Warning);
            Ve();
            V();
            SPPreference_RecalculateNormalsAsDefault = GUILayout.Toggle(SPPreference_RecalculateNormalsAsDefault, "Auto Recalculate Normals as Default");
            Ve();
            V();
            SPPreference_RecalculateNormalsOptimized = GUILayout.Toggle(SPPreference_RecalculateNormalsOptimized, new GUIContent("Recalculate Normals Optimized", "If enabled, the 'recalculate normals' method will be set to optimized - Unity's default normals recalculation, which evaluates worse results. Otherwise (if set to false), the 'angle' field will appear and the mesh will evaluate better results (But takes much more performance!)"));
            Ve();
            V();
            SPPreference_MaxHistoryRecords = Mathf.Clamp(EditorGUILayout.IntField("Max History Record", SPPreference_MaxHistoryRecords), 1, 100);
            if (SPPreference_MaxHistoryRecords > 30)
                Hb("It's very recommended to keep the history record as low as it's possible to prevent high memory allocation and GC overload.", MessageType.Warning);
            Ve();
            if(B("Reset To Default"))
            {
                SPPreference_MaxHistoryRecords = 10;
                SPPreference_CreateNewMeshReference = true;
                SPPreference_RecalculateNormalsAsDefault = true;
                SPPreference_RecalculateNormalsOptimized = true;
            }
            Ve();
        }
    }
}
#endif