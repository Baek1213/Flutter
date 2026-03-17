using UnityEngine;

public class ScoreItem : MonoBehaviour
{
    public static int score = 0;
    public static int BestScore = 0;

    private const string BestScoreKey = "BestScore";
    private const string playerTag = "Player";
    private const string itemTag1 = "heal_item";
    private const string itemTag2 = "score_item";

    // BestScore를 PlayerPrefs에서 로드
    public static void LoadBestScore()
    {
        BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
    }

    // BestScore를 PlayerPrefs에 저장
    private static void SaveBestScore()
    {
        PlayerPrefs.SetInt(BestScoreKey, BestScore);
        PlayerPrefs.Save();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag(playerTag)) return;

        if (CompareTag(itemTag1)) score += 300;
        else if (CompareTag(itemTag2)) score += 500;

        // BestScore 갱신 (점수 변경 시에만)
        if (score > BestScore)
        {
            BestScore = score;
            SaveBestScore();
        }

        var anim = GetComponent<Animator>();
        if (anim) anim.SetTrigger("Collect");

        var col = GetComponent<Collider2D>();
        if (col) col.enabled = false;

        Destroy(gameObject, 0.5f);
    }
}
