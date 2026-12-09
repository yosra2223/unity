using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class AssemblyPoint : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if(other.GetComponent<PlayerRig>()) GameManager.Instance.Complete();
        }
    }
}
