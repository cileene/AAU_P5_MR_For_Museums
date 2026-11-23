using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;

public abstract class Raycaster : MonoBehaviour
{
    private GameObject _outlinedObject;

    [SerializeField] private int timeToSelect = 2;
    
    private Color _color;

    private float _pointedOnTimer = 0;

    private float _selectionCompletionOutline => (_pointedOnTimer/timeToSelect) 
                                                 * FindAnyObjectByType<PointerSetup>().OutlineWidth;
    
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
            core.EventSystem.RaiseGazeSelected(_outlinedObject);
            _pointedOnTimer = 0;
        }
    }
    private void SetOutline(GameObject obj, bool enabled)
    {
        if (obj == null) return;
        if (obj.TryGetComponent(out Outline outline))
        {
            outline.enabled = enabled;
        }

    }

    private void SetGrowingOutline(GameObject obj, bool enabled)
    {
        if (obj == null) return;
        if (obj.TryGetComponent(out GrowingOutline growingOutline))
        {
            if (enabled)
            {
                growingOutline.OutlineWidth = _selectionCompletionOutline;
                //print($"Setting outline to: {_selectionCompletionOutline}");
            }
            else
            {
                growingOutline.OutlineWidth = 0;
            }
            growingOutline.enabled = enabled;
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
                SetGrowingOutline(_outlinedObject, true);
            }
            else
            {
                _pointedOnTimer = 0;
                SetOutline(_outlinedObject, false);
                SetGrowingOutline(_outlinedObject, false);
                _outlinedObject = hitObject;
                SetOutline(_outlinedObject, true);
                SetGrowingOutline(_outlinedObject, true);
            }
        }
        else
        {
            _pointedOnTimer = 0;
            SetOutline(_outlinedObject, false);
            SetGrowingOutline(_outlinedObject, false);
            _outlinedObject = null;
        }
    }
}