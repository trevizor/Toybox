using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Cursor.visible = true;
    }

    public void LoadAirJetLevel()
    {
        SceneManager.LoadScene("AirPlaneDemo");
    }

    public void LoadARPGLevel()
    {
        SceneManager.LoadScene("ARPGDemo");
    }

    public void LoadShaderTestLevel()
    {
        SceneManager.LoadScene("shaderDemo");
    }

    public void LoadSidescrollerLevel()
    {
        SceneManager.LoadScene("sidescroller");
    }

    public void QuitGame()
    {
        Application.Quit();
    }

}
