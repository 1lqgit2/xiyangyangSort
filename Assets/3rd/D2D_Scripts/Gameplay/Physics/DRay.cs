using UnityEngine;
using System;
using System.Collections;
using System.Linq;
using AV.Inspector.Runtime;
using D2D;
using D2D.Gameplay;
using D2D.Utilities;
using UnityEditor;
using static D2D.Utilities.SettingsFacade;
using static D2D.Utilities.CommonLazyFacade;
using static D2D.Utilities.CommonGameplayFacade;

namespace D2D
{
    public enum Direction
    {
        Forward,
        Backward,
        Upward,
        Downward,
        Rightward,
        Leftward
    }
    public class DRay : SmartScriptAlloc
    {
        [SerializeField] private Direction _direction;
        [SerializeField] private LayerMask _layer;
        [SerializeField] private float _checkFramesDelay = -1;
        [SerializeField] private Vector3 _localOffsetPosition;
        [ReadOnly] [SerializeField] private bool _is;
        [SerializeField] private float _distance ;
        [SerializeField] private RaycastHit? _hit;

        public RaycastHit? Hit => _hit;

        public bool IsHit => _is;

        public float Distance { get { return _distance; } set { _distance = value; } }

        #if UNITY_EDITOR

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = _is ? Color.green : Color.red;

            //convert vector3 offset to Local offset position
            Vector3 bufCurentOffset = transform.right * _localOffsetPosition.x + transform.up * _localOffsetPosition.y + transform.forward * _localOffsetPosition.z;
            //set ray relative direction
            Vector3[] vectorDirection = { transform.forward, -transform.forward, transform.up, -transform.up, transform.right, -transform.right };

            var p1 = transform.position + bufCurentOffset;
            var p2 = p1 + vectorDirection[(int)_direction] * _distance;
            
            Handles.DrawBezier(p1,p2,p1,p2, Gizmos.color, null, 10f);
            
            Gizmos.DrawSphere(p2, .05f);
        }
        
        #endif

        private void FixedUpdate()
        {
            UpdateDRay();
        }

        private void CheckRaycast()
        {
            Vector3[] vectorDirection = { transform.forward, -transform.forward, transform.up, -transform.up, transform.right, -transform.right };
            _hit = transform.GetHit(_localOffsetPosition, vectorDirection[(int)_direction], _distance, _layer);
            _is = _hit.HasValue;
        }

        public void UpdateDRay()
        {
            if (_checkFramesDelay < 0)
            {
                CheckRaycast();
            }
            else
            {
                if (Time.frameCount % _checkFramesDelay == 0)
                    CheckRaycast();
            }
        }
    }
}