using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class CollisionSound : MonoBehaviour
{
    [Header("Collision Sounds")]
    public AudioClip[] collisionSounds;

    [Header("Animation Sounds")]
    public AudioClip[] animationSounds;

    public float volume = 1f;

    [Header("Pitch Random")]
    public float minPitch = 0.9f;
    public float maxPitch = 1.1f;

    [Header("Impact Settings")]
    public float minImpactForce = 2f;

    [SerializeField] private AudioSource audioSource;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
    }

    private void OnCollisionEnter(Collision collision)
    {

        float impactForce = collision.relativeVelocity.magnitude;

        if (impactForce < minImpactForce)
            return;

        PlayRandomCollisionSound();
    }

    // --- COLISIÓN ---

    private void PlayRandomCollisionSound()
    {
        if (collisionSounds == null || collisionSounds.Length == 0)
            return;

        audioSource.pitch = Random.Range(minPitch, maxPitch);

        AudioClip clip =
            collisionSounds[Random.Range(0, collisionSounds.Length)];

        audioSource.PlayOneShot(clip, volume);
    }

    // --- ANIMACIÓN ---
    public void PlayRandomAnimationSound()
    {
        if (animationSounds == null || animationSounds.Length == 0)
            return;

        audioSource.pitch = Random.Range(minPitch, maxPitch);

        AudioClip clip =
            animationSounds[Random.Range(0, animationSounds.Length)];

        audioSource.PlayOneShot(clip, volume);
    }
}