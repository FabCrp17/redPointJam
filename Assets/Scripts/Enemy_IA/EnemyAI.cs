
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("Configuración del enemigo")]
    public Transform player;
    public float speed = 5f;

    private bool atrapado = false;

    void Update()
    {
        // Si el enemigo atrapó al jugador,
        // deja de moverse.
        if (atrapado || player == null)
            return;

        // Calculamos la dirección hacia el jugador.
        Vector3 direction = player.position - transform.position;

        // Evitamos modificar la altura del enemigo.
        direction.y = 0f;

        // Normalizamos la dirección para mantener
        // una velocidad constante.
        direction.Normalize();

        // Movemos al enemigo hacia el jugador.
        transform.position += direction * speed * Time.deltaTime;

        // El enemigo mira hacia el jugador.
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Comprobamos si el enemigo tocó al jugador.
        if (other.CompareTag("Player"))
        {
            atrapado = true;

            // Activamos la pantalla de derrota.
            GameManager.instance.GameOver();
        }
    }
}
