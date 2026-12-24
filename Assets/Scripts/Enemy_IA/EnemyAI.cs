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
    [SerializeField] private float catchUpPerSpeedLost = 1.5f;
    [SerializeField] private float catchUpDecay = 1.5f;
    [SerializeField] private float maxExtraSpeed = 4f;

    private float extraSpeed;
    private float lastRunnerSpeed;
    private bool runWasActive;
    private bool atrapado = false;

    void Update()
    {
        if (GameManager.instance == null || !GameManager.instance.IsRunActive)
        {
            runWasActive = false;
            return;
        }

        if (!runWasActive)
        {
            runWasActive = true;
            extraSpeed = 0f;
            lastRunnerSpeed = puppetRunner != null ? puppetRunner.CurrentSpeed : 0f;
            atrapado = false;
        }

        if (atrapado || player == null || puppetRunner == null)
            return;

        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        float distance = direction.magnitude;
        if (distance <= Mathf.Epsilon)
            return;

        direction /= distance;
        float currentRunnerSpeed = puppetRunner.CurrentSpeed;
        float speedLost = lastRunnerSpeed - currentRunnerSpeed;
        if (speedLost > 0.05f)
        {
            extraSpeed = Mathf.Min(
                extraSpeed + speedLost * catchUpPerSpeedLost,
                maxExtraSpeed
            );
        }

        lastRunnerSpeed = currentRunnerSpeed;
        extraSpeed = Mathf.MoveTowards(extraSpeed, 0f, catchUpDecay * Time.deltaTime);
        float speed = Mathf.Max(0f, currentRunnerSpeed * speedMultiplier + extraSpeed);
        transform.position += direction * speed * Time.deltaTime;

        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (!runWasActive ||
            (networkManager != null && networkManager.IsListening && !networkManager.IsServer))
        {
            return;
        }

        if (other.CompareTag("Player") && puppetRunner != null)
        {
            atrapado = true;
            puppetRunner.Die();
        }
    }
}