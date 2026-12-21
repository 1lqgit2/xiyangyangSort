using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AnimationStates
{
    Idle,
    Run
}

public class Animal : MonoBehaviour
{
    private AnimalInputMovement _animalInputMovement;
    private AnimalNavigationMovement _animalNavigationMovement;
    private HittableObject _hittableObjectComponent;
    private AnimalCounter _animalsCounter;
    private Animator _animator;

    public HittableObject HittableObjectComponent => _hittableObjectComponent;
    public AnimalType _animalType;

    private void Awake()
    {
        _animalInputMovement = GetComponent<AnimalInputMovement>();
        _animalNavigationMovement = GetComponent<AnimalNavigationMovement>();
        _hittableObjectComponent = GetComponent<HittableObject>();
        _animalsCounter = GetComponentInParent<AnimalCounter>();
        _animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        if (_animalsCounter != null)
        {
            _animalsCounter.AddAnimal(this);
        }
        else
        {
            Debug.LogWarning("There are no AnimalCounter component in parent");
        }
    }

    public void DestroyAnimal()
    {
        _animalsCounter.RemoveAnimal(this);
        if (Tiler.Instance != null)
        {
            Tiler.Instance.AddTile(_animalType);
        }
        Destroy(gameObject);
    }

    public void PlayAnimation(AnimationStates targetAnimationState)
    {
        string animationName = "Idle";
        if(targetAnimationState == AnimationStates.Run)
        {
            animationName = "Run";
        }
        _animator.Play(animationName, 0);
    }
}
