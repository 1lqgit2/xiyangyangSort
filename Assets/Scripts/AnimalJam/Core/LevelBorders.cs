using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LevelBorders : MonoBehaviour
{
    [SerializeField] private Transform _leftBorder, _rightBorder;

    public Transform LeftBorder => _leftBorder;
    public Transform RightBorder => _rightBorder;
}
