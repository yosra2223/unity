using System;
using System.IO;
using UnityEngine;
namespace FireReadyVR.Evacuation
{
    public class ReportManager : MonoBehaviour
    {
        public string LastSavedPath { get; private set; }
        public string Save(ModuleResult result)
        {
            var folder = Path.Combine(Application.persistentDataPath,"EvacuationReports");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder,result.sessionId+".json");
            var temp = path+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(result,true));
            File.Move(temp,path);
            LastSavedPath = path;
            Debug.Log("Rapport sauvegardé : "+path);
            return path;
        }
    }
}
