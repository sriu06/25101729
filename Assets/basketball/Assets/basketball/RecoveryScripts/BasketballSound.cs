using UnityEngine;

public class BasketballSound : MonoBehaviour
{
    public AudioSource audioSource;
    private AudioClip fallback;
    void Awake()
    {
        if (!audioSource) audioSource = GetComponent<AudioSource>();
        if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
        if (!audioSource.clip)
        {
            int rate = 22050, count = rate / 5;
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                data[i] = 0.18f * Mathf.Sin(2 * Mathf.PI * (i < count / 2 ? 660 : 880) * t) * Mathf.Sin(Mathf.PI * i / count);
            }
            fallback = AudioClip.Create("Basket score", count, 1, rate, false);
            fallback.SetData(data, 0);
        }
    }
    public void PlayScore()
    {
        if (audioSource.clip) audioSource.PlayOneShot(audioSource.clip);
        else if (fallback) audioSource.PlayOneShot(fallback);
    }
    void OnDestroy() { if (fallback) Destroy(fallback); }
}
