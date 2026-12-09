using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.UI;
namespace FireReadyVR.Evacuation
{
    public class PlayerRig : MonoBehaviour
    {
        [Tooltip("Si un casque OpenXR est connecté, essayez de le lancer dans l'éditeur. Sans casque, le jeu reste en mode PC.")]
        public bool enableOpenXRInEditor = true;
        public Camera headCamera;
        public Transform cameraOffset;
        public GameObject[] hands;
        public DesktopTestController desktop;
        public VRLocomotion locomotion;
        public bool IsVR {get; private set;}
        public Transform Head => headCamera.transform;
        public InputActionAsset actions;
        public CharacterController body;
        public InputAction Action(string name) => actions.FindAction(name,true);
        IEnumerator Start()
        {
            var source=Resources.Load<InputActionAsset>("FireReadyInput");
            if(!source) { Debug.LogError("FireReadyInput.inputactions manquant."); yield break; }
            actions=Instantiate(source);
            // Initialisation explicite : le PC reste disponible sans runtime OpenXR.
            bool forceDesktop=System.Environment.GetCommandLineArgs().Contains("-fireReadyDesktop") || (Application.isEditor && !enableOpenXRInEditor);
            var manager=XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
            if(!forceDesktop && manager)
            {
                if(manager.activeLoader==null) yield return manager.InitializeLoader();
                if(manager.activeLoader!=null)
                {
                    manager.StartSubsystems();
                    // Un loader installé ne signifie pas qu'un affichage de casque est disponible.
                    var displays=new List<XRDisplaySubsystem>();
                    float deadline=Time.realtimeSinceStartup+1.5f;
                    do
                    {
                        SubsystemManager.GetSubsystems(displays);
                        IsVR=displays.Any(display=>display.running);
                        if(IsVR) break;
                        yield return null;
                    } while(Time.realtimeSinceStartup<deadline);
                    if(!IsVR) { manager.StopSubsystems(); manager.DeinitializeLoader(); }
                }
            }
            desktop.enabled=!IsVR; locomotion.enabled=IsVR;
            if(Application.isMobilePlatform && !IsVR) ConfigureMobileCanvases(transform.root);
            // Le téléphone utilise les événements tactiles classiques ; le casque garde le module XRI.
            foreach(var module in FindObjectsByType<UnityEngine.EventSystems.BaseInputModule>())
            {
                if(module is XRUIInputModule) module.enabled=!Application.isMobilePlatform || IsVR;
                else if(module is InputSystemUIInputModule) module.enabled=Application.isMobilePlatform && !IsVR;
            }
            if(IsVR)
            {
                Track(Head,"HeadPosition","HeadRotation","HeadTrackingState");
                for(int i=0;i<hands.Length;i++)
                {
                    hands[i].SetActive(true);
                    string side=i==0?"Left":"Right";
                    Track(hands[i].transform,side+"Position",side+"Rotation",side+"TrackingState");
                    var ray=hands[i].GetComponentInChildren<XRRayInteractor>();
                    var direct=hands[i].GetComponentInChildren<XRDirectInteractor>();
                    Bind(ray.selectInput,Action(side+"Select"));
                    Bind(ray.uiPressInput,Action(side+"Select"));
                    ray.uiScrollInput.inputSourceMode=XRInputValueReader.InputSourceMode.InputAction;
                    ray.uiScrollInput.inputAction=Action("TurnVR");
                    Bind(direct.selectInput,Action(side+"Grip"));
                }
            }
            else
            {
                foreach(var hand in hands) hand.SetActive(false);
                cameraOffset.localPosition=Vector3.zero;
                Head.localPosition=new Vector3(0,1.65f,0);
            }
            actions.Enable();
        }
        static void ConfigureMobileCanvases(Transform sceneRoot)
        {
            int order=0;
            foreach(var canvas in sceneRoot.GetComponentsInChildren<Canvas>(true))
            {
                if(!canvas || canvas.renderMode!=RenderMode.WorldSpace) continue;
                var rect=canvas.transform as RectTransform;
                canvas.worldCamera=null;
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.transform.SetParent(null,false);
                rect.localPosition=Vector3.zero;
                rect.localRotation=Quaternion.identity;
                rect.localScale=Vector3.one;
                rect.sizeDelta=new Vector2(1000,700);
                canvas.overrideSorting=true;
                canvas.sortingOrder=++order;
                var scaler=canvas.GetComponent<CanvasScaler>();
                if(!scaler) scaler=canvas.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution=new Vector2(1000,700);
                scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight=1f;
            }
        }
        void Bind(XRInputButtonReader reader,InputAction action)
        {
            reader.inputSourceMode=XRInputButtonReader.InputSourceMode.InputAction;
            reader.inputActionPerformed=action; reader.inputActionValue=action;
        }
        readonly List<InputActionReference> poseReferences=new List<InputActionReference>();
        InputActionProperty Reference(string action)
        {
            var reference=InputActionReference.Create(Action(action)); poseReferences.Add(reference);
            return new InputActionProperty(reference);
        }
        void Track(Transform target,string position,string rotation,string state)
        {
            var driver=target.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            if(!driver) driver=target.gameObject.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            driver.positionInput=Reference(position);
            driver.rotationInput=Reference(rotation);
            driver.trackingStateInput=Reference(state);
            driver.enabled=true;
        }
        void OnDestroy()
        {
            foreach(var reference in poseReferences) if(reference) Destroy(reference);
            if(actions) { actions.Disable(); Destroy(actions); }
        }
    }
}
