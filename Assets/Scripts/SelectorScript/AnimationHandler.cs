using System;
using UnityEngine;

public class AnimationHandler : MonoBehaviour
{
    private void OnEnable()
    {
        core.EventSystem.GazeSelected += ObjectSelected;
    }

    private void OnDisable()
    {
        core.EventSystem.GazeSelected -= ObjectSelected;
    }

    private void ObjectSelected(GameObject obj)
    {
        NeedStorySelected(obj);
        CraftStorySelected(obj);
        SocialStorySelected(obj);
    }

    private void NeedStorySelected(GameObject selectedObj)
    {
        if (!selectedObj.CompareTag("Need")) return;
        print("Need story selected!");
    }
    private void CraftStorySelected(GameObject selectedObj)
    {
        if (!selectedObj.CompareTag("Craft")) return;
        print("Craft story selected!");
    }
    private void SocialStorySelected(GameObject selectedObj)
    {
        if (!selectedObj.CompareTag("Social")) return;
        print("Social story selected!");
    }
}
