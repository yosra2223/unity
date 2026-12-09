using UnityEngine;
using UnityEngine.SceneManagement;
namespace FireReadyVR.Evacuation
{
    public static class SceneLoader
    {
        public static void Module() { Time.timeScale=1; SceneManager.LoadScene("FireReadyVR_Gameplay"); }
        public static void Menu() { Time.timeScale=1; SceneManager.LoadScene("MainMenu"); }
        public static void Quit() { Application.Quit(); }
    }
}
