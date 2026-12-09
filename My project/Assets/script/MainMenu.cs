using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void StartGame()
    {
        SceneManager.LoadScene("INTRO");
    }

    [SerializeField] private GameObject settingsPopup;

    public void OpenSettings()
    {
        settingsPopup.transform.SetAsLastSibling();
        settingsPopup.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsPopup.SetActive(false);
    }


    public void QuitGame()
    {
        Application.Quit();
    }
}
