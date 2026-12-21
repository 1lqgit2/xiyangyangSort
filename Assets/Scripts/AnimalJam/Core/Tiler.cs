using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using D2D.Core;
using static D2D.Utilities.CommonGameplayFacade;

public enum AnimalType
{
    Animal_null,
    Sheep_White,
    Sheep_Black,
    Sheep_Brown,
    Pig_Beige,
    Pig_Pink,
    Pig_Brown,
    Cow_Brown,
    Cow_Blue,
    Cow_White,
    Duck_White,
    Duck_Green,
    Duck_Black,
    Hen_Beige,
    Hen_Black,
    Hen_Brown
}

public class Tiler : MonoBehaviour
{
    [SerializeField] private Sprite[] _tileSprite = new Sprite[4];
    [SerializeField] private RectTransform _tilePrefab;
    [SerializeField] private int _tilesMaxCount, _tilesCurentCount;
    [SerializeField] private List<AnimalType> _curentTilesInTiler = new List<AnimalType>();
    [SerializeField] private RectTransform _merger;

    private static Tiler _instance;
    public static Tiler Instance { get { return _instance; } set { _instance = value; } }

    private void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
        }
        _instance = this;
    }

    private void Start()
    {
        float tileSizeX = _tilePrefab.GetComponent<RectTransform>().rect.width;
        float tilerSizeX = GetComponent<RectTransform>().rect.width;
        _tilesMaxCount = (int)(tilerSizeX / tileSizeX);
        //_curentTilesInTiler = new AnimalType[_tilesMaxCount];
        SetMergerSize(_merger, GetComponent<RectTransform>());
    }

    private void SetMergerSize(RectTransform mergerRectTransform, RectTransform tilerRectTransform)
    {
        mergerRectTransform.anchoredPosition = tilerRectTransform.anchoredPosition;
        mergerRectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tilerRectTransform.rect.width);
    }

    public void AddTile(AnimalType animalType)
    {
        RectTransform curentTile;
        bool isFindedSameTile;
        int indexOfSameAnimalInTiler;

        //check game over
        if (IsTooManyAnimalsInTiler(_tilesCurentCount, _tilesMaxCount))
        {
            Debug.Log("It's too many Animals. GAME OVER");
            _stateMachine.Push(new LoseState());
            return;
        }

        indexOfSameAnimalInTiler = IndexAfterSameAnimalInTiler(animalType, _curentTilesInTiler, _tilesCurentCount, out isFindedSameTile);
        CreateTileInTiler(out curentTile, animalType, _tileSprite, _curentTilesInTiler, indexOfSameAnimalInTiler);
        MoveTileByIndex(indexOfSameAnimalInTiler, curentTile);

        _tilesCurentCount++;

        if (isFindedSameTile)
        {
            MergeTiles(indexOfSameAnimalInTiler, _curentTilesInTiler, _merger);
        }
    }


    private bool IsTooManyAnimalsInTiler(int curentCount, int maxCount)
    {
        return (curentCount + 1 > maxCount);
    }

    private void CreateTileInTiler(out RectTransform tileOfNewAnimal, AnimalType typeOfNewAnimal, Sprite[] tilesSprites, List<AnimalType> tilerAddedAnimal, int indexOfSameAnimalInTiler)
    {
        tileOfNewAnimal = Instantiate(_tilePrefab, transform);
        Image curentImage = tileOfNewAnimal.GetComponent<Image>();
        curentImage.sprite = tilesSprites[(int)typeOfNewAnimal];
        tilerAddedAnimal.Insert(indexOfSameAnimalInTiler, typeOfNewAnimal);
    }

    private int IndexAfterSameAnimalInTiler(AnimalType typeOfNewAnimal, List<AnimalType> tilerAddedAnimal, int animalsCountInTiler, out bool isFoundedSameTile)
    {
        if (tilerAddedAnimal.Contains(typeOfNewAnimal))
        {
            isFoundedSameTile = true;
            return tilerAddedAnimal.IndexOf(typeOfNewAnimal);
        }
        isFoundedSameTile = false;
        return animalsCountInTiler;
    }

    private void MoveTileByIndex(int targetTileIndex, RectTransform curentTile)
    {
        curentTile.transform.SetSiblingIndex(targetTileIndex);
    }

    private void MergeTiles(int targetTileIndex, List<AnimalType> tilerAddedAnimal, RectTransform merger)
    {
        float targetPositionX;
        int numberObjectToRemoveFromList = 2;
        float tweenDuration = 0.5f;
        RectTransform leftMergingObject;
        RectTransform rightMergingObject;

        leftMergingObject = gameObject.transform.GetChild(targetTileIndex + 1).gameObject.GetComponent<RectTransform>();
        leftMergingObject.gameObject.transform.SetParent(merger.gameObject.transform);

        rightMergingObject = gameObject.transform.GetChild(targetTileIndex).gameObject.GetComponent<RectTransform>();
        rightMergingObject.gameObject.transform.SetParent(merger.gameObject.transform);
        rightMergingObject.anchoredPosition = Vector2.right * rightMergingObject.rect.width * ((float)_tilesCurentCount - 0.5f);

        //targetPositionX = (rightMergingObject.position.x - leftMergingObject.position.x) * 0.5f + leftMergingObject.position.x;
        targetPositionX = (rightMergingObject.localPosition.x - leftMergingObject.localPosition.x) / 2f + leftMergingObject.position.x;

        Debug.Log(targetPositionX);

        Sequence mergingSequence = DOTween.Sequence();
        mergingSequence.Append(leftMergingObject.DOLocalMoveY(225f, tweenDuration).OnComplete(() => { SoundManager.Instance.PlayMergeSound(); }));
        mergingSequence.Insert(0f, rightMergingObject.DOLocalMoveY(225f, tweenDuration));

        mergingSequence.Append(leftMergingObject.DOAnchorPosX(targetPositionX, tweenDuration).OnComplete(() => {ParticleManager.Instance.ShowParticle(ParticleType.Hearts, leftMergingObject.transform.position, _merger.transform); }));
        mergingSequence.Insert(tweenDuration, rightMergingObject.DOAnchorPosX(targetPositionX, tweenDuration));

        mergingSequence.Append(leftMergingObject.DOScale(0f, tweenDuration));
        mergingSequence.Insert(tweenDuration * 2f, rightMergingObject.DOScale(0f, tweenDuration));

        _tilesCurentCount -= numberObjectToRemoveFromList;
        tilerAddedAnimal.RemoveRange(targetTileIndex, numberObjectToRemoveFromList);
    }
}

