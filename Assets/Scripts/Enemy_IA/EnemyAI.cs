using Unity.Netcode;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("Configuración del enemigo")]
    public Transform player;
    public PuppetRunner puppetRunner;

    [Range(0f, 1f)]
    public float speedMultiplier = 0.95f;

    [Header("Persecución")]
    public float maxDistance = 10f;
    public float extraAcceleration = 3f;
    public float maxExtraSpeed = 10f;

    private float extraSpeed = 0f;
    private bool atrapado = false;

    void Update()
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager != null && networkManager.IsListening && !networkManager.IsServer)
            return;

        if (atrapado || player == null || puppetRunner == null)
            return;

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance > maxDistance)
        {
            extraSpeed = Mathf.Min(
                extraSpeed + extraAcceleration * Time.deltaTime,
                maxExtraSpeed
            );
        }
        else
        {
            extraSpeed = Mathf.MoveTowards(
                extraSpeed,
                0f,
                extraAcceleration * Time.deltaTime
            );
        }

        direction.Normalize();

        float speed = puppetRunner.BaseSpeed * speedMultiplier + extraSpeed;

        transform.position += direction * speed * Time.deltaTime;

        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            atrapado = true;
            puppetRunner.Die();
            GameManager.instance.GameOver();
        }
    }
}