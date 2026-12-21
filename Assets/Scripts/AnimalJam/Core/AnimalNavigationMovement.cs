using System.Collections;
using UnityEngine;
using D2D;
using D2D.Core;
using DG.Tweening;
using static D2D.Utilities.CommonGameplayFacade;


public class AnimalNavigationMovement : MonoBehaviour
{
    private NavigationTile nextNavigationTile, previousNavigationTile;
    [SerializeField] Animal _animal;

    private void Awake()
    {
        _animal = GetComponent<Animal>();
    }

    public void StartNavigation(NavigationTile navigationTile, float speed, DRay groundDRay)
    {
        StartCoroutine(MoveToTheNextNavigationTile(navigationTile, speed, groundDRay));
    }

    IEnumerator MoveToTheNextNavigationTile(NavigationTile targetNavigationTile, float speed, DRay groundDRay)
    {
        //Raycast Update
        groundDRay.UpdateDRay();

        if (groundDRay.IsHit && groundDRay.Hit.Value.collider.gameObject.TryGetComponent<NavigationTile>(out nextNavigationTile))
        {
            //wait until it will be free
            while (nextNavigationTile.Employed == true && nextNavigationTile.OwnersName != gameObject.name)
            {
                // Idle animation
                _animal.PlayAnimation(AnimationStates.Idle);
                yield return new WaitForFixedUpdate();
            }

            //Set employed bollean navigation tile
            if(previousNavigationTile != null)
            {
                previousNavigationTile.SetEmployedWithNeighbors(false, gameObject.name);
            }
            targetNavigationTile.SetEmployedWithNeighbors(true, gameObject.name);

            // Run animation
            _animal.PlayAnimation(AnimationStates.Run);

            //Movement
            Vector3 direction = (targetNavigationTile.transform.position - transform.position).normalized;
            float moveDistance = direction.magnitude;
            float step = (speed / moveDistance) * Time.fixedDeltaTime;
            float timer = 0;

            Vector3 startPos = transform.position;
            Vector3 endPos = targetNavigationTile.transform.position;

            Quaternion startRotation = transform.rotation;
            Quaternion endRotation = targetNavigationTile.transform.rotation;

            while (timer <= 1.0f)
             {
                 timer += step;
                 transform.position = Vector3.Lerp(startPos, endPos, timer);
                 transform.rotation = Quaternion.Lerp(startRotation, endRotation, timer);
                 yield return null;
             }

             transform.position = endPos;
             transform.rotation = endRotation;

            previousNavigationTile = targetNavigationTile;

            yield return StartCoroutine(MoveToTheNextNavigationTile(nextNavigationTile, speed, groundDRay));
        }
        else
        {
            // Idle animation
            _animal.PlayAnimation(AnimationStates.Run);

            DHaptic.HapticMedium();

            SoundManager.Instance.PlayGetFinishSound();

            MainCanvasMark _mainCanvas = _level.ChildrenGet<MainCanvasMark>();
            _mainCanvas.ShowAnimalExitParticle();

            previousNavigationTile.SetEmployedWithNeighbors(false, gameObject.name);
            _animal.DestroyAnimal();
        }
    }
}
