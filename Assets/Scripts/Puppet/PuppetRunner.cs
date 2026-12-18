using UnityEngine;

public class PuppetRunner : MonoBehaviour
{
    [SerializeField] private float startSpeed = 5f;
    [SerializeField] private float maxSpeed = 12f;
    [SerializeField] private float acceleration = 0.2f;

    public float CurrentSpeed { get; private set; }

    private void Start()
    {
        CurrentSpeed = startSpeed;
    }

    private void Update()
    {
        CurrentSpeed = Mathf.Min(CurrentSpeed + acceleration * Time.deltaTime, maxSpeed);
        transform.position += Vector3.forward * (CurrentSpeed * Time.deltaTime);
    }
}

