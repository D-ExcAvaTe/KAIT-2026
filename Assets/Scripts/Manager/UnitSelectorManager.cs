using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class UnitSelectorManager : MonoBehaviour
{

    private void Update()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        
        Physics.Raycast(ray, out RaycastHit hit, 20f);

        Debug.Log(hit.transform.gameObject.GetInstanceID());
    }
}
