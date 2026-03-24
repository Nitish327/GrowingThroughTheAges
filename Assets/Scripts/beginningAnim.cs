using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class beginningAnim : MonoBehaviour
{
    public Text countdown;
    public AudioSource tickSound;

    public PlayerController player;
    public GameObject panel;

    public float startInterval = 2.5f;   
    public float endInterval = 0.01f;     
    public float duration = 15f;         

    private float timer;
    private int year = 2026;

    private string text = "10 BC";
    private bool isRunning = true;

    void Start()
    {
        timer = 0f;

        player.isActive = false;

        StartCoroutine(Countdown());
    }

    IEnumerator Countdown()
    {
        while (year > 0 && isRunning)
        {
            float t = timer / duration;
            t = Mathf.Clamp01(t);

            // 🔥 Dramatic curve (slow → extremely fast)
            float curve = Mathf.Pow(t, 3.5f);

            float currentInterval = Mathf.Lerp(startInterval, endInterval, curve);

            yield return StartCoroutine(AnimateYearChange(currentInterval));

            year--;

            UpdateText();

            timer += currentInterval;
        }

        if (year <= 0)
        {
            yield return new WaitForSeconds(1f);

            player.isActive = true;

            if (panel != null)
                panel.SetActive(false);

            if (countdown != null)
                countdown.gameObject.SetActive(false);
        }

        yield break;
    }

    IEnumerator AnimateYearChange(float interval)
    {
        if (tickSound != null)
        {
            
            float t = Mathf.Clamp01(timer / duration);
            tickSound.pitch = Mathf.Lerp(0.5f, 3.0f, t);

            tickSound.Play();
        }

        yield return new WaitForSeconds(interval);
    }

    void UpdateText()
    {
        if (year > 0)
        {
            countdown.text = year.ToString();
        }
        else
        {
            countdown.text = text;
        }
    }
}