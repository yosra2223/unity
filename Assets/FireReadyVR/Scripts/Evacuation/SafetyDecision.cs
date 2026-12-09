using UnityEngine;

namespace FireReadyVR.Evacuation
{
    public enum SafetyDecisionKind { ReadPlan, ReportFire, ReportSmoke, IgnoreSmoke, ChooseAssembly, UseElevator, ReturnForBag, ReenterBuilding }

    public class SafetyDecision : TrainingInteractable
    {
        public EnrichedScenario scenario;
        public SafetyDecisionKind decision;
        public override void Use()
        {
            if (scenario) scenario.Decide(decision);
        }
    }
}
