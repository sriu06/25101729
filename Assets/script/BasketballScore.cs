using UnityEngine;
using TMPro;

public class BasketballScore : MonoBehaviour
{
    public TextMeshProUGUI scoreText;
    private int score = 0;

    private void Start()
    {
        UpdateScore();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Basketball"))
        {
            score += 2;
            UpdateScore();
        }
    }

    private void UpdateScore()
    {
        scoreText.text = "SCORE : " + score;
    }
}