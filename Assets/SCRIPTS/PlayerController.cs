using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private PlayerMovement _movement;
    private Camera _mainCamera;
    private bool _moveUp, _moveRight, _moveLeft, _moveDown;

    [SerializeField] private float sensitivity = 2f;
    private float _pitch;

    void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        _mainCamera = FindAnyObjectByType<Camera>();
    }
    void Start()
    {
        Cursor.visible = false;
    }

    void Update()
    {
        _moveUp = Input.GetKey(KeyCode.W);
        _moveRight = Input.GetKey(KeyCode.D);
        _moveLeft = Input.GetKey(KeyCode.A);
        _moveDown = Input.GetKey(KeyCode.S);

        Look();
    }
    void FixedUpdate()
    {
        _movement.Move(DirectionInput());
    }
    private void Look()
    {
        float mouseX = Input.GetAxis("Mouse X") * sensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity;

        transform.Rotate(0f, mouseX, 0f); 
        _pitch = Mathf.Clamp(_pitch - mouseY, -80f, 80f);
        _mainCamera.transform.localEulerAngles = new Vector3(_pitch, 0f, 0f); 
    }

    private Vector3 DirectionInput()
{
    float x = 0f;
    float z = 0f;

    if (_moveRight) x = 1f;
    if (_moveLeft) x = -1f;
    if (_moveUp) z = 1f;
    if (_moveDown) z = -1f;

    return new Vector3(x, 0f, z);
}
}
