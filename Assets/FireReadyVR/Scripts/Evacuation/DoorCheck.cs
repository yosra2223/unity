namespace FireReadyVR.Evacuation
{
    public class DoorCheck : TrainingInteractable
    {
        public DoorInteraction door;
        public override void Use() { door.Check(); }
    }
}
