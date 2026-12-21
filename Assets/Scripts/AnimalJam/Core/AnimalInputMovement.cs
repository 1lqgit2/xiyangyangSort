using System.Collections;
using UnityEngine;
using D2D;
using DG.Tweening;

public class AnimalInputMovement : MonoBehaviour
{
    private const float MOVE_DISTANCE = 0.25f;
    private const float MOVE_DRAY_OFFSET = 0.1f;
    private const float SWIPE_CORRECT_LENGHT = 0.01f;

    [SerializeField] private float _speed; 
    [SerializeField] private BoxCollider _boxCollider;
    [SerializeField] private DRay _collisionDRayLeft, _collisionDrayRight, _groundDray;
    
    private bool _freezControl;
    private bool _moved;
    private bool _isSwipeTaken, _isSwipeStarted;
    private bool _isCorrectSwipe;

    private Animal _animal;

    //Input 
    private const float MAX_SWIPE_TIME = 0.5f;
    private const float MIN_SWIPE_DISTANCE = 0.17f;

    private Vector2 _swipeDirection = Vector2.zero;
    private Vector2 _startSwipeMousePos;
    private float _startSwipeTime;

    private void Awake()
    {
        _animal = GetComponent<Animal>();
        if(TryGetComponent<BoxCollider>(out _boxCollider))
        {
        }
        // set magnitude of DRay
        if(_collisionDRayLeft != null)
            _collisionDRayLeft.Distance = _boxCollider.size.z / 2f + MOVE_DRAY_OFFSET;
        if (_collisionDrayRight != null)
            _collisionDrayRight.Distance = _boxCollider.size.z / 2f + MOVE_DRAY_OFFSET;
        if (_groundDray != null)
            _groundDray.Distance = _boxCollider.size.z / 2f + MOVE_DRAY_OFFSET;
    }

    private void OnMouseDown()
    {
        if (_freezControl)
        {
            return;
        }
        SetStartSwipePropereties();
    }

    private void OnMouseDrag()
    {
        if (_freezControl)
        {
            return;
        }
        if (!_isSwipeTaken)
        {
            _isCorrectSwipe = CheckIsCorrectSwipe();
            if (_isCorrectSwipe)
            {
                _isSwipeTaken = true;
                SetEndSwipePropereties();
                Vector3 movementDirection = SwapVector2ToVector3(_swipeDirection);
                if (!_moved)
                {
                    if (IsCorrectSwipeDirection(movementDirection))
                    {
                        _moved = true;
                        LookAtSwipeDirection(movementDirection);
                        StartCoroutine(MoveOnDirection(movementDirection, _speed, _collisionDRayLeft, _collisionDrayRight, _groundDray, MOVE_DISTANCE));
                    }
                    else
                    {
                        if (ParticleManager.Instance != null)
                        {
                            ParticleManager.Instance.ShowCorrectSwipeArrow(transform);
                        }
                    }
                }
                
            }
            
        }
    }

    private void OnMouseUp()
    {
        _isSwipeTaken = false;
    }



    private bool CheckIsCorrectSwipe()
    {
        Vector2 curentMousePosition = new Vector2(Input.mousePosition.x / (float)Screen.width, Input.mousePosition.y / (float)Screen.width);
        float swipeLenght = (curentMousePosition - _startSwipeMousePos).magnitude;
        return swipeLenght > SWIPE_CORRECT_LENGHT;
    }

    private void SetStartSwipePropereties()
    {
        _swipeDirection = Vector2.zero;

        _startSwipeMousePos = new Vector2(Input.mousePosition.x / (float)Screen.width, Input.mousePosition.y / (float)Screen.width);
        _startSwipeTime = Time.time;
    }

    private void SetEndSwipePropereties()
    {
        if (Time.time - _startSwipeTime > MAX_SWIPE_TIME) // too long hold
            return;

        Vector2 endPos = new Vector2(Input.mousePosition.x / (float)Screen.width, Input.mousePosition.y / (float)Screen.width);

        _swipeDirection = new Vector2(endPos.x - _startSwipeMousePos.x, endPos.y - _startSwipeMousePos.y);
        _swipeDirection.Normalize();

        if (_swipeDirection.magnitude < MIN_SWIPE_DISTANCE) // Too short swipe
            return;

        if (Mathf.Abs(_swipeDirection.x) > Mathf.Abs(_swipeDirection.y))
        { // Horizontal swipe
            if (_swipeDirection.x > 0)
            {
                _swipeDirection = Vector2.right;
            }
            else
            {
                _swipeDirection = Vector2.left;
            }
        }
        else
        { // Vertical swipe
            if (_swipeDirection.y > 0)
            {
                _swipeDirection = Vector2.up;
            }
            else
            {
                _swipeDirection = Vector2.down;
            }
        }
    }

    private Vector3 SwapVector2ToVector3(Vector2 swipeVector)
    {
        return new Vector3(swipeVector.x, 0f, swipeVector.y);
    }

    private bool IsCorrectSwipeDirection(Vector3 swipeDirection)
    {
        float dotOffset = 0.1f;
        float bufDot = Vector3.Dot(swipeDirection, transform.forward);
        bool isVectorHasSameDirection = (bufDot < -1f + dotOffset || bufDot > 1f - dotOffset);
        return isVectorHasSameDirection;
    }

    private void LookAtSwipeDirection(Vector3 movementDirection)
    {
        transform.LookAt(transform.position + movementDirection);
    }

    IEnumerator MoveOnDirection(Vector3 direction, float speed, DRay collisionDRayLeft, DRay collisionDRayRight, DRay groundDRay, float moveDistance)
    {
        //Update Rays
        collisionDRayLeft.UpdateDRay();
        collisionDRayRight.UpdateDRay();
        groundDRay.UpdateDRay();

        if (groundDRay.IsHit && groundDRay.Hit.Value.collider.gameObject.TryGetComponent(out NavigationTile navigationTile))
        {
            Debug.Log("Catch the end of Game field");
            if (TryGetComponent<AnimalNavigationMovement>(out AnimalNavigationMovement animalNavigationMovement))
            {
                _freezControl = true;
                ParticleManager.Instance.ShowParticle(ParticleType.EmojiHappy, transform.position + Vector3.up * 1.5f, transform);
                animalNavigationMovement.StartNavigation(navigationTile, speed, groundDRay);
            }
        }
        else if ((!collisionDRayLeft.IsHit) && (!collisionDRayRight.IsHit))
        {
            _animal.PlayAnimation(AnimationStates.Run);

            //Movement
            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + direction * moveDistance;

            float step = (speed / moveDistance) * Time.fixedDeltaTime;
            float timer = 0;
            
            while (timer <= 1.0f)
            {
                timer += step;
                transform.position = Vector3.Lerp(startPos, endPos, timer);
                yield return null;
            }
            transform.position = endPos;

            // Next move step
            yield return StartCoroutine(MoveOnDirection(direction, speed, collisionDRayLeft, collisionDRayRight, groundDRay, moveDistance));
        }
        else
        {
            DHaptic.HapticMedium();

            bool shownHitEmoju = false;

            Animal targetAnimalSound = _animal;

            if (collisionDRayLeft.IsHit && collisionDRayLeft.Hit.Value.collider.gameObject.TryGetComponent(out HittableObject hittableObjectLeft))
            {
                ParticleManager.Instance.ShowParticle(ParticleType.Poof, transform.position + transform.forward * collisionDRayLeft.Distance);
                ParticleManager.Instance.ShowParticle(ParticleType.Stars, transform.position + Vector3.up * 1.5f);
                if (hittableObjectLeft.gameObject.TryGetComponent<Animal>(out Animal hittedAnimal))
                {
                    ParticleManager.Instance.ShowParticle(ParticleType.EmojiAngry, hittedAnimal.transform.position + Vector3.up * 1.5f);
                    ParticleManager.Instance.ShowParticle(ParticleType.EmojiDerp, transform.position + Vector3.up * 1.5f);

                    targetAnimalSound = hittedAnimal;
                }

                shownHitEmoju = true;

                _animal.HittableObjectComponent.Hit(direction.normalized);
                hittableObjectLeft.Hit(direction.normalized);
            }

            if (collisionDRayRight.IsHit && collisionDRayRight.Hit.Value.collider.gameObject.TryGetComponent(out HittableObject hittableObjectRight))
            {
                if (!shownHitEmoju)
                {
                    ParticleManager.Instance.ShowParticle(ParticleType.Poof, transform.position + transform.forward * collisionDRayRight.Distance);
                    ParticleManager.Instance.ShowParticle(ParticleType.Stars, transform.position + Vector3.up * 1.5f);
                    if (hittableObjectRight.gameObject.TryGetComponent<Animal>(out Animal hittedAnimal))
                    {
                        ParticleManager.Instance.ShowParticle(ParticleType.EmojiAngry, hittedAnimal.transform.position + Vector3.up * 1.5f);
                        ParticleManager.Instance.ShowParticle(ParticleType.EmojiDerp, transform.position + Vector3.up * 1.5f);

                        targetAnimalSound = hittedAnimal;
                    }
                }

                _animal.HittableObjectComponent.Hit(direction.normalized);
                hittableObjectRight.Hit(direction.normalized);
            }

            SoundManager.Instance.PlayAnimalSound(targetAnimalSound._animalType);

            shownHitEmoju = false;
        }

        _moved = false;

        _animal.PlayAnimation(AnimationStates.Idle);
    }
}