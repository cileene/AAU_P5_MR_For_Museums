using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class PointerSetup : MonoBehaviour
{
    [SerializeField] private bool inputIsMouse;
    private GameObject _pointerScriptHolder;
    private GameObject _animationHandlerHolder;
    public LayerMask selectableLayer;
    [SerializeField] private float outlineWidth = 40;
    [SerializeField, Range(0f, 1f)] private float staticOutlineOpacity = 0.6f;

    private void Start()
    {
        if (Camera.main == null)
        {
            print("Scene has no camera!");
            return;
        } //TODO: Implement checking for other types of cameras
        
        _pointerScriptHolder = new GameObject();
        _animationHandlerHolder = new GameObject();
        
        
        foreach (var obj in FindSelectableObjects())
        {
            if (obj.TryGetComponent<selection.GazeOutline>(out _)) continue; // already set up in its scene
            if (!obj.TryGetComponent<Outline>(out _)) obj.AddComponent<Outline>();
            if (!obj.TryGetComponent<GrowingOutline>(out _)) obj.AddComponent<GrowingOutline>();
            var outline = obj.AddComponent<selection.GazeOutline>();
            outline.maxWidth = outlineWidth;
            outline.staticOpacity = staticOutlineOpacity;
        }

        _animationHandlerHolder.AddComponent<AnimationHandler>();

        if (inputIsMouse)
        {
            _pointerScriptHolder.AddComponent<MouseRaycaster>().selectableLayer = selectableLayer;
        }
        else
        {
            throw new NotImplementedException();
        }
    }

    private List<GameObject> FindSelectableObjects()
    {
        var allObjects = FindObjectsByType<GameObject>() as GameObject[];
        List<GameObject> selectableObjects = new();
        foreach (var obj in allObjects)
        {
            if (obj.layer == LayerMask.NameToLayer(selectableLayer.ToString()))
                selectableObjects.Add(obj);
        }
        return selectableObjects;
    }
}
