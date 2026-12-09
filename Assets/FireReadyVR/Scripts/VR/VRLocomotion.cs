using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class VRLocomotion : MonoBehaviour
    {
        public PlayerRig rig;
        [Range(.3f,3f)] public float speed=1.5f;
        [Range(15,60)] public float snapDegrees=30;
        bool turnHeld;
        float vertical;
        Vector3 lastSafeHead;
        bool initialized;
        void Update()
        {
            if(!rig.actions) return;
            var game=GameManager.Instance;
            if(game && rig.Action("PauseVR").WasPressedThisFrame()) game.Pause();
            if(!game || !game.CanMove) return;
            // Le corps suit le casque : déplacements physiques soumis aux collisions.
            Vector3 local=transform.InverseTransformPoint(rig.Head.position);
            rig.body.height=Mathf.Clamp(local.y,.6f,2.3f);
            rig.body.center=new Vector3(local.x,rig.body.height*.5f,local.z);
            if(initialized)
            {
                Vector3 displacement=rig.Head.position-lastSafeHead;
                if(Physics.SphereCast(lastSafeHead,.12f,displacement.normalized,out var hit,displacement.magnitude,~(1<<2),QueryTriggerInteraction.Ignore))
                { transform.position-=displacement; game.Feedback("Obstacle : revenez dans l'espace accessible.",true); }
            }
            var input=rig.Action("MoveVR").ReadValue<Vector2>();
            Vector3 forward=Vector3.ProjectOnPlane(rig.Head.forward,Vector3.up).normalized;
            Vector3 motion=(forward*input.y+Vector3.Cross(Vector3.up,forward)*input.x)*speed;
            vertical=rig.body.isGrounded?-2:vertical+Physics.gravity.y*Time.deltaTime;
            motion.y=vertical; rig.body.Move(motion*Time.deltaTime);
            float turn=rig.Action("TurnVR").ReadValue<Vector2>().x;
            if(Mathf.Abs(turn)>.7f && !turnHeld) { transform.RotateAround(rig.Head.position,Vector3.up,Mathf.Sign(turn)*snapDegrees); turnHeld=true; }
            if(Mathf.Abs(turn)<.3f) turnHeld=false;
            lastSafeHead=rig.Head.position; initialized=true;
        }
    }
}
