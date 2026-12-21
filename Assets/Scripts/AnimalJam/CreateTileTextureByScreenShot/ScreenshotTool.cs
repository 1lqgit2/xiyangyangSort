using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Sirenix.OdinInspector;

#if (UNITY_EDITOR)

[RequireComponent(typeof(Camera))]
public class ScreenshotTool : MonoBehaviour
{
    [ReadOnly]
    public string _pathInAssetFolder;
    [Tooltip("Set Screenshot Final Size")]
    public int _width;
    public int _height;
    [Tooltip("parent of the objects to screenshot")]
    public GameObject _parentOfTargetObjects;
    [Tooltip("transparent background")]
    public bool AlphaBackground = true;

    public void ApplyPath()
    {
        _pathInAssetFolder = EditorUtility.SaveFolderPanel("Save textures to folder", "", "");
    }

    private void SaveScreenshotOfChild(GameObject gameObjectToScreen, string pathInAssetFolder)
    {
        bool bufEnabled = gameObjectToScreen.activeInHierarchy;
        gameObjectToScreen.SetActive(true);
        string filename = "" + gameObjectToScreen.name + ".png";
        File.WriteAllBytes(Path.Combine(pathInAssetFolder, filename), CreateScreenshot().EncodeToPNG());
        gameObjectToScreen.SetActive(bufEnabled);
    }

    public void SaveScreenshotEachChildOfParentObject()
    {
        if (_parentOfTargetObjects == null)
        {
            Debug.LogWarning("There are no parent object Attached");
            return;
        }
        if (_parentOfTargetObjects.transform.childCount < 1)
        {
            Debug.LogWarning("There are no one Child object in parent");
            return;
        }
        if (!Directory.Exists(_pathInAssetFolder))
        {
            Debug.LogWarning("Wrong Saving Folder");
            return;
        }
        if (_width < 1 || _height < 1)
        {
            Debug.LogWarning("Wrong Final Size of Screenshot");
            return;
        }
        for (int i = 0; i < _parentOfTargetObjects.transform.childCount; i++)
        {
            SaveScreenshotOfChild(_parentOfTargetObjects.transform.GetChild(i).gameObject, _pathInAssetFolder);
        }
        AssetDatabase.Refresh();
    }
    Texture2D CreateScreenshot()
    {
        Camera camera = GetComponent<Camera>();

        RenderTexture rt = new RenderTexture(_width, _height, 32);
        camera.targetTexture = rt;
        var screenShot = new Texture2D(_width, _height, TextureFormat.ARGB32, false);
        var clearFlags = camera.clearFlags;
        if (AlphaBackground)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0, 0, 0, 0);
        }
        camera.Render();
        RenderTexture.active = rt;
        screenShot.ReadPixels(new Rect(0, 0, _width, _height), 0, 0);
        screenShot.Apply();
        camera.targetTexture = null;
        RenderTexture.active = null;
        DestroyImmediate(rt);
        camera.clearFlags = clearFlags;
        return screenShot;
    }
}


[CustomEditor(typeof(ScreenshotTool))]
public class ScreenshotToolEditor : Editor
{
    public override void OnInspectorGUI()
    {
        base.DrawDefaultInspector();

        ScreenshotTool capture = (ScreenshotTool)target;

        if (GUILayout.Button("Select Folder Path"))
        {
            capture.ApplyPath();
        }

        if (GUILayout.Button("Take Childs Screenshot"))
        {
            capture.SaveScreenshotEachChildOfParentObject();
        }
    }
}
#endif