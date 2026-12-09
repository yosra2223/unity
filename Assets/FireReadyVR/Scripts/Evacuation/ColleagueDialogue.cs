namespace FireReadyVR.Evacuation
{
    /// <summary>Interactive dialogue with a colleague who needs the safe evacuation route.</summary>
    public class ColleagueDialogue : TrainingInteractable
    {
        public EnrichedScenario scenario;

        public override void Use()
        {
            if (scenario) scenario.GuideColleague();
        }
    }
}
