using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(AudioSource))]
public class GameManager : MonoBehaviour
{
    [Header("Round settings")]
    [SerializeField, Min(1f)] private float roundDuration = 60f;
    [SerializeField, Min(1)] private int pointsPerDelivery = 10;
    [SerializeField, Min(1)] private int startingLives = 3;

    [Header("Speed bonus")]
    [SerializeField, Min(1)] private int deliveriesPerBonus = 3;
    [SerializeField, Min(1f)] private float bonusMultiplier = 1.25f;
    [SerializeField, Min(0.1f)] private float bonusDuration = 5f;

    [Header("Sound effects")]
    [SerializeField] private AudioClip correctDeliverySound;
    [SerializeField] private AudioClip wrongDeliverySound;
    [SerializeField] private AudioClip bonusBellSound;

    [Header("UI events")]
    public UnityEvent onRoundStarted = new UnityEvent();
    public UnityEvent<int> onSecondsChanged = new UnityEvent<int>();
    public UnityEvent<int, int> onScoreChanged = new UnityEvent<int, int>();
    public UnityEvent<int> onLivesChanged = new UnityEvent<int>();
    public UnityEvent<int, int> onRoundFinished = new UnityEvent<int, int>();

    private readonly HashSet<int> processedGifts = new HashSet<int>();
    private AudioSource effectsSource;
    private int displayedSeconds;
    private float bonusTimeRemaining;
    private int nextTestGiftId;

    public bool IsRoundActive { get; private set; }
    public float TimeRemaining { get; private set; }
    public int Score { get; private set; }
    public int SuccessfulDeliveries { get; private set; }
    public int Lives { get; private set; }
    public float SpeedMultiplier { get; private set; } = 1f;

    private void Awake()
    {
        effectsSource = GetComponent<AudioSource>();
    }

    [ContextMenu("Test Start or Restart")]
    public void StartRound()
    {
        if (!Application.isPlaying) return;

        processedGifts.Clear();
        nextTestGiftId = 0;
        Score = 0;
        SuccessfulDeliveries = 0;
        Lives = startingLives;
        SpeedMultiplier = 1f;
        bonusTimeRemaining = 0f;
        TimeRemaining = roundDuration;
        displayedSeconds = Mathf.CeilToInt(TimeRemaining);
        IsRoundActive = true;

        Debug.Log($"Round started. Lives: {Lives}");
        onRoundStarted.Invoke();
        onScoreChanged.Invoke(Score, SuccessfulDeliveries);
        onLivesChanged.Invoke(Lives);
        onSecondsChanged.Invoke(displayedSeconds);
    }

    private void Update()
    {
        if (!IsRoundActive) return;

        TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
        int seconds = Mathf.CeilToInt(TimeRemaining);

        if (seconds != displayedSeconds)
        {
            displayedSeconds = seconds;
            onSecondsChanged.Invoke(seconds);
        }

        if (TimeRemaining <= 0f)
        {
            FinishRound();
            return;
        }

        if (bonusTimeRemaining > 0f)
        {
            bonusTimeRemaining = Mathf.Max(0f, bonusTimeRemaining - Time.deltaTime);

            if (bonusTimeRemaining <= 0f)
            {
                SpeedMultiplier = 1f;
                Debug.Log("Speed bonus finished");
            }
        }
    }

    public void RegisterDelivery(int giftId, string giftType, string requestedType)
    {
        if (!IsRoundActive) return;

        if (string.IsNullOrWhiteSpace(giftType) ||
            string.IsNullOrWhiteSpace(requestedType)) return;

        if (!processedGifts.Add(giftId))
        {
            Debug.Log("Gift already counted");
            return;
        }

        if (giftType != requestedType)
        {
            Lives--;
            PlayEffect(wrongDeliverySound);
            Debug.Log($"Wrong delivery. Lives: {Lives}, score: {Score}");
            onLivesChanged.Invoke(Lives);

            if (Lives == 0) FinishRound();
            return;
        }

        Score += pointsPerDelivery;
        SuccessfulDeliveries++;
        Debug.Log($"Delivery successful. Score: {Score}, deliveries: {SuccessfulDeliveries}");
        onScoreChanged.Invoke(Score, SuccessfulDeliveries);

        if (SuccessfulDeliveries % deliveriesPerBonus == 0)
        {
            SpeedMultiplier = bonusMultiplier;
            bonusTimeRemaining = bonusDuration;
            PlayEffect(bonusBellSound != null ? bonusBellSound : correctDeliverySound);
            Debug.Log($"Bell bonus! Speed x{SpeedMultiplier} for {bonusDuration} seconds");
        }
        else
        {
            PlayEffect(correctDeliverySound);
        }
    }

    private void FinishRound()
    {
        if (!IsRoundActive) return;

        IsRoundActive = false;
        SpeedMultiplier = 1f;
        bonusTimeRemaining = 0f;
        Debug.Log($"Round finished. Score: {Score}, deliveries: {SuccessfulDeliveries}");
        onRoundFinished.Invoke(Score, SuccessfulDeliveries);
    }

    private void PlayEffect(AudioClip clip)
    {
        if (effectsSource != null && clip != null)
        {
            effectsSource.PlayOneShot(clip);
        }
    }

    [ContextMenu("Test Successful Delivery")]
    public void RegisterSuccessfulDelivery()
    {
        RegisterDelivery(++nextTestGiftId, "Bear", "Bear");
    }

    [ContextMenu("Test Wrong Delivery")]
    private void TestWrongDelivery()
    {
        RegisterDelivery(++nextTestGiftId, "Ball", "Bear");
    }

    [ContextMenu("Test Repeat Last Gift")]
    private void TestRepeatLastGift()
    {
        if (nextTestGiftId > 0)
        {
            RegisterDelivery(nextTestGiftId, "Bear", "Bear");
        }
    }
}