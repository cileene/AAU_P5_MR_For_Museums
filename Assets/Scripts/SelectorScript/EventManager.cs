using System;
using UnityEngine;
using UnityEngine.Events;

public static class EventManager
{
    public static event Action<GameObject> ObjectSelected;

    public static void RaiseObjectSelected(GameObject obj)
    {
        ObjectSelected?.Invoke(obj);
    }
}
