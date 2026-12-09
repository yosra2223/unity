using System;
using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public enum ScenarioState { Instructions, ReadyToEnter, Running, Paused, Completed }
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public ScenarioState State { get; private set; }
        public TimerManager timer;
        public ScoreManager score;
        public ReportManager reports;
        public PlayerRig player;
        public HUDController hud;
        public EvacuationManager evacuation;
        public ScenarioVariation variation;
        public AudioSource alarm;
        public string Objective = "Vérifier la porte de la salle de départ.";
        public ModuleResult Result { get; private set; }
        public string SaveStatus { get; private set; }
        public bool Active => State==ScenarioState.Running;
        public bool CanMove => State==ScenarioState.Running || State==ScenarioState.ReadyToEnter;
        ScenarioState stateBeforePause;
        void Awake() { Instance=this; State=ScenarioState.Instructions; }
        public void Prepare()
        {
            if(State!=ScenarioState.Instructions) return;
            if(score.weights.Total<=0) { Feedback("Le barème est invalide : attribuez au moins un point dans ScoreManager.",true); return; }
            score.ResetScore(); timer.ResetTimer(); evacuation.ResetScenario();
            GetComponent<EnrichedScenario>()?.ResetSession();
            if(!variation) variation=GetComponent<ScenarioVariation>();
            if(!variation) variation=gameObject.AddComponent<ScenarioVariation>();
            if(variation) variation.ApplyNext();
            State=ScenarioState.ReadyToEnter;
            Objective="Entrez dans la salle devant vous pour commencer l'exercice.";
            Feedback("Avancez dans la salle. L'alarme et le chronomètre démarreront à votre entrée.");
        }
        public void Begin()
        {
            if(State!=ScenarioState.ReadyToEnter) return;
            State=ScenarioState.Running; timer.Begin();
            Objective="Vérifiez la porte de la salle de départ, puis ouvrez-la.";
            if(alarm) alarm.Play();
            string incident=variation?" "+variation.IncidentBriefing:"";
            Feedback("Alarme incendie. Vérifiez la porte, suivez les panneaux verts et restez bas sous la fumée."+incident);
        }
        public void Pause()
        {
            if(!CanMove && State!=ScenarioState.Paused) return;
            if(State==ScenarioState.Paused) State=stateBeforePause;
            else { stateBeforePause=State; State=ScenarioState.Paused; }
            Time.timeScale=State==ScenarioState.Paused?0:1;
        }
        public void Complete()
        {
            if(!Active) return;
            evacuation.Audit(); score.Correct("assembly"); timer.Stop(); State=ScenarioState.Completed;
            if(alarm) alarm.Stop();
            Result=score.Ledger.Finish(score.weights,timer.Elapsed,true);
            GetComponent<EnrichedScenario>()?.ApplyResult(Result);
            try { SaveStatus="Rapport JSON : "+reports.Save(Result); }
            catch(Exception e) { SaveStatus="Échec de sauvegarde : "+e.Message; Debug.LogError(SaveStatus); }
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
        }
        public void Feedback(string message,bool error=false) { if(hud) hud.Show(message,error); }
        void OnDestroy() { if(Instance==this) Instance=null; Time.timeScale=1; }
    }
}
