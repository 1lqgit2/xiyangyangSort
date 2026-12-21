using UnityEngine;
using System;
using System.Collections;
using System.Linq;
using D2D;
using D2D.Gameplay;
using static D2D.Utilities.SettingsFacade;
using static D2D.Utilities.CommonLazyFacade;
using static D2D.Utilities.CommonGameplayFacade;

namespace D2D
{
    public class MainCanvasMark : MonoBehaviour
    {
        [SerializeField] private GameObject _tutorial;
        [SerializeField] private ParticleSystem[] _animalExitParticle = new ParticleSystem[2];
        public void ShowTutorial()
        {
            if (_tutorial == null)
            {
                Debug.LogWarning("MainCanvasMark: Tutorial GameObject is not assigned.", this);
                return;
            }
            _tutorial.SetActive(true);
        }

        public void ShowAnimalExitParticle()
        {
            for (int i = 0; i < _animalExitParticle.Length; i++)
            {
                _animalExitParticle[i].Play();
            }
        }
    }
}