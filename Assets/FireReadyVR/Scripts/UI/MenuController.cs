using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace FireReadyVR.Evacuation
{
    public class MenuController : MonoBehaviour
    {
        public GameObject homePanel, modulesPanel, detailsPanel, instructionsPanel, resultsPanel, settingsPanel;
        public TMP_Text resultsText;
        public TMP_Text volumeValueText;
        public Slider volumeSlider;
        Coroutine panelTransition;

        void Start()
        {
            SetPanel(homePanel);
            if(volumeSlider)
            {
                volumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("FireReady.Volume",1f));
                volumeSlider.onValueChanged.AddListener(SetVolume);
                SetVolume(volumeSlider.value);
            }
        }

        public void StartModule() { SceneLoader.Module(); }
        public void Quit() { SceneLoader.Quit(); }

        public void ShowHome()
        {
            SetPanel(homePanel);
        }

        public void ShowModules() => SetPanel(modulesPanel);
        public void ShowDetails() => SetPanel(detailsPanel);
        public void ShowInstructions() => SetPanel(instructionsPanel);

        void SetPanel(GameObject active)
        {
            if(panelTransition!=null) StopCoroutine(panelTransition);
            foreach(var panel in new[]{homePanel,modulesPanel,detailsPanel,instructionsPanel,resultsPanel,settingsPanel})
            {
                if(!panel) continue;
                bool show=panel==active; panel.SetActive(show);
                if(!show) continue;
                var group=panel.GetComponent<CanvasGroup>(); if(!group) group=panel.AddComponent<CanvasGroup>();
                group.alpha=0; group.interactable=false; group.blocksRaycasts=false;
                panel.transform.localScale=Vector3.one*.975f;
                panelTransition=StartCoroutine(RevealPanel(panel.transform,group));
            }
        }

        IEnumerator RevealPanel(Transform target,CanvasGroup group)
        {
            float elapsed=0; const float duration=.2f;
            while(elapsed<duration)
            {
                elapsed+=Time.unscaledDeltaTime; float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/duration));
                group.alpha=t; target.localScale=Vector3.one*Mathf.Lerp(.975f,1,t); yield return null;
            }
            group.alpha=1; group.interactable=true; group.blocksRaycasts=true; target.localScale=Vector3.one; panelTransition=null;
        }

        public void ShowResults()
        {
            SetPanel(resultsPanel);
            if(!resultsText) return;
            string folder=Path.Combine(Application.persistentDataPath,"EvacuationReports");
            if(!Directory.Exists(folder)) { resultsText.text="<color=#F6A63A>PREMIÈRE MISSION</color>\n\nAucun résultat pour le moment.\nTerminez une évacuation pour enregistrer votre première session."; return; }
            var files=Directory.GetFiles(folder,"*.json").OrderByDescending(File.GetLastWriteTimeUtc).Take(5).ToArray();
            if(files.Length==0) { resultsText.text="<color=#49D6A3>PREMIÈRE MISSION</color>\n\nTerminez une évacuation pour afficher votre score et vos compétences."; return; }
            var summary=new StringBuilder();
            var latest=JsonUtility.FromJson<ModuleResult>(File.ReadAllText(files[0]));
            if(latest!=null)
            {
                summary.AppendLine("<size=15><color=#49D6A3>DERNIÈRE MISSION</color></size>");
                summary.AppendLine($"<size=34><color=#F6A63A><b>{latest.score} / 100</b></color></size>");
                summary.AppendLine($"{TimerManager.Format(latest.elapsedSeconds)}   ·   {latest.correctActions} actions réussies   ·   {latest.errorCount} erreur(s)\n");
                summary.AppendLine("<color=#D5E3EC><b>COMPÉTENCES</b></color>");
                if(latest.scoreBreakdown!=null && latest.scoreBreakdown.Count>0)
                    summary.AppendLine(string.Join("\n",latest.scoreBreakdown));
            }
            if(files.Length>1)
            {
                summary.AppendLine("\n<color=#49D6A3><b>SESSIONS PRÉCÉDENTES</b></color>");
                for(int i=1;i<files.Length;i++)
                {
                    var older=JsonUtility.FromJson<ModuleResult>(File.ReadAllText(files[i])); if(older==null) continue;
                    summary.AppendLine($"{File.GetLastWriteTime(files[i]):dd/MM}   ·   {older.score}/100   ·   {TimerManager.Format(older.elapsedSeconds)}");
                }
            }
            resultsText.text=summary.Length==0?"Aucun résultat lisible.":summary.ToString();
        }

        public void ShowSettings()
        {
            SetPanel(settingsPanel);
        }

        void SetVolume(float value)
        {
            AudioListener.volume=value;
            if(volumeValueText) volumeValueText.text=Mathf.RoundToInt(value*100)+" %";
            try
            {
                PlayerPrefs.SetFloat("FireReady.Volume",value);
                PlayerPrefs.Save();
            }
            catch(PlayerPrefsException exception)
            {
                Debug.LogWarning("Réglage du volume appliqué pour la session, mais non sauvegardé : "+exception.Message);
            }
        }
    }
}
