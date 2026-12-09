using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public enum PathZoneType { Forbidden, Stairs, Exit }
    public class SafePath : MonoBehaviour
    {
        public PathZoneType zoneType;
        void OnTriggerEnter(Collider other)
        {
            if(!other.GetComponent<PlayerRig>() || !GameManager.Instance.Active) return;
            var g=GameManager.Instance;
            if(zoneType==PathZoneType.Forbidden) g.score.Error(name,"path","Zone interdite empruntée. Revenez vers les panneaux verts.");
            else if(zoneType==PathZoneType.Stairs)
            { g.evacuation.passedStairs=true; g.score.Correct("stairs"); g.Objective="Descendez les escaliers et vérifiez la porte de sortie."; }
            else { g.evacuation.passedExit=true; g.score.Correct("exit"); g.Objective="Rejoignez le point de rassemblement à l'extérieur."; }
        }
    }
}
