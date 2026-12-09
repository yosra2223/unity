using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class DoorInteraction : TrainingInteractable
    {
        public string label="Porte";
        public bool dangerous, required;
        public Transform hinge;
        public bool Checked {get; private set;}
        public bool WasOpened {get; private set;}
        public bool IsOpen {get; private set;}
        public void ResetDoor() { Checked=WasOpened=IsOpen=false; hinge.localRotation=Quaternion.identity; }
        public void Check()
        {
            if(!GameManager.Instance.Active) return;
            Checked=true;
            GameManager.Instance.score.Correct(name+":checked");
            GameManager.Instance.Feedback(dangerous?"Porte dangereuse dans cette simulation : ne pas ouvrir. Suivez l'autre sortie.":"Porte vérifiée : passage accessible. Vous pouvez ouvrir.",dangerous);
        }
        public override void Use()
        {
            var game=GameManager.Instance; if(!game.Active) return;
            if(IsOpen)
            {
                IsOpen=false; game.score.Correct(name+":closed");
                game.Feedback("Porte refermée sans verrouillage.");
            }
            else
            {
                if(!Checked) game.score.Error(name+":unchecked","doors","Ouverture sans vérification : "+label);
                if(dangerous) { game.score.Error(name+":danger","doors","Tentative d'ouverture d'une porte dangereuse."); return; }
                IsOpen=true; WasOpened=true; game.score.Correct(name+":opened");
                game.Feedback("Passage ouvert. Refermez la porte derrière vous.");
            }
            // Rotation immédiate : le collider suit exactement le battant.
            hinge.localRotation=Quaternion.Euler(0,IsOpen?-100:0,0);
        }
    }
}
