using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;
using D2D.Core;
using D2D.Gameplay;
using static D2D.Utilities.SettingsFacade;
using static D2D.Utilities.CommonLazyFacade;
using static D2D.Utilities.CommonGameplayFacade;

public class LevelTargetGroup : MonoBehaviour
{
    private CinemachineTargetGroup _cinemachineTargetGroup;
    private static LevelTargetGroup instance;

    public static LevelTargetGroup Instance { get { return instance; } set { instance = value; } }

    private void Awake()
    {
        if(instance != null)
        {
            Destroy(gameObject);
        }
        instance = this;
        _cinemachineTargetGroup = GetComponent<CinemachineTargetGroup>();
    }

    public void SetLevelTargetGroup(LevelBorders levelBorders)
    {
        _cinemachineTargetGroup.m_Targets[0] = new CinemachineTargetGroup.Target
        {
            target = levelBorders.LeftBorder,
            radius = levelBorders.LeftBorder.transform.localScale.x,
            weight = 1f
        };

        _cinemachineTargetGroup.m_Targets[1] = new CinemachineTargetGroup.Target
        {
            target = levelBorders.RightBorder,
            radius = levelBorders.RightBorder.transform.localScale.x,
            weight = 1f
        };

    }
}
