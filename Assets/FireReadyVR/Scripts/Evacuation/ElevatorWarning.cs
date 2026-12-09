namespace FireReadyVR.Evacuation
{
    public class ElevatorWarning : TrainingInteractable
    {
        public override void Use()
        {
            if(!GameManager.Instance.Active) return;
            GameManager.Instance.score.Error("elevator:attempt","elevator","Ne pas utiliser l'ascenseur pendant un incendie.");
            GameManager.Instance.Feedback("Ne pas utiliser l'ascenseur pendant un incendie.",true);
        }
    }
}
