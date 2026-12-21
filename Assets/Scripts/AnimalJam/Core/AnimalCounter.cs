using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using D2D.Core;
using DG.Tweening;

using static D2D.Utilities.CommonGameplayFacade;

public class AnimalCounter : MonoBehaviour
{
    private List<Animal> _animalsList = new List<Animal>();

    private void Start()
    {
        StartCoroutine(LateStart());
    }

    IEnumerator LateStart()
    {
        yield return new WaitForEndOfFrame();
        ShowAnimalByScaling();
    }

    public void AddAnimal(Animal animal)
    {
        _animalsList.Add(animal);
    }

    public void RemoveAnimal(Animal animal)
    {
        if (_animalsList.Contains(animal))
        {
            _animalsList.Remove(animal);

            if (IsWinState())
            {
                _stateMachine.Push(new WinState());
            }
        }
    }

    public void ShowAnimalByScaling()
    {
        float tweenDuration = 0.15f;
        Sequence tweenScaleSequence = DOTween.Sequence();
        for (int i = 0; i < _animalsList.Count; i++)
        {
            tweenScaleSequence.Append(_animalsList[i].transform.DOScale(1.2f, tweenDuration * 0.75f).OnComplete(() => { SoundManager.Instance.PlayGetFinishSound(); }));
            tweenScaleSequence.Append(_animalsList[i].transform.DOScale(1f, tweenDuration * 0.25f));
        }
        DOTween.Kill(tweenScaleSequence.id, true);
    }

    private bool IsWinState()
    {
        return _animalsList.Count < 1;
    }
}
