using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    [SerializeField] private AudioClip _merge;
    [SerializeField] private AudioClip _getFinish;

    private AudioClip[] _animalSound = new AudioClip[5];
    private AudioSource _audioSource;

    private static SoundManager instance;

    public static SoundManager Instance { get { return instance; } set { instance = value; } }

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
        }
        instance = this;
    }

    private void Start()
    {
        _audioSource = GetComponent<AudioSource>();

        _animalSound[0] = Resources.Load<AudioClip>("Sounds/Sheep");
        _animalSound[1] = Resources.Load<AudioClip>("Sounds/Pig");
        _animalSound[2] = Resources.Load<AudioClip>("Sounds/Cow");
        _animalSound[3] = Resources.Load<AudioClip>("Sounds/Duck");
        _animalSound[4] = Resources.Load<AudioClip>("Sounds/Chiken");
    }

    public void PlayAnimalSound(AnimalType curentAnimalType)
    {
        // convert 3 type every animal to 1 and except default
        int animalSoundIndex = ((int)curentAnimalType - 1) / 3;

        _audioSource.PlayOneShot(_animalSound[animalSoundIndex]);
    }

    public void PlayMergeSound()
    {
        _audioSource.PlayOneShot(_merge);
    }

    public void PlayGetFinishSound()
    {
        _audioSource.PlayOneShot(_getFinish);
    }
}
