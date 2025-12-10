using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlanetRotator : MonoBehaviour
{
    [Tooltip("Rotation speed multiplier")]
    public float rotationSpeed = 1f;

    [Tooltip("Damping for smooth rotation stop")]
    public float damping = 5f;

    private Vector3 _currentRotationVelocity;
    private Vector3 _targetRotationVelocity;
    private bool _isDragging;

    void Update()
    {
        HandleInput();
        ApplyRotation();
    }

    void HandleInput()
    {
        float mouseX = 0f;
        float mouseY = 0f;
        bool isDragStart = false;
        bool isDragEnd = false;

        #if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame) isDragStart = true;
            if (Mouse.current.leftButton.wasReleasedThisFrame) isDragEnd = true;
            
            if (_isDragging)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                mouseX = delta.x * 0.1f; 
                mouseY = delta.y * 0.1f;
            }
        }
        #elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0)) isDragStart = true;
        if (Input.GetMouseButtonUp(0)) isDragEnd = true;

        if (_isDragging)
        {
            mouseX = Input.GetAxis("Mouse X");
            mouseY = Input.GetAxis("Mouse Y");
        }
        #endif

        if (isDragStart)
        {
            _isDragging = true;
        }
        else if (isDragEnd)
        {
            _isDragging = false;
            _targetRotationVelocity = Vector3.zero;
        }

        if (_isDragging && (Mathf.Abs(mouseX) > 0.001f || Mathf.Abs(mouseY) > 0.001f))
        {
            // Inverted mouseX to fix direction
            Vector3 upRotation = Vector3.up * mouseX;
            Vector3 rightRotation = Vector3.right * mouseY;
            _targetRotationVelocity = (upRotation + rightRotation) * rotationSpeed * 10f;
        }
    }

    void ApplyRotation()
    {
        // Smoothly interpolate current velocity towards target
        _currentRotationVelocity = Vector3.Lerp(_currentRotationVelocity, _targetRotationVelocity, Time.deltaTime * damping);

        // Apply rotation if there is significant velocity
        if (_currentRotationVelocity.sqrMagnitude > 0.001f)
        {
            Transform camTransform = Camera.main != null ? Camera.main.transform : null;

            if (camTransform != null)
            {
                transform.Rotate(camTransform.up, -_currentRotationVelocity.y, Space.World);
                transform.Rotate(camTransform.right, _currentRotationVelocity.x, Space.World);
            }
            else
            {
                transform.Rotate(Vector3.up, -_currentRotationVelocity.y, Space.World);
                transform.Rotate(Vector3.right, _currentRotationVelocity.x, Space.World);
            }
        }
    }
}
