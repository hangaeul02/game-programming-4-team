using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndingUI : MonoBehaviour
{
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text judgementText;
    [SerializeField] private string nextSceneName;

    // 게임 오버면 같은 스테이지 재시작
    private bool cleared = true;

    public void SetCleared(bool value)
    {
        cleared = value;
    }

    public void ShowResult(int perfect, int great, int good, int bad, int miss, int score)
    {
        scoreText.text = score.ToString("N0");
        judgementText.text = $"Perfect  {perfect}\n" +
                             $"Great  {great}\n" +
                             $"Good  {good}\n" +
                             $"Bad  {bad}\n" +
                             $"Miss  {miss}";

        resultPanel.SetActive(true);
    }

    public void GoToNextScene()
    {
        if (!cleared)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogWarning("Next Scene Name이 비어 있습니다.", this);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }
}