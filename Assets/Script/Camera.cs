using UnityEngine;
using UnityEngine.InputSystem;

[ExecuteAlways]
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Объект, за которым следует камера (обычно машина)")]
    [SerializeField] private Transform target;

    [Header("Camera offset")]
    [Tooltip("Базовое смещение камеры относительно машины (Y — высота, Z — отступ назад)")]
    [SerializeField] private Vector3 baseOffset = new Vector3(0f, 15f, -10f);

    [Header("Camera rotation")]
    [Tooltip("Максимальный угол поворота камеры вокруг машины (градусы)")]
    [SerializeField] private float maxRotationAngle = 45f;

    [Tooltip("Camera rotation speed when holding down the right mouse button")]
    [SerializeField] private float rotationSpeed = 150f;

    [Tooltip("Smooth return of the camera to its original position")]
    [SerializeField] private float rotationReturnSmoothTime = 0.3f;

    [Tooltip("Delay time before the camera returns after releasing the mouse (seconds)")]
    [SerializeField] private float rotationReturnDelay = 2f;

    private float currentRotationAngle;
    private float rotationVelocity;

    private float returnTimer = 0f;
    private bool isReturning = false;

    private void LateUpdate()
    {
        if (target == null) return;

        if (Application.isPlaying)
        {
            HandleRotation();
            UpdateCameraPosition();
        }
        else
        {
            UpdateCameraPosition();
        }
    }

    private void UpdateCameraPosition()
    {
        Vector3 directionBack = -Vector3.forward;
        Quaternion rotationAroundY = Quaternion.Euler(0f, currentRotationAngle, 0f);
        Vector3 rotatedDirection = rotationAroundY * directionBack;

        Vector3 offset = new Vector3(0f, baseOffset.y, 0f) + rotatedDirection * Mathf.Abs(baseOffset.z);
        transform.position = target.position + target.TransformDirection(offset);

        Vector3 lookDir = target.position - transform.position;
        if (lookDir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
    }

    private void HandleRotation()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.rightButton.isPressed)
        {
            float mouseX = mouse.delta.ReadValue().x; 
            currentRotationAngle += mouseX * rotationSpeed * Time.deltaTime;
            currentRotationAngle = Mathf.Clamp(currentRotationAngle, -maxRotationAngle, maxRotationAngle);

            returnTimer = 0f;
            isReturning = false;
        }
        else
        {
            if (!isReturning)
            {
                returnTimer += Time.deltaTime;
                if (returnTimer >= rotationReturnDelay)
                    isReturning = true;
            }

            if (isReturning)
            {
                currentRotationAngle = Mathf.SmoothDamp(
                    currentRotationAngle, 0f, ref rotationVelocity, rotationReturnSmoothTime);
            }
        }
    }
}
