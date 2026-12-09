using UnityEngine;
using UnityEngine.InputSystem;
namespace FireReadyVR.Evacuation
{
    public class DesktopTestController : MonoBehaviour
    {
        public PlayerRig rig;
        public MobileTouchControls mobile;
        public float speed=2, sensitivity=.12f;
        float pitch, vertical;
        void Update()
        {
            if(!rig.actions) return;
            var g=GameManager.Instance;
            var keyboard=Keyboard.current;
            if(g && keyboard!=null && keyboard.escapeKey.wasPressedThisFrame) g.Pause();
            bool moving=g && g.CanMove;
            if(!Application.isMobilePlatform)
            {
                Cursor.lockState=moving?CursorLockMode.Locked:CursorLockMode.None;
                Cursor.visible=!moving;
            }
            if(!moving) return;
            var delta=(rig.Action("Look").ReadValue<Vector2>() + (mobile ? mobile.ConsumeLook() : Vector2.zero))*sensitivity;
            transform.Rotate(0,delta.x,0); pitch=Mathf.Clamp(pitch-delta.y,-75,75);
            rig.Head.localRotation=Quaternion.Euler(pitch,0,0);
            bool crouched=rig.Action("Crouch").IsPressed() || (mobile && mobile.IsCrouched);
            float height=crouched?1f:1.65f;
            rig.Head.localPosition=new Vector3(0,height,0);
            rig.body.height=height+.12f; rig.body.center=Vector3.up*rig.body.height*.5f;
            Vector2 input=Vector2.ClampMagnitude(rig.Action("MovePC").ReadValue<Vector2>() + (mobile ? mobile.Move : Vector2.zero),1);
            Vector3 motion=transform.TransformDirection(new Vector3(input.x,0,input.y))*speed;
            vertical=rig.body.isGrounded?-2:vertical+Physics.gravity.y*Time.deltaTime;
            motion.y=vertical; rig.body.Move(motion*Time.deltaTime);
            bool interact=rig.Action("InteractPC").WasPressedThisFrame() || (mobile && mobile.ConsumeInteract());
            if(interact)
            {
                var grabSocket=FindAnyObjectByType<GrabSocketTrainer>();
                if(grabSocket && grabSocket.TryDesktopInteract(rig.Head)) return;
            }
            if(interact && Physics.Raycast(rig.Head.position,rig.Head.forward,out var hit,2.8f,~0,QueryTriggerInteraction.Ignore))
            { var item=hit.collider.GetComponentInParent<TrainingInteractable>(); if(item) item.Use(); }
        }
    }
}
