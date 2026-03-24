using UnityEngine;

public class DelayedAudioPlayer : MonoBehaviour
{
    public float delayTime = 12f; // Public variable to adjust the delay in the Inspector
    private AudioSource audioSource;

    void Start()
    {
        // Get the AudioSource component attached to the GameObject
        audioSource = GetComponent<AudioSource>();

        // Play the audio clip with the specified delay in seconds
        audioSource.PlayDelayed(delayTime);
    }
}
