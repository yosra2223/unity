using System.Text;
namespace FireReadyVR.Evacuation
{
    public static class ResultUI
    {
        static string FriendlyAction(string action)
        {
            if(string.IsNullOrEmpty(action)) return "Action enregistrée";
            switch(action)
            {
                case "stairs": return "Escalier de secours emprunté";
                case "exit": return "Sortie de secours atteinte";
                case "assembly": return "Point de rassemblement rejoint";
                case "smoke:passed": return "Zone de fumée franchie";
            }
            int separator=action.LastIndexOf(':');
            if(separator<0) return action;
            string subject=action.Substring(0,separator);
            switch(action.Substring(separator+1))
            {
                case "checked": return subject+" : contrôlée";
                case "opened": return subject+" : ouverte après contrôle";
                case "closed": return subject+" : refermée";
                case "crouched": return "Position basse adoptée dans la fumée";
                default: return action;
            }
        }
        public static string Format(ModuleResult result)
        {
            var text=new StringBuilder();
            text.AppendLine($"Durée : {TimerManager.Format(result.durationSeconds>0?result.durationSeconds:result.elapsedSeconds)}    |    Actions correctes : {result.correctActions}    |    Erreurs : {result.errorCount}\n");
            text.AppendLine("<color=#F6A63A><b>DÉTAIL DE L'ÉVALUATION</b></color>");
            text.AppendLine(result.scoreBreakdown==null || result.scoreBreakdown.Count==0
                ?"Les détails ne sont pas disponibles pour cette ancienne sauvegarde."
                :string.Join("\n",result.scoreBreakdown.ConvertAll(line=>line.Replace("   ","  "))));
            if(result.totalAdditionalObjectives>0)
            {
                text.AppendLine($"\n<color=#F6A63A><b>OBJECTIFS COMPLÉMENTAIRES : {result.completedAdditionalObjectives}/{result.totalAdditionalObjectives}</b></color>");
                if(result.additionalObjectives!=null) text.AppendLine(string.Join("\n",result.additionalObjectives));
                int choices=result.additionalDecisionErrors!=null?result.additionalDecisionErrors.Count:0;
                text.AppendLine($"Décisions à revoir : {choices}. Ces objectifs sont distincts du score de sécurité sur 100.");
            }
            text.AppendLine("\n<color=#F6A63A><b>COMPÉTENCES VALIDÉES</b></color>");
            text.AppendLine(result.skills==null || result.skills.Count==0
                ?"Aucune compétence n'a été entièrement validée pendant cette session."
                :string.Join("\n",result.skills.ConvertAll(item=>"-  "+item)));
            text.AppendLine("\n<color=#F6A63A><b>RECOMMANDATIONS</b></color>");
            text.AppendLine(result.recommendations==null || result.recommendations.Count==0
                ?"Continuez à appliquer les consignes de sécurité."
                :string.Join("\n",result.recommendations.ConvertAll(item=>"-  "+item)));
            text.AppendLine("\n<color=#F6A63A><b>ACTIONS CORRECTES</b></color>");
            text.AppendLine(result.actions==null || result.actions.Count==0
                ?"Aucune action enregistrée."
                :string.Join("\n",result.actions.ConvertAll(item=>"-  "+FriendlyAction(item))));
            text.AppendLine("\n<color=#F05B58><b>ERREURS</b></color>");
            text.AppendLine(result.errors==null || result.errors.Count==0
                ?"Aucune erreur enregistrée."
                :string.Join("\n",result.errors.ConvertAll(item=>"-  "+item)));
            return text.ToString();
        }
    }
}
