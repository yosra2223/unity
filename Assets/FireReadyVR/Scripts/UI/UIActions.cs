using UnityEngine;
using UnityEngine.UI;
namespace FireReadyVR.Evacuation
{
    public enum UICommand { LoadModule, Begin, Menu, Quit, Resume, Instructions, Results, Settings, Back, Modules, Details, BackModules }
    public class UIActions : MonoBehaviour
    {
        public UICommand command;
        void Start() { GetComponent<Button>().onClick.AddListener(Execute); }
        void Execute()
        {
            switch(command)
            {
                case UICommand.LoadModule: SceneLoader.Module(); break;
                case UICommand.Begin: GameManager.Instance.Prepare(); break;
                case UICommand.Menu: SceneLoader.Menu(); break;
                case UICommand.Quit: SceneLoader.Quit(); break;
                case UICommand.Resume: GameManager.Instance.Pause(); break;
                case UICommand.Instructions: GetComponentInParent<MenuController>().ShowInstructions(); break;
                case UICommand.Results: GetComponentInParent<MenuController>().ShowResults(); break;
                case UICommand.Settings: GetComponentInParent<MenuController>().ShowSettings(); break;
                case UICommand.Back: GetComponentInParent<MenuController>().ShowHome(); break;
                case UICommand.Modules: GetComponentInParent<MenuController>().ShowModules(); break;
                case UICommand.Details: GetComponentInParent<MenuController>().ShowDetails(); break;
                case UICommand.BackModules: GetComponentInParent<MenuController>().ShowModules(); break;
            }
        }
    }
}
