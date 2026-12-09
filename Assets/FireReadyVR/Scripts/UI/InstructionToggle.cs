using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class InstructionToggle : MonoBehaviour
    {
        public GameObject panel;
        public void Toggle() { panel.SetActive(!panel.activeSelf); }
    }
}
