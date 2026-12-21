using System;
using System.Collections.Generic;
using System.Collections;
using D2D.Core;
using D2D.Databases;
using D2D.Utilities;
using UnityEngine;
using static D2D.Utilities.SettingsFacade;
using static D2D.Utilities.CommonLazyFacade;
using static D2D.Utilities.CommonGameplayFacade;

namespace D2D
{
    [DefaultExecutionOrder(-99)]
    public class LevelsSwitcher : GameStateMachineUser
    {
        [Tooltip("-1 for random")]
        [SerializeField] private int _debugCurrentLevel = -1;
        
        [Space]

        [SerializeField] private bool _isRandomOnLoop = true;
        
        [Tooltip("To skip for instance 1 level (on loop) put value to 2")]
        [SerializeField] private int _minRepeatLevel = 1;

        [Tooltip("Just be sure that all passed level switchers have different names")]
        [SerializeField] private string _uniqueContainerName = "Levels";

        [Tooltip("Set Main Canvas here")]
        [SerializeField] private MainCanvasMark _mainCanvas;

        private DataContainer<int> _lastLoadedLevelIndex;
        private DataContainer<bool> _isLastLevelWin;

        protected override void OnEnable()
        {
            base.OnEnable();

            if (_gameData.levels.IsNullOrEmpty())
                return;
            
            if (_debugCurrentLevel >= 0)
            {
                GameObject curentLevel = Instantiate(_gameData.levels[_debugCurrentLevel-1]);
                StartCoroutine(SetLevelCameraTargetObject(curentLevel));

                ShowTutorialOnCurentLevel(_debugCurrentLevel - 1, 0);
                return;
            }

            var id = _uniqueContainerName;
            _lastLoadedLevelIndex = new DataContainer<int>("LastShuffledIndex" + id, -1);
            _isLastLevelWin = new DataContainer<bool>("IsLastLevelWin" + id, true);

            if (!_isLastLevelWin.Value && _lastLoadedLevelIndex.Value > -1)
            {
                GameObject curentLevel = Instantiate(_gameData.levels[_lastLoadedLevelIndex.Value]);
                StartCoroutine(SetLevelCameraTargetObject(curentLevel));

                ShowTutorialOnCurentLevel(_lastLoadedLevelIndex.Value, 0);
            }
            else
            {
                DefaultLoad();
            }

            _isLastLevelWin.Value = false;
        }

        private void DefaultLoad()
        {
            var levelIndex = _db.PassedLevels.Value;
            var index = levelIndex % _gameData.levels.Count;
            
            // If we run out of levels => do magic now (repeat levels, so player will not notice)
            if (levelIndex > _gameData.levels.Count-1)
            {
                int minRepeatLevelIndex = _minRepeatLevel - 1;
                index = minRepeatLevelIndex + (levelIndex) % (_gameData.levels.Count - minRepeatLevelIndex);
                
                if (_isRandomOnLoop)
                {
                    var min = _minRepeatLevel - 1;
                    var max = _gameData.levels.Count - 1;
                    var lastShuffledIndex = _lastLoadedLevelIndex.Value;
                    
                    List<int> indexes = new List<int>();
                    for (int l = min; l <= max; l++)
                    {
                        if (l != lastShuffledIndex)
                            indexes.Add(l);
                    }

                    index = indexes.GetRandomElement();
                }
            }

            _lastLoadedLevelIndex.Value = index;

            try
            {
                GameObject curentLevel = Instantiate(_gameData.levels[index]);
                StartCoroutine(SetLevelCameraTargetObject(curentLevel));

                ShowTutorialOnCurentLevel(index, 0);
                // children[index].transform.On();
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                GameObject curentLevel = Instantiate(_gameData.levels.GetRandomElement());
                StartCoroutine(SetLevelCameraTargetObject(curentLevel));

                // children[0].transform.On();
            }
        }

        protected override void OnGameWin()
        {
            _isLastLevelWin.Value = true;
        }

        /*private void SetLevelCameraTargetObject(GameObject curentLevel)
        {
            StartCoroutine(SetLevelCameraTargetObjectCoroutine(curentLevel));
        }
        */
        IEnumerator SetLevelCameraTargetObject(GameObject curentLevel)
        {
            yield return new WaitForSeconds(0.1f);
            if (curentLevel.TryGetComponent<LevelBorders>(out LevelBorders levelBorders))
            {
                LevelTargetGroup.Instance.SetLevelTargetGroup(levelBorders);

            }
            else
            {
                Debug.LogWarning("there are no LevelTarget Component in level object");
            }
        }

        private void ShowTutorialOnCurentLevel(int curentLevelIndex, int tagetLevelIndex)
        {
            if(curentLevelIndex == tagetLevelIndex)
            {
                if (_mainCanvas == null)
                    _mainCanvas = FindMainCanvasMark();

                if (_mainCanvas == null)
                {
                    Debug.LogWarning("LevelsSwitcher: MainCanvasMark not found in scene, tutorial will be skipped.");
                    return;
                }

                _mainCanvas.ShowTutorial();
            }
        }

        private MainCanvasMark FindMainCanvasMark()
        {
            var marks = FindObjectsOfType<MainCanvasMark>(true);
            MainCanvasMark fallback = null;
            for (int i = 0; i < marks.Length; i++)
            {
                if (marks[i].name == "Canvas_Main")
                    return marks[i];

                if (fallback == null && marks[i].gameObject.activeInHierarchy)
                    fallback = marks[i];
            }
            return fallback;
        }
    }
}