#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace SculptingProEditor
{
    /// <summary>
    /// Essential editor utilities for internal purpose.
    /// 
    /// Written by Matej Vanco 2021
    /// https://matejvanco.com
    /// </summary>
    public class SculptingPro_EditorUtilities : Editor
    {
        protected void DrawProperty(SerializedProperty p, string Text, string ToolTip = "", bool includeChilds = false)
        {
            try
            {
                EditorGUILayout.PropertyField(p, new GUIContent(Text, ToolTip), includeChilds, null);
                serializedObject.ApplyModifiedProperties();
            }
            catch
            {  }
        }
        protected void DrawProperty(string p, string Text, string ToolTip = "", bool includeChilds = false, bool identOffset = false)
        {
            try
            {
                if (identOffset) EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(serializedObject.FindProperty(p), new GUIContent(Text, ToolTip), includeChilds, null);
                if (identOffset) EditorGUI.indentLevel--;
                serializedObject.ApplyModifiedProperties();
            }
            catch
            {  }
        }

        protected void Hb(string msg, MessageType msgt = MessageType.None)
        {
            EditorGUILayout.HelpBox(msg, msgt);
        }
        protected void L(string s, bool bold = false)
        {
            if(bold)
                GUILayout.Label(s, EditorStyles.boldLabel);
            else
                GUILayout.Label(s);
        }
        protected void L(Texture2D s)
        {
            GUILayout.Label(s);
        }
        protected void L(Texture s)
        {
            GUILayout.Label(s);
        }
        protected void V(bool box = true)
        {
            if (!box) GUILayout.BeginVertical();
            else GUILayout.BeginVertical("Box");
        }
        protected void Ve()
        {
            GUILayout.EndVertical();
        }
        protected void H(bool box = true)
        {
            if (!box) GUILayout.BeginHorizontal();
            else GUILayout.BeginHorizontal("Box");
        }
        protected void He()
        {
            GUILayout.EndHorizontal();
        }
        protected bool B(string s, float width = 0)
        {
            if (width == 0)
                return GUILayout.Button(s);
            else
                return GUILayout.Button(s, GUILayout.Width(width));
        }
        protected bool B(GUIContent gui, GUIStyle gstyle)
        {
            return GUILayout.Button(gui, gstyle);
        }
        protected bool B(GUIContent gui)
        {
            return GUILayout.Button(gui);
        }
        protected void S(int s = 10)
        {
            GUILayout.Space(s);
        }
    }

    /// <summary>
    /// Essential editor Window utilities for internal purpose.
    /// 
    /// Written by Matej Vanco 2021
    /// https://matejvanco.com
    /// </summary>
    public class SculptingPro_EditorWindowUtilities : EditorWindow
    {
        protected static void Hb(string msg, MessageType msgt = MessageType.None)
        {
            EditorGUILayout.HelpBox(msg, msgt);
        }
        protected static void L(string s, bool bold = false)
        {
            if (bold)
                GUILayout.Label(s, EditorStyles.boldLabel);
            else
                GUILayout.Label(s);
        }
        protected static void L(string s, int size)
        {
            GUIStyle st = new GUIStyle(GUI.skin.label);
            st.fontSize = size;
            GUILayout.Label(s, st);
        }
        protected static void L(Texture2D s)
        {
            GUILayout.Label(s);
        }
        protected static void L(string s, GUIStyle style)
        {
            GUILayout.Label(s, style);
        }
        protected static void V(bool box = true)
        {
            if (!box) GUILayout.BeginVertical();
            else GUILayout.BeginVertical("Box");
        }
        protected static void Ve()
        {
            GUILayout.EndVertical();
        }
        protected static void H(bool box = true)
        {
            if (!box) GUILayout.BeginHorizontal();
            else GUILayout.BeginHorizontal("Box");
        }
        protected static void He()
        {
            GUILayout.EndHorizontal();
        }
        protected static bool B(string s)
        {
            return GUILayout.Button(s);
        }
        protected static bool B(GUIContent gui, GUIStyle gstyle)
        {
            return GUILayout.Button(gui, gstyle);
        }
        protected static bool B(GUIContent gui)
        {
            return GUILayout.Button(gui);
        }
        protected static void S(int s = 10)
        {
            GUILayout.Space(s);
        }
    }
}
#endif