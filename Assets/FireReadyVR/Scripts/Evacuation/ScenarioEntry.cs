using UnityEngine;
namespace FireReadyVR.Evacuation
{
    // L'alarme démarre à l'entrée dans la salle, après lecture des instructions.
    public class ScenarioEntry : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if(other.GetComponent<PlayerRig>() && GameManager.Instance)
                GameManager.Instance.Begin();
        }
        void OnTriggerStay(Collider other) { OnTriggerEnter(other); }
    }
}
