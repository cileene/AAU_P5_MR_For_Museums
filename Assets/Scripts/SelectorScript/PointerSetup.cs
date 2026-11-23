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
    [SerializeField] private float outlineWidth = 20;
    [SerializeField, Range(0f, 1f)] private float staticOutlineOpacity = 0.2f;

    public float OutlineWidth
    {
        get => outlineWidth;
    }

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
            var outline = obj.AddComponent<Outline>();
            print("added outline");
            outline.OutlineWidth = outlineWidth;
            outline.OutlineColor = new Color(1f, 1f, 1f, staticOutlineOpacity);
            outline.enabled = false;
            var growingOutline = obj.AddComponent<GrowingOutline>();
            growingOutline.OutlineWidth = 0;
            growingOutline.enabled = false;
        }

        _animationHandlerHolder.AddComponent<AnimationHandler>();
        
        if (inputIsMouse)
        {
            _pointerScriptHolder.AddComponent<MouseRaycaster>();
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
