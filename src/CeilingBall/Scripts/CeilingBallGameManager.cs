using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CeilingBallGameManager : MonoBehaviour
{
    public enum RunState
    {
        Playing,
        Ended
    }

    private const string BestTimePrefKey = "CeilingBall_BestTime";

    [Header("Gameplay References")]
    [SerializeField] private BallController ball;
    [SerializeField] private CeilingController ceiling;
    [SerializeField] private Vector3 ballSpawnPosition = new Vector3(0f, 1.1f, 0f);

    [Header("HUD References")]
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI bestText;
    [SerializeField] private TextMeshProUGUI gapText;
    [SerializeField] private TextMeshProUGUI hintText;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI gameOverReasonText;
    [SerializeField] private TextMeshProUGUI gameOverScoreText;
    [SerializeField] private Button restartButton;

    private float _elapsedTime;
    private float _bestTime;
    private float _endedCooldown;
    private bool _hasFlappedThisRun;
    private int _runStartFrame = -1;

    public RunState State { get; private set; } = RunState.Playing;
    public float ElapsedTime => _elapsedTime;

    private void Awake()
    {
        _bestTime = PlayerPrefs.GetFloat(BestTimePrefKey, 0f);

        if (ball != null)
        {
            ball.BindManager(this);
        }

        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(StartNewRun);
        }
    }

    private void Start()
    {
        StartNewRun();
        _runStartFrame = -1; // Allow flapping right from frame 0 of initial boot
    }

    public void StartNewRun()
    {
        State = RunState.Playing;
        _elapsedTime = 0f;
        _hasFlappedThisRun = false;
        _runStartFrame = Time.frameCount;

        if (ceiling != null)
        {
            ceiling.ResetCeiling();
        }

        if (ball != null)
        {
            ball.ResetBall(ballSpawnPosition);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (hintText != null)
        {
            hintText.gameObject.SetActive(true);
            hintText.text = "Клик в любое место экрана (или Пробел) — подбросить шарик!";
        }

        RefreshHud();
    }

    private void Update()
    {
        bool flapPressed = Time.frameCount != _runStartFrame && WasTapOrSpacePressed();

        if (State == RunState.Playing)
        {
            if (flapPressed && ball != null)
            {
                ball.Flap();
                _hasFlappedThisRun = true;
            }

            _elapsedTime += Time.deltaTime;

            if (ceiling != null)
            {
                ceiling.StepDescent(Time.deltaTime, _elapsedTime);
            }

            CheckBoundsCollision();
            RefreshHud();
        }
        else if (State == RunState.Ended)
        {
            if (_endedCooldown > 0f)
            {
                _endedCooldown -= Time.unscaledDeltaTime;
            }
            else if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                StartNewRun();
            }
        }
    }

    private static bool WasTapOrSpacePressed()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            return true;
        }

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    private void CheckBoundsCollision()
    {
        if (ball == null || ceiling == null || State != RunState.Playing)
        {
            return;
        }

        float topEdge = ball.CenterY + ball.Radius;
        float bottomEdge = ball.CenterY - ball.Radius;

        if (topEdge >= ceiling.BottomY)
        {
            NotifyHitCeiling();
        }
        else if (bottomEdge <= ceiling.FloorTopY)
        {
            NotifyHitFloor();
        }
    }

    public void NotifyHitCeiling()
    {
        EndRun("ПРОИГРЫШ: шарик коснулся опускающегося потолка!");
    }

    public void NotifyHitFloor()
    {
        string reason = _hasFlappedThisRun
            ? "ПРОИГРЫШ: шарик упал на пол!"
            : "ПРОИГРЫШ: шарик остался AFK и упал на пол!";
        EndRun(reason);
    }

    public void EndRun(string reason)
    {
        if (State == RunState.Ended)
        {
            return;
        }

        State = RunState.Ended;
        _endedCooldown = 0.3f;

        if (ball != null)
        {
            ball.FreezeBall();
        }

        bool isNewRecord = _elapsedTime > _bestTime;
        if (isNewRecord)
        {
            _bestTime = _elapsedTime;
            PlayerPrefs.SetFloat(BestTimePrefKey, _bestTime);
            PlayerPrefs.Save();
        }

        RefreshHud();

        if (hintText != null)
        {
            hintText.gameObject.SetActive(false);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (gameOverReasonText != null)
        {
            gameOverReasonText.text = reason;
        }

        if (gameOverScoreText != null)
        {
            string recordBadge = isNewRecord ? "  (НОВЫЙ РЕКОРД!)" : "";
            gameOverScoreText.text = $"Время: {_elapsedTime:F2} сек{recordBadge}\nЛучший результат: {_bestTime:F2} сек";
        }
    }

    private void RefreshHud()
    {
        if (timeText != null)
        {
            timeText.text = $"ВРЕМЯ: {_elapsedTime:F2} с";
        }

        if (bestText != null)
        {
            float displayBest = Mathf.Max(_bestTime, _elapsedTime);
            bestText.text = $"РЕКОРД: {displayBest:F2} с";
        }

        if (gapText != null && ceiling != null)
        {
            gapText.text = $"ЗАЗОР: {ceiling.CurrentGap:F2} м";
        }
    }
}
