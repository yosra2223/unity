using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class ScoreManager : MonoBehaviour
    {
        public ScoreWeights weights = new ScoreWeights();
        public EvaluationLedger Ledger { get; private set; } = new EvaluationLedger();
        public void ResetScore() { Ledger = new EvaluationLedger(); }
        public void Correct(string id) { Ledger.RecordCorrect(id); }
        public void Error(string id, string category, string message)
        {
            if (Ledger.RecordError(id,category,message)) GameManager.Instance.Feedback(message,true);
        }
    }
}
