using System;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private Rigidbody _rb;
    [SerializeField] private float charSpeed = 5f;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }
    void Start()
    {
        _rb.freezeRotation = true;
    }
    
    public void Move(Vector3 direction)
    {
        Vector3 velocity = Vector3.zero;

        if (direction != Vector3.zero)
        {
            Vector3 worldDir = transform.TransformDirection(direction.normalized);
            velocity = worldDir * charSpeed;
        }

        _rb.linearVelocity = new Vector3(velocity.x, _rb.linearVelocity.y, velocity.z);
    }
}
