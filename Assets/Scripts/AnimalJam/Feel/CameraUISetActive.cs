using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraUISetActive : MonoBehaviour
{
    private Camera _cameraUI;

    private void Awake()
    {
        _cameraUI = GetComponent<Camera>();
    }
    void Start()
    {
        _cameraUI.enabled = false;
        _cameraUI.enabled = true;
    }

}
