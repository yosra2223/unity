using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class EvacuationBuild
{
    const string AndroidSwitchKey="FireReady.BuildAndroidAfterSwitch";

    [InitializeOnLoadMethod]
    static void ResumeAndroidBuildAfterTargetSwitch()
    {
        if(!SessionState.GetBool(AndroidSwitchKey,false)) return;
        EditorApplication.delayCall+=()=>
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android) return;
            SessionState.EraseBool(AndroidSwitchKey);
            try { AndroidAPK(); FireReadyVR.EditorVerification.VerificationBridge.AndroidBuildFinished(); }
            catch(Exception exception)
            {
                FireReadyVR.EditorVerification.VerificationBridge.AndroidBuildFinished(exception);
                UnityEngine.Debug.LogException(exception);
            }
        };
    }

    [MenuItem("FireReady VR/Game - Build Windows")]
    public static void Windows()
    {
        // Rebind XRGeneralSettings to the selected standalone target in this
        // fresh build process before validation; the serialized loader exists,
        // but the static Editor instance can still point at Android.
        EvacuationSceneBuilder.Setup();
        EvacuationSceneBuilder.Validate();
        string output="Builds/FireReadyVR_Evacuation/FireReadyVR_Evacuation.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var previousBackend=PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
        BuildReport report;
        try
        {
            // Le lecteur Windows utilise Mono, inclus avec Editor, sans exiger le module IL2CPP optionnel.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{"Assets/FireReadyVR/Scenes/MainMenu.unity","Assets/FireReadyVR/Scenes/FireReadyVR_Gameplay.unity"},
                locationPathName=output,
                target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.Development
            });
        }
        finally { PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,previousBackend); }
        Directory.CreateDirectory("Documentation/test-results");
        File.WriteAllText("Documentation/test-results/windows-build.txt",
            DateTime.UtcNow.ToString("O")+"\n"+report.summary.result+"\nErrors: "+report.summary.totalErrors+"\n"+Path.GetFullPath(output));
        if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException("Le build Windows a échoué : "+report.summary.result);
    }

    [MenuItem("FireReady VR/Game - Build Android APK")]
    public static void AndroidAPK()
    {
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
            throw new InvalidOperationException("Android Build Support manque dans Unity Hub pour Unity 6000.6.11f1.");
        EvacuationSceneBuilder.Validate();
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
        {
            SessionState.SetBool(AndroidSwitchKey,true);
            if(!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android))
            { SessionState.EraseBool(AndroidSwitchKey); throw new InvalidOperationException("Impossible de basculer Unity sur Android."); }
            return;
        }
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.firereadyvr.evacuation");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        // This APK is for a standard touchscreen phone. Keep OpenXR active for Windows/VR,
        // while excluding its Android loader from this non-headset build.
        var xrSettings=AssetDatabase.LoadAssetAtPath<UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget>("Assets/FireReadyVR/XR/GeneralSettings.asset");
        if(xrSettings)
        {
            xrSettings.SetSettingsForBuildTarget(BuildTargetGroup.Android,null);
            EditorUtility.SetDirty(xrSettings);
            EditorBuildSettings.AddConfigObject(UnityEngine.XR.Management.XRGeneralSettings.settingsKey,xrSettings,true);
            AssetDatabase.SaveAssets();
        }
        string output="Builds/FireReadyVR_Evacuation/FireReadyVR_Evacuation.apk";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{"Assets/FireReadyVR/Scenes/MainMenu.unity","Assets/FireReadyVR/Scenes/FireReadyVR_Gameplay.unity"},
            locationPathName=output,
            target=BuildTarget.Android,
            options=BuildOptions.Development
        });
        Directory.CreateDirectory("Documentation/test-results");
        File.WriteAllText("Documentation/test-results/android-build.txt",
            DateTime.UtcNow.ToString("O")+"\n"+report.summary.result+"\nErrors: "+report.summary.totalErrors+"\n"+Path.GetFullPath(output));
        if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException("Le build Android a échoué : "+report.summary.result);
    }
}

namespace FireReadyVR.EditorVerification
{
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

// Commandes locales de vérification pour un Editor déjà ouvert, sans le fermer.
[InitializeOnLoad]
public static class VerificationBridge
{
    const string Request="tmp/unity-verification-request.json";
    const string Results="Documentation/test-results";
    const string PhaseKey="FireReady.Verification.phase";
    static readonly TestRunnerApi runner;
    static double nextPoll;
    [Serializable] class Command { public string command; }
    [Serializable] class State
    {
        public string status,phase,message,updatedAt;
        public int passed,failed;
        public bool headsetValidated;
    }
    static VerificationBridge()
    {
        runner=ScriptableObject.CreateInstance<TestRunnerApi>();
        runner.RegisterCallbacks(new Callbacks());
        EditorApplication.update+=Poll;
    }
    static void Write(string status,string phase,string message,int passed=0,int failed=0)
    {
        Directory.CreateDirectory(Results);
        File.WriteAllText(Results+"/verification-status.json",JsonUtility.ToJson(new State
        {status=status,phase=phase,message=message,passed=passed,failed=failed,updatedAt=DateTime.UtcNow.ToString("O"),headsetValidated=false},true));
    }
    static void Poll()
    {
        if(EditorApplication.timeSinceStartup<nextPoll) return;
        nextPoll=EditorApplication.timeSinceStartup+1;
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if(SessionState.GetBool("FireReady.Verification.buildPending",false) && !EditorApplication.isPlayingOrWillChangePlaymode)
        { SessionState.EraseBool("FireReady.Verification.buildPending"); Build(); return; }
        if(!File.Exists(Request)) return;
        var command=JsonUtility.FromJson<Command>(File.ReadAllText(Request));
        File.Delete(Request);
        try
        {
            if(command.command=="stopPlay")
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying=false;
                Write("passed","stop-play","Mode Play arrêté à la demande.");
                return;
            }
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Arrêter le mode Play avant une vérification complète.");
            if(command.command=="all" || command.command=="generate")
            {
                for(int i=0;i<SceneManager.sceneCount;i++)
                    if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Une scène contient des modifications non enregistrées : enregistrez-la avant la vérification.");
                Write("running","generate","Génération et validation dans l'Editor ouvert.");
                EvacuationSceneBuilder.Complete();
                Write("passed","generate","Scènes et références générées et validées.");
                if(command.command=="all") RunTests("EditMode");
            }
            else if(command.command=="EditMode" || command.command=="PlayMode") RunTests(command.command);
            else if(command.command=="editor-play")
            {
                for(int i=0;i<SceneManager.sceneCount;i++)
                    if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Une scène contient des modifications non enregistrées.");
                EditorSceneManager.OpenScene("Assets/FireReadyVR/Scenes/MainMenu.unity",OpenSceneMode.Single);
                EditorApplication.isPlaying=true;
                Write("passed","editor-play","Scène d’accueil lancée en Play mode dans l’éditeur.");
            }
            else if(command.command=="build") Build();
            else if(command.command=="android-build") BuildAndroid();
        }
        catch(Exception exception) { Write("failed","verification",exception.ToString()); Debug.LogException(exception); }
    }
    static void RunTests(string phase)
    {
        SessionState.SetString(PhaseKey,phase);
        Write("running",phase,"Tests Unity en cours.");
        runner.Execute(new ExecutionSettings(new Filter
        {
            testMode=phase=="EditMode"?TestMode.EditMode:TestMode.PlayMode,
            assemblyNames=new[]{phase=="EditMode"?"FireReadyVR.Evacuation.Tests":"FireReadyVR.Evacuation.PlayModeTests"}
        }));
    }
    static void Build()
    {
        Write("running","windows-build","Construction du lecteur Windows.");
        try { EvacuationBuild.Windows(); Write("passed","windows-build","Tests et build Windows terminés ; recette physique VR distincte."); }
        catch(Exception exception) { Write("failed","windows-build",exception.ToString()); Debug.LogException(exception); }
    }
    static void BuildAndroid()
    {
        Write("running","android-build","Construction de l’APK Android.");
        try
        {
            bool alreadyAndroid=EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android;
            EvacuationBuild.AndroidAPK();
            if(alreadyAndroid) AndroidBuildFinished();
        }
        catch(Exception exception) { AndroidBuildFinished(exception); Debug.LogException(exception); }
    }
    public static void AndroidBuildFinished(Exception exception=null)
    {
        string reportPath=Results+"/android-build.txt";
        string detail=File.Exists(reportPath)?File.ReadAllText(reportPath):"Aucun rapport de build Android n’a été écrit.";
        bool succeeded=exception==null && File.Exists(reportPath) && detail.Contains("Succeeded");
        Write(succeeded?"passed":"failed","android-build",succeeded?detail:(exception!=null?exception.ToString():detail));
    }
    class Callbacks : ICallbacks
    {
        public void RunStarted(ITestAdaptor tests) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { }
        public void RunFinished(ITestResultAdaptor result)
        {
            string phase=SessionState.GetString(PhaseKey,"");
            if(phase=="") return;
            SessionState.EraseString(PhaseKey);
            Directory.CreateDirectory(Results);
            TestRunnerApi.SaveResultToFile(result,Path.GetFullPath(Results+"/"+phase+".xml"));
            bool passed=result.FailCount==0 && result.PassCount>0 && result.TestStatus==TestStatus.Passed;
            Write(passed?"passed":"failed",phase,result.ResultState,result.PassCount,result.FailCount);
            if(passed && phase=="EditMode") EditorApplication.delayCall+=()=>RunTests("PlayMode");
            else if(passed)
            {
                // RunFinished peut encore être appelé en Play : attendre le retour effectif à l'éditeur.
                SessionState.SetBool("FireReady.Verification.buildPending",true);
                if(EditorApplication.isPlaying) EditorApplication.isPlaying=false;
            }
        }
    }
}


}
