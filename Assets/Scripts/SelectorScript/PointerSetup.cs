using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class PointerSetup : MonoBehaviour
{
    [SerializeField] private bool inputIsMouse;
    private GameObject pointerScriptHolder;

    private void Start()
    {
        if (Camera.main == null)
        {
            print("Scene has no camera!");
            return;
        } //TODO: Implement checking for other types of cameras
        
        pointerScriptHolder = new GameObject();
        
        foreach (var obj in GameObject.FindGameObjectsWithTag("Selectable"))
        {
            if (!obj.TryGetComponent(out Outline outline)) outline = obj.AddComponent<Outline>();
            outline.enabled = false;
        }
        
        if (inputIsMouse)
        {
            pointerScriptHolder.AddComponent<MouseRaycaster>();
        }
        else
        {
            throw new NotImplementedException();
        }
    }
}
