using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class UIClickDetection : MonoBehaviour
{
    private void Update()
    {
        // Detect if the user clicked on the screen
        if (Input.GetMouseButtonDown(0)) // Left-click
        {
            PointerEventData pointerData = new PointerEventData(EventSystem.current);
            pointerData.position = Input.mousePosition; // Set the position of the pointer to the mouse position

            List<RaycastResult> results = new List<RaycastResult>(); // List to store raycast results
            EventSystem.current.RaycastAll(pointerData, results); // Perform the raycast on all UI elements

            if (results.Count > 0) // If we hit any UI element
            {
                // Get the first result (top-most UI element clicked)
                GameObject clickedObject = results[0].gameObject;
                // Get clicked object and its hierarchy safely
                Transform clickedObjectParent = clickedObject.transform.parent;
                Transform clickedObjectGrandparent = clickedObjectParent != null ? clickedObjectParent.parent : null;
                Transform clickedObjectGreatGrandparent = clickedObjectGrandparent != null ? clickedObjectGrandparent.parent : null;
                Transform clickedObjectGreatGreatGrandparent = clickedObjectGreatGrandparent != null ? clickedObjectGreatGrandparent.parent : null;

                // Log the clicked object and its ancestors safely
                Debug.Log("Clicked on UI Element: " + clickedObject.name
                    + (clickedObjectParent != null ? " and its parent is " + clickedObjectParent.name : " and no parent")
                    + (clickedObjectGrandparent != null ? " and its grandparent is " + clickedObjectGrandparent.name : " and no grandparent")
                    + (clickedObjectGreatGrandparent != null ? " and its great-grandparent is " + clickedObjectGreatGrandparent.name : " and no great-grandparent")
                    + (clickedObjectGreatGreatGrandparent != null ? " and its great-great-grandparent is " + clickedObjectGreatGreatGrandparent.name : " and no great-great-grandparent"));

                // Debug.Log("Clicked on UI Element: " + clickedObject.name + "and its parent is " + clickedObject.transform.parent.name + " and its grandparent is " + clickedObject.transform.parent.parent.name 
                //     + " and its great-grandparent is " + clickedObject.transform.parent.parent.parent.name  + " and its great-great-grandparent is " + clickedObject.transform.parent.parent.parent.parent.name); // Log the clicked object's name
            }
            else
            {
                Debug.Log("Clicked on nothing");
            }
        }
    }
}
