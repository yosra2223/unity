using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace FireReadyVR.Evacuation
{
    public class HUDController : MonoBehaviour
    {
        public Canvas canvas;
        public TMP_Text title,details,timer,scoreText,objective,prompt,mode,instructionFeedback,stageText,progressText;
        public Image progressFill;
        public GameObject instructionPanel,resultPanel,pausePanel,runningPanel;
        public TMP_Text resultText,saveText;
        public TMP_Text resultScoreText;
        public Image resultGauge;
        public TMP_Text objectiveBanner;
        public GameObject alarmBanner;
        public FeedbackUI feedback;
        public Image smokeOverlay;
        ScenarioState last=(ScenarioState)(-1);
        ScenarioState lastScoreState=(ScenarioState)(-1);
        int lastScoreVersion=-1;
        public void Show(string text,bool error)
        {
            feedback.Show(text,error);
            if(instructionFeedback) instructionFeedback.text=error?text:"";
        }
        public void SetSmoke(bool value) { smokeOverlay.enabled=value; }
        void Update()
        {
            var g=GameManager.Instance; if(!g) return;
            bool[] complete={g.evacuation.doors!=null && g.evacuation.doors.Length>0 && g.evacuation.doors[0].Checked,g.evacuation.passedSmoke,g.evacuation.passedStairs,g.evacuation.passedExit,g.State==ScenarioState.Completed};
            int completed=0; for(int i=0;i<complete.Length;i++) if(complete[i]) completed++;
            int active=Mathf.Min(completed,complete.Length-1);
            string[] stages={"CONTRÔLER LA PORTE","TRAVERSER LA FUMÉE","DESCENDRE L'ESCALIER","SORTIR DU BÂTIMENT","REJOINDRE LE RASSEMBLEMENT"};
            if(progressText) progressText.text="PARCOURS SÉCURISÉ  ·  "+completed+" / "+complete.Length+" ÉTAPES";
            timer.text="TEMPS  "+TimerManager.Format(g.timer.Elapsed);
            if(scoreText && (lastScoreVersion!=g.score.Ledger.Version || lastScoreState!=g.State))
            {
                int currentScore=g.score.weights.Total>0?g.score.Ledger.Finish(g.score.weights,g.timer.Elapsed,g.State==ScenarioState.Completed).score:0;
                scoreText.text="SCORE  "+currentScore+" / 100";
                lastScoreVersion=g.score.Ledger.Version; lastScoreState=g.State;
            }
            if(stageText) stageText.text=(active+1).ToString("00")+"  /  "+stages[active];
            if(progressFill)
            {
                var fill=progressFill.rectTransform; var size=fill.sizeDelta; size.x=790f*completed/complete.Length; fill.sizeDelta=size;
            }
            if(objectiveBanner)
            {
                objectiveBanner.text=g.Objective;
                if(objectiveBanner.transform.parent) objectiveBanner.transform.parent.gameObject.SetActive(g.CanMove);
            }
            if(objective) objective.text="";
                mode.text=g.player.IsVR?"CASQUE VR  •  Joystick : marcher / tourner   |   Gâchette : sélectionner":Application.isMobilePlatform?"TÉLÉPHONE  •  Joystick : marcher   |   Glisser : regarder   |   Boutons : agir / s'accroupir":"PC  •  Flèches / ZQSD / WASD : marcher   |   Souris : regarder   |   E : agir   |   Ctrl : s'accroupir   |   Échap : pause";
            // L'objectif évolutif reste dans le HUD inférieur ; le bandeau supérieur garde
            // l'objectif général pour éviter d'afficher deux fois le même texte.
            if(alarmBanner)
            {
                alarmBanner.SetActive(g.Active);
                if(g.Active) alarmBanner.transform.localScale=Vector3.one*(1+Mathf.Sin(Time.unscaledTime*3.2f)*.025f);
                else alarmBanner.transform.localScale=Vector3.one;
            }
            instructionPanel.SetActive(g.State==ScenarioState.Instructions);
            resultPanel.SetActive(g.State==ScenarioState.Completed);
            pausePanel.SetActive(g.State==ScenarioState.Paused);
            runningPanel.SetActive(g.CanMove);
            // Le HUD reste devant le regard ; menus repositionnés seulement à l'ouverture.
            if(g.CanMove || g.State!=last)
            {
                float distance=2.2f;
                if(Physics.Raycast(g.player.Head.position,g.player.Head.forward,out var obstacle,distance,~(1<<2),QueryTriggerInteraction.Ignore))
                    distance=Mathf.Max(.12f,obstacle.distance-.04f);
                canvas.transform.localScale=Vector3.one*(.0022f*distance/2.2f);
                canvas.transform.position=g.player.Head.position+g.player.Head.forward*distance;
                canvas.transform.rotation=g.player.Head.rotation;
            }
            if(g.State==ScenarioState.Completed && last!=g.State)
            {
                resultText.text=ResultUI.Format(g.Result);
                int finalScore=g.Result!=null?g.Result.score:0;
                if(resultScoreText) resultScoreText.text=finalScore.ToString();
                if(resultGauge) resultGauge.fillAmount=Mathf.Clamp01(finalScore/100f);
                // Le rapport est conservé pour l'historique, mais son chemin technique
                // n'est pas affiché dans l'écran de fin de mission.
                if(saveText)
                {
                    saveText.text="";
                    saveText.gameObject.SetActive(false);
                }
                smokeOverlay.enabled=false;
            }
            prompt.text="";
            if(g.Active && !g.player.IsVR && Physics.Raycast(g.player.Head.position,g.player.Head.forward,out var hit,2.8f,~0,QueryTriggerInteraction.Ignore))
            { var item=hit.collider.GetComponentInParent<TrainingInteractable>(); if(item) prompt.text=(Application.isMobilePlatform?"[ INTERAGIR ]  ":"[ E ]  ")+item.prompt; }
            last=g.State;
        }
    }
}
