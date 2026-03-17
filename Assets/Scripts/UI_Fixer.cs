using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UI_Fixer : MonoBehaviour
{
    public TMP_Text scoreText;
    public TMP_Text BestScoreText;
    public TMP_Text GameoverText;
    public TMP_Text StartText;
    public RawImage gamename;
    public RawImage dummy;
    public Button startButton;
    public Grid grid;
    public AudioSource bgmSource;

    public static bool isGameStarted = false;

    private const int maxscore = 99999900;

    // 마지막으로 표시된 값 캐시 (불필요한 텍스트 갱신 방지)
    private int lastScore = -1;
    private int lastBestScore = -1;
    private bool lastGameover = false;

    void Start()
    {
        Time.timeScale = 0f;
        ScoreItem.score = 0;
        ScoreItem.LoadBestScore(); // 저장된 베스트 스코어 로드
        lastScore = -1;
        lastBestScore = -1;
        lastGameover = false;

        StartText.gameObject.SetActive(true);
        startButton.onClick.AddListener(StartButtonClick);
        grid.gameObject.SetActive(true);
    }

    void Update()
    {
        // 점수 변경 시에만 텍스트 갱신
        if (ScoreItem.score != lastScore)
        {
            lastScore = ScoreItem.score;
            scoreText.text = (lastScore >= maxscore) ? "Score: MAX" : "Score: " + lastScore;
        }

        // 베스트 스코어 변경 시에만 갱신
        if (ScoreItem.BestScore != lastBestScore)
        {
            lastBestScore = ScoreItem.BestScore;
            BestScoreText.text = "Best: " + lastBestScore;
        }

        // 게임오버 상태 변경 시에만 처리
        if (Gameover.gameover != lastGameover)
        {
            lastGameover = Gameover.gameover;
            GameoverText.gameObject.SetActive(lastGameover);
            if (lastGameover) bgmSource.Pause();
        }
    }

    void StartButtonClick()
    {
        StartText.gameObject.SetActive(false);
        isGameStarted = true;
        Time.timeScale = 1f;
        if (!bgmSource.isPlaying) bgmSource.Play();
        dummy.enabled = false;
        gamename.enabled = false;
    }
}
