using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class GuidanceSystem : MonoBehaviour
    {
        public Transform[] waypoints;
        public Transform arrow;
        int index;
        void Update()
        {
            var g=GameManager.Instance;
            if(!g || !g.Active || waypoints.Length==0) return;
            if(index<waypoints.Length-1 && Vector3.Distance(g.player.transform.position,waypoints[index].position)<2) index++;
            Vector3 direction=waypoints[index].position-g.player.Head.position; direction.y=0;
            Vector3 forward=Vector3.ProjectOnPlane(g.player.Head.forward,Vector3.up).normalized;
            arrow.position=g.player.transform.position+forward*1.2f+Vector3.up*.04f;
            if(direction.sqrMagnitude>.1f) arrow.rotation=Quaternion.LookRotation(direction);
        }
    }
}
