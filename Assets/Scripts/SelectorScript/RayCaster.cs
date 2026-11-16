using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;

public abstract class Raycaster : MonoBehaviour
{
    private GameObject _outlinedObject;

    [SerializeField] private int timeToSelect = 2;
    private float _pointedOnTimer = 0;
    private LayerMask _selectableLayer;
    

    protected abstract Ray GetRay();

    protected void Start()
    {
        _selectableLayer = FindAnyObjectByType<PointerSetup>().selectableLayer;
    }

    protected virtual void Update()
    {
        RayCaster(GetRay());
        
        if (_pointedOnTimer >= timeToSelect)
        {
            EventManager.RaiseObjectSelected(_outlinedObject);
            _pointedOnTimer = 0;
        }
    }
    private void SetOutline(GameObject obj, bool enabled)
    {
        if (obj != null && obj.TryGetComponent(out Outline outline))
        {
            outline.enabled = enabled;
        }
    }

    private void RayCaster(Ray ray)
    {
        if (Physics.Raycast(ray, out RaycastHit hit, math.INFINITY, layerMask: _selectableLayer))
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
