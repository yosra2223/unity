using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class EvacuationManager : MonoBehaviour
    {
        public DoorInteraction[] doors;
        public bool passedSmoke, passedStairs, passedExit;
        public void ResetScenario()
        {
            passedSmoke=passedStairs=passedExit=false;
            foreach(var door in doors) door.ResetDoor();
        }
        public void Audit()
        {
            var score=GameManager.Instance.score;
            foreach(var door in doors)
            {
                // Une ouverture sans vérification a déjà sa propre erreur : ne pas la recompter à la fin.
                if(door.required && !door.Checked && !door.WasOpened) score.Error(door.name+":missing-check","doors","Vérification manquante : "+door.label);
                if(door.required && !door.WasOpened) score.Error(door.name+":missing-open","path","Porte du parcours non empruntée : "+door.label);
                if(door.WasOpened && door.IsOpen) score.Error(door.name+":left-open","closing","Porte laissée ouverte : "+door.label);
            }
            if(!passedSmoke) score.Error("smoke:missed","smoke","Zone pédagogique de fumée non traversée.");
            if(!passedStairs || !passedExit) score.Error("path:missing","path","Le parcours balisé et les escaliers n'ont pas été suivis.");
        }
    }
}
