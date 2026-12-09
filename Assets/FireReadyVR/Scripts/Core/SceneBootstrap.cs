using UnityEngine;
namespace FireReadyVR.Evacuation
{
    // Scènes d'entrée utilisables avant génération dans l'éditeur.
    public class SceneBootstrap : MonoBehaviour
    {
        public bool mainMenu;
        void Awake()
        {
            if(!FindAnyObjectByType<PlayerRig>()) SceneFactory.Build(mainMenu);
        }
    }
}
