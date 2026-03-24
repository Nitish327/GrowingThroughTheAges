using UnityEngine;

public class VoiceTrigger : MonoBehaviour
{
    public AudioSource audioSource;

    static AudioSource currentVoice;

    void Start()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("player"))
        {
            if (currentVoice != null && currentVoice.isPlaying)
            {
                currentVoice.Stop();
            }

            audioSource.Play();
            currentVoice = audioSource;
        }
    }
}