using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
namespace FireReadyVR.Evacuation
{
    public abstract class TrainingInteractable : MonoBehaviour
    {
        public string prompt;
        public abstract void Use();
        protected virtual void Start()
        {
            var xr=GetComponent<XRSimpleInteractable>();
            if(xr) xr.selectEntered.AddListener(OnSelect);
        }
        void OnSelect(SelectEnterEventArgs args) { Use(); }
    }
}
