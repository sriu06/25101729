using UnityEngine;
using UnityEngine.InputSystem;

public class BasketballRestart : MonoBehaviour
{
    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.rKey.wasPressedThisFrame)
        {
            RestartGame();
        }
    }

    public void RestartGame()
    {
        Debug.Log("RestartGame ½ÇÇà");

        Time.timeScale = 1f;

        foreach (var ball in FindObjectsByType<BasketballReset>(
            FindObjectsSortMode.None))
        {
            ball.ResetBall();
        }

        foreach (var score in FindObjectsByType<BasketballScore>(
            FindObjectsSortMode.None))
        {
            score.ResetScore();
        }

        foreach (var timer in FindObjectsByType<BasketballTimer>(
            FindObjectsSortMode.None))
        {
            timer.RestartTimer();
        }
    }
}