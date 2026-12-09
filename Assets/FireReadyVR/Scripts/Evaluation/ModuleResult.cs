using System;
using System.Collections.Generic;

namespace FireReadyVR.Evacuation
{
    [Serializable]
    public class ModuleResult
    {
        public int moduleId = 4;
        public string module = "Mission évacuation";
        public string sessionId;
        public string completedAt;
        public string status;
        public bool completed;
        public int score;
        public float elapsedSeconds;
        public float durationSeconds;
        public int correctActions;
        public int errorCount;
        public List<string> actions = new List<string>();
        public List<string> errors = new List<string>();
        public List<string> skills = new List<string>();
        public List<string> respectedInstructions = new List<string>();
        public List<string> scoreBreakdown = new List<string>();
        public List<string> recommendations = new List<string>();
        public int completedAdditionalObjectives;
        public int totalAdditionalObjectives;
        public List<string> additionalObjectives = new List<string>();
        public List<string> additionalDecisionErrors = new List<string>();
    }
}
