using UnityEngine;
using UnityEngine.InputSystem;

public class DragLook : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform; 
    [SerializeField] private float sensitivity = 0.15f;

    private float _pitch;

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.isPressed) return;

        Vector2 delta = mouse.delta.ReadValue();

        transform.Rotate(0f, delta.x * sensitivity, 0f);              
        _pitch = Mathf.Clamp(_pitch - delta.y * sensitivity, -80f, 80f);
        cameraTransform.localEulerAngles = new Vector3(_pitch, 0f, 0f); 
    }
}