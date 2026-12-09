using System;
using System.Collections.Generic;
using System.Linq;

namespace FireReadyVR.Evacuation
{
    // Classe indépendante de Unity : le barème peut être testé sans scène.
    [Serializable]
    public class ScoreWeights
    {
        public int safePath = 20, doors = 15, smoke = 20, elevator = 15, closing = 10, assembly = 20;
        public int Total => Math.Max(0,safePath)+Math.Max(0,doors)+Math.Max(0,smoke)+Math.Max(0,elevator)+Math.Max(0,closing)+Math.Max(0,assembly);
    }

    public class EvaluationLedger
    {
        readonly HashSet<string> correct = new HashSet<string>();
        readonly Dictionary<string,string> errors = new Dictionary<string,string>();
        readonly HashSet<string> failed = new HashSet<string>();
        public int Version { get; private set; }
        const int RequiredDoors = 2;
        public bool RecordCorrect(string id)
        {
            bool added=correct.Add(id); if(added) Version++; return added;
        }
        public bool RecordError(string id, string category, string message)
        {
            bool newFailure=failed.Add(category);
            if (errors.ContainsKey(id)) { if(newFailure) Version++; return false; }
            errors.Add(id,message); Version++;
            return true;
        }
        public bool Failed(string category) => failed.Contains(category);
        bool HasActionEnding(string ending) => correct.Any(action=>action.EndsWith(ending,StringComparison.Ordinal));
        bool HasAction(string id) => correct.Contains(id);
        int ProportionalPoints(int weight,int earned,int possible)
        {
            if(weight<=0 || earned<=0 || possible<=0) return 0;
            return (int)Math.Round(weight*Math.Min(1.0,earned/(double)possible),MidpointRounding.AwayFromZero);
        }
        public ModuleResult Finish(ScoreWeights weights, float elapsed, bool arrived)
        {
            if (weights.Total == 0) throw new InvalidOperationException("Le barème total doit être positif.");
            var result = new ModuleResult { sessionId = Guid.NewGuid().ToString("N"),
                completedAt = DateTime.UtcNow.ToString("O"), elapsedSeconds = Math.Max(0,elapsed),
                durationSeconds = Math.Max(0,elapsed), completed=arrived,
                status = arrived ? "Terminé" : "Incomplet", correctActions = correct.Count,
                errorCount = errors.Count, actions = correct.OrderBy(id=>id).ToList(), errors = errors.Values.ToList() };
            string[] categories = {"path","doors","smoke","elevator","closing","assembly"};
            string[] labels = {"Parcours sécurisé suivi","Portes vérifiées avant ouverture","Position basse sous la fumée",
                "Ascenseur évité","Portes refermées sans verrouillage","Point de rassemblement atteint"};
            string[] advice = {"Suivre les panneaux verts et éviter les zones interdites.",
                "Vérifier chaque porte avant de l'ouvrir ; ne pas ouvrir une porte dangereuse.",
                "Dans cette simulation, rester sous le niveau de fumée indiqué.",
                "Prendre les escaliers ; ne pas utiliser l'ascenseur.",
                "Refermer les portes derrière soi sans les verrouiller.","Rejoindre le point de rassemblement."};
            int[] points = {weights.safePath,weights.doors,weights.smoke,weights.elevator,weights.closing,weights.assembly};
            int earned = 0;
            for (int i=0;i<categories.Length;i++)
            {
                int categoryPoints=0;
                if(arrived)
                {
                    switch(categories[i])
                    {
                        case "path":
                            categoryPoints=ProportionalPoints(points[i],(HasAction("stairs")?1:0)+(HasAction("exit")?1:0),2);
                            if(Failed("path")) categoryPoints=Math.Min(categoryPoints,Math.Max(0,points[i]-5));
                            break;
                        case "doors":
                            int verifiedDoors=correct.Count(action=>action.EndsWith(":checked",StringComparison.Ordinal));
                            categoryPoints=ProportionalPoints(points[i],verifiedDoors,RequiredDoors);
                            if(Failed("doors")) categoryPoints=Math.Min(categoryPoints,Math.Max(0,points[i]-5));
                            break;
                        case "smoke":
                            int smokeActions=(HasAction("smoke:passed")?1:0)+(HasActionEnding(":crouched")?1:0);
                            categoryPoints=ProportionalPoints(points[i],smokeActions,2);
                            if(Failed("smoke")) categoryPoints=Math.Min(categoryPoints,Math.Max(0,points[i]-5));
                            break;
                        case "elevator":
                            categoryPoints=Failed("elevator")?0:Math.Max(0,points[i]);
                            break;
                        case "closing":
                            int closedDoors=correct.Count(action=>action.EndsWith(":closed",StringComparison.Ordinal));
                            categoryPoints=ProportionalPoints(points[i],closedDoors,RequiredDoors);
                            if(Failed("closing")) categoryPoints=Math.Min(categoryPoints,Math.Max(0,points[i]-5));
                            break;
                        case "assembly":
                            categoryPoints=HasAction("assembly")?Math.Max(0,points[i]):0;
                            if(Failed("assembly")) categoryPoints=Math.Min(categoryPoints,Math.Max(0,points[i]-5));
                            break;
                    }
                }
                bool passed=arrived && !Failed(categories[i]) && categoryPoints>=Math.Max(0,points[i]);
                earned += categoryPoints;
                string mark=passed?"<color=#43D17A>[ VALIDÉ ]</color>":categoryPoints>0?"<color=#F6A63A>[ PARTIEL ]</color>":"<color=#F05B58>[ À REVOIR ]</color>";
                result.scoreBreakdown.Add($"{mark}  {labels[i]}  <b>{categoryPoints} / {Math.Max(0,points[i])}</b>");
                if (passed) { result.respectedInstructions.Add(labels[i]); result.skills.Add(labels[i]); }
                else result.recommendations.Add(advice[i]);
            }
            result.score = (int)Math.Round(100.0 * earned / weights.Total);
            if (result.recommendations.Count == 0) result.recommendations.Add("Consignes respectées. Garder son calme et appliquer les consignes du responsable de sécurité.");
            return result;
        }
    }
}
