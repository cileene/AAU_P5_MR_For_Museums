using System;
using UnityEngine;

public class MousePointerScript : MonoBehaviour
{
    private void OnEnable()
    {
        GetComponent<Outline>().enabled = false;
    }

    private void OnMouseEnter()
    {
        GetComponent<Outline>().enabled = true;
        print("Moused over object");
    }

    private void OnMouseExit()
    {
        GetComponent<Outline>().enabled = false;
        print("Stopped mousing over object");
    }
}
