using UnityEngine;
using TMPro;

public class BasketballTimer : MonoBehaviour
{
    public TMP_Text timerText;
    public GameObject gameOverPanel;
    public GameObject startButton;

    public Transform player;
    public Transform machine;

    public float activationDistance = 1.5f;
    public float timeRemaining = 60f;

    private float duration;
    private bool hasStarted = false;

    public bool IsRunning { get; private set; }

    void Awake()
    {
        duration = timeRemaining > 0
            ? timeRemaining : 60f;
    }

    void Start()
    {
        timeRemaining = duration;
        IsRunning = false;
        hasStarted = false;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (startButton != null)
            startButton.SetActive(false);

        Refresh();
    }

    void Update()
    {
        if (!hasStarted)
        {
            CheckDistance();
            return;
        }

        if (!IsRunning)
            return;

        timeRemaining = Mathf.Max(
            0f, timeRemaining - Time.deltaTime
        );

        if (timeRemaining <= 0f)
        {
            IsRunning = false;

            if (gameOverPanel != null)
                gameOverPanel.SetActive(true);
        }

        Refresh();
    }

    bool IsPlayerNear()
    {
        if (player == null || machine == null)
            return false;

        Vector3 playerPosition = player.position;
        Vector3 machinePosition = machine.position;

        playerPosition.y = 0f;
        machinePosition.y = 0f;

        float distance = Vector3.Distance(
            playerPosition, machinePosition
        );

        return distance <= activationDistance;
    }

    void CheckDistance()
    {
        if (startButton != null)
            startButton.SetActive(IsPlayerNear());
    }

    public void StartGame()
    {
        if (hasStarted || !IsPlayerNear())
            return;

        RestartTimer();
    }

    public void RestartTimer()
    {
        Time.timeScale = 1f;
        timeRemaining = duration;

        hasStarted = true;
        IsRunning = true;

        if (startButton != null)
            startButton.SetActive(false);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        Refresh();
    }

    void Refresh()
    {
        if (timerText != null)
        {
            timerText.text = "TIME : " +
                Mathf.CeilToInt(timeRemaining);
        }
    }
}