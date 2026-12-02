using UnityEngine;

public class BasketballSound : MonoBehaviour
{
    public AudioSource audioSource;

    public void PlayScoreSound()
    {
        audioSource.Play();
    }
}