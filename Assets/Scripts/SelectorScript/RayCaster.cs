using System;
using Unity.Mathematics;
using UnityEngine;

public abstract class Raycaster : MonoBehaviour
{
    private GameObject _outlinedObject;

    [SerializeField] private int timeToSelect = 3;
    private float _pointedOnTimer = 0;

    protected abstract Ray GetRay();

    protected virtual void Update()
    {
        RayCaster(GetRay());
    }
    private void SetOutline(GameObject obj, bool enabled)
    {
        if (obj != null && obj.TryGetComponent(out Outline outline))
        {
            outline.enabled = enabled;
        }
    }

    protected virtual void RayCaster(Ray ray)
    {
        if (Physics.Raycast(ray, out RaycastHit hit, math.INFINITY) && hit.transform.CompareTag("Selectable"))
        {
            GameObject hitObject = hit.transform.gameObject;
            if (hitObject == _outlinedObject)
            {
                _pointedOnTimer += Time.deltaTime;
            }
            else
            {
                SetOutline(_outlinedObject, false);
                _outlinedObject = hitObject;
                SetOutline(_outlinedObject, true);
                _pointedOnTimer = 0;
            }
        }
        else
        {
            SetOutline(_outlinedObject, false);
            _outlinedObject = null;
            _pointedOnTimer = 0;
        }
    }
}
