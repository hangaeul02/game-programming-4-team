using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndingUI : MonoBehaviour
{
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text judgementText;
    [SerializeField] private string nextSceneName;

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
        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogWarning("EndingUI의 Next Scene Name에 이동할 씬 이름을 입력해 줘.", this);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }
}