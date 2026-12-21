using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using D2D;

public class HittableObject : MonoBehaviour
{
    [SerializeField] private float _force;
    [SerializeField] private float _tweenDuration;
    public void Hit(Vector3 axis)
    {
        axis = RotateDirection(axis, 90f);
        transform.DOBlendablePunchRotation(axis * _force, _tweenDuration, 0, 10f).SetAutoKill();
    }

    private Vector3 RotateDirection(Vector3 axis, float rotationAngle)
    {
        return Quaternion.AngleAxis(rotationAngle, Vector3.up) * axis;
    }
}
