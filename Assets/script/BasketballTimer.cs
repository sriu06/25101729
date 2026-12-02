using UnityEngine;
using TMPro;

public class BasketballTimer : MonoBehaviour
{
    public TextMeshProUGUI timerText;
    public GameObject gameOverPanel;
    public float timeRemaining = 60f;

    void Start()
    {
        gameOverPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (timeRemaining > 0)
        {
            timeRemaining -= Time.deltaTime;
            timerText.text = "TIME : " + Mathf.Ceil(timeRemaining);
        }
        else
        {
            timeRemaining = 0;
            timerText.text = "TIME : 0";
            gameOverPanel.SetActive(true);
            Time.timeScale = 0f;
        }
    }
}