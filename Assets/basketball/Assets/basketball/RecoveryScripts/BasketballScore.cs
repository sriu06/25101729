using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class BasketballScore : MonoBehaviour
{
    public TMP_Text scoreText;
    public int pointsPerBasket = 2;
    public int Score { get; private set; }
    private readonly Dictionary<Rigidbody,float> lastScore = new();
    private BasketballTimer timer;
    private BasketballSound sound;
    void Awake() { timer = GetComponent<BasketballTimer>(); sound = GetComponent<BasketballSound>(); }
    void Start() { ResetScore(); }
    public void ResetScore() { Score = 0; lastScore.Clear(); Refresh(); }
    void OnTriggerEnter(Collider other) { TryScore(other); }
    void OnTriggerStay(Collider other) { TryScore(other); }
    void TryScore(Collider other)
    {
        if (timer && !timer.IsRunning) return;
        Rigidbody ball = other.attachedRigidbody;
        if (!ball || !ball.GetComponent<BasketballReset>()) return;
        if (ball.linearVelocity.y >= -0.05f) return;
        if (lastScore.TryGetValue(ball, out float last) && Time.time - last < 1f) return;
        lastScore[ball] = Time.time;
        Score += pointsPerBasket;
        Refresh();
        if (sound) sound.PlayScore();
    }
    void Refresh() { if (scoreText) scoreText.text = "SCORE : " + Score; }
}
