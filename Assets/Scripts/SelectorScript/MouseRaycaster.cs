using Unity.Mathematics;
using UnityEngine;

public class MouseRaycaster : Raycaster
{
    protected override Ray GetRay()
    {
        return Camera.main.ScreenPointToRay(Input.mousePosition);
    }
}