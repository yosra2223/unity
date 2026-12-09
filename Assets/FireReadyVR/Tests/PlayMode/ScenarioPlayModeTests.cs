using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using FireReadyVR.Evacuation;

public class ScenarioPlayModeTests
{
    GameManager game;
    PlayerRig player;

    [UnitySetUp]
    public IEnumerator LoadScenario()
    {
        Time.timeScale=1;
        SceneManager.LoadScene("FireReadyVR_Gameplay");
        yield return null;
        game=Object.FindAnyObjectByType<GameManager>();
        Assert.IsNotNull(game,"La scène doit contenir le scénario, généré ou construit par SceneBootstrap.");
        player=game.player;
        Assert.IsNotNull(player.headCamera.GetComponent("TrackedPoseDriver"),"La caméra doit avoir son pilote de pose prêt pour le casque.");
        var objectivePanel=game.hud.objectiveBanner.transform.parent as RectTransform;
        Assert.Greater(game.hud.mode.rectTransform.anchoredPosition.y-objectivePanel.anchoredPosition.y,39f,"Les commandes PC et l'objectif général ne doivent pas se chevaucher.");
        // Les tests déplacent le vrai CharacterController sans simuler un casque ou un clavier.
        player.StopAllCoroutines(); player.enabled=false;
        player.desktop.enabled=false; player.locomotion.enabled=false;
        player.cameraOffset.localPosition=Vector3.zero;
        SetCrouch(false);
        yield return null;
    }
    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Time.timeScale=1;
        if(game && game.reports && !string.IsNullOrEmpty(game.reports.LastSavedPath))
        {
            string path=game.reports.LastSavedPath;
            if(File.Exists(path)) File.Delete(path);
        }
        SceneManager.LoadScene("MainMenu");
        yield return null;
    }
    void SetCrouch(bool crouch)
    {
        float height=crouch?1:1.65f;
        player.Head.localPosition=new Vector3(0,height,0);
        player.body.height=height+.12f;
        player.body.center=Vector3.up*player.body.height*.5f;
    }
    IEnumerator WalkTo(float z)
    {
        int frames=0;
        while(player.transform.position.z<z-.04f)
        {
            if(game.State==ScenarioState.Completed) yield break;
            Assert.Less(frames++,500,"Le CharacterController est bloqué avant z="+z+" ; position="+player.transform.position);
            player.body.Move(new Vector3(0,-.16f,Mathf.Min(.12f,z-player.transform.position.z)));
            yield return new WaitForFixedUpdate();
        }
        yield return null;
    }
    IEnumerator Evacuate(bool makeErrors)
    {
        game.Prepare();
        Assert.AreEqual(ScenarioState.ReadyToEnter,game.State);
        Assert.IsFalse(game.timer.Running);
        yield return WalkTo(-2.2f);
        Assert.AreEqual(ScenarioState.Running,game.State,"L'entrée dans la salle doit déclencher l'alarme.");
        Assert.IsTrue(game.timer.Running);
        Assert.IsNotNull(game.alarm.clip);
        if(!Application.isBatchMode) Assert.IsTrue(game.alarm.isPlaying);
        var first=game.evacuation.doors[0];
        if(!makeErrors) first.Check();
        first.Use(); Assert.IsTrue(first.IsOpen);
        yield return WalkTo(6);
        first.Use(); Assert.IsFalse(first.IsOpen);
        if(makeErrors)
        {
            var elevator=Object.FindAnyObjectByType<ElevatorWarning>();
            elevator.Use(); elevator.Use();
            Assert.IsTrue(game.score.Ledger.Failed("elevator"));
        }
        yield return WalkTo(11.7f);
        SetCrouch(!makeErrors);
        yield return WalkTo(16.2f);
        Assert.IsTrue(game.evacuation.passedSmoke);
        Assert.AreEqual(makeErrors,game.score.Ledger.Failed("smoke"));
        SetCrouch(false);
        yield return WalkTo(26);
        Assert.IsTrue(game.evacuation.passedStairs);
        Assert.Less(player.transform.position.y,.3f,"Les marches doivent conduire au rez-de-chaussée.");
        var exit=game.evacuation.doors[3];
        exit.Check(); exit.Use();
        yield return WalkTo(29);
        exit.Use(); Assert.IsFalse(exit.IsOpen);
        Assert.IsTrue(game.evacuation.passedExit);
        yield return WalkTo(38.5f);
        Assert.AreEqual(ScenarioState.Completed,game.State);
        Assert.IsFalse(game.timer.Running);
        Assert.IsFalse(game.alarm.isPlaying);
        Assert.IsTrue(File.Exists(game.reports.LastSavedPath),game.SaveStatus);
        var saved=JsonUtility.FromJson<ModuleResult>(File.ReadAllText(game.reports.LastSavedPath));
        Assert.AreEqual(game.Result.sessionId,saved.sessionId);
        Assert.AreEqual(game.Result.score,saved.score);
        string folder=Path.Combine(Application.dataPath,"../Documentation/test-results");
        Directory.CreateDirectory(folder);
        File.Copy(game.reports.LastSavedPath,Path.Combine(folder,makeErrors?"e2e-errors.json":"e2e-perfect.json"),true);
    }
    [UnityTest] public IEnumerator SafeRunCompletesWith100()
    {
        yield return Evacuate(false);
        Assert.AreEqual(100,game.Result.score);
        Assert.AreEqual(0,game.Result.errorCount);
        Assert.Greater(game.Result.elapsedSeconds,0);
        string session=game.Result.sessionId;
        game.Complete();
        Assert.AreEqual(session,game.Result.sessionId,"Un second passage au rassemblement ne doit pas créer un nouveau rapport.");
    }
    [UnityTest] public IEnumerator ErrorsAreRecordedOnceAndReduceScore()
    {
        yield return Evacuate(true);
        Assert.AreEqual(50,game.Result.score);
        Assert.AreEqual(3,game.Result.errorCount,"Ouverture non vérifiée, ascenseur et fumée : pas de double comptage à l'audit.");
    }
    [UnityTest] public IEnumerator ClosedDoorAndWallsBlockWalking()
    {
        game.Prepare();
        yield return WalkTo(3);
        for(int i=0;i<15;i++) { player.body.Move(new Vector3(0,-.05f,.15f)); yield return new WaitForFixedUpdate(); }
        Assert.Less(player.transform.position.z,3.9f,"La porte fermée doit bloquer le passage.");
        for(int i=0;i<50;i++) { player.body.Move(new Vector3(-.15f,-.05f,0)); yield return new WaitForFixedUpdate(); }
        Assert.Greater(player.transform.position.x,-4,"Le mur doit bloquer le passage.");
    }
    [UnityTest] public IEnumerator PauseDoesNotAdvanceTimeAndResumeWorks()
    {
        game.Prepare(); yield return WalkTo(-2.2f);
        game.Pause(); float elapsed=game.timer.Elapsed;
        yield return new WaitForSecondsRealtime(.15f);
        Assert.AreEqual(elapsed,game.timer.Elapsed);
        game.Pause(); yield return new WaitForSeconds(.1f);
        Assert.Greater(game.timer.Elapsed,elapsed);
    }
    [UnityTest] public IEnumerator DangerousDoorNeverOpens()
    {
        game.Prepare(); yield return WalkTo(-2.2f);
        var danger=game.evacuation.doors[1]; danger.Check(); danger.Use(); danger.Use();
        Assert.IsFalse(danger.IsOpen);
        Assert.AreEqual(1,game.score.Ledger.Finish(game.score.weights,0,true).errorCount);
    }
    [UnityTest] public IEnumerator ReloadClearsTimeDoorAndScore()
    {
        game.Prepare(); yield return WalkTo(-2.2f);
        game.evacuation.doors[0].Use();
        SceneLoader.Module(); yield return null; yield return null;
        game=Object.FindAnyObjectByType<GameManager>();
        Assert.AreEqual(ScenarioState.Instructions,game.State);
        Assert.AreEqual(0,game.timer.Elapsed);
        Assert.IsFalse(game.evacuation.doors[0].IsOpen);
        Assert.IsFalse(game.evacuation.doors[0].Checked);
        Assert.AreEqual(0,game.score.Ledger.Finish(game.score.weights,0,false).errorCount);
    }
    [UnityTest] public IEnumerator MenuButtonLoadsModule()
    {
        SceneLoader.Menu(); yield return null; yield return null;
        var menu=Object.FindAnyObjectByType<MenuController>(); Assert.IsNotNull(menu);
        Assert.IsTrue(menu.homePanel.activeSelf);
        var button=GameObject.Find("COMMENCER"); Assert.IsNotNull(button);
        button.GetComponent<Button>().onClick.Invoke(); yield return null;
        Assert.IsTrue(menu.detailsPanel.activeSelf,"Le bouton d'accueil doit ouvrir la fiche de mission.");
        var launch=menu.detailsPanel.GetComponentsInChildren<Button>(true)
            .FirstOrDefault(x=>x.GetComponent<UIActions>() && x.GetComponent<UIActions>().command==UICommand.LoadModule);
        Assert.IsNotNull(launch,"La fiche doit proposer le lancement de la mission.");
        launch.onClick.Invoke(); yield return null; yield return null;
        game=Object.FindAnyObjectByType<GameManager>();
        Assert.IsNotNull(game);
        Assert.AreEqual(ScenarioState.Instructions,game.State);
    }
    [UnityTest] public IEnumerator ForbiddenBranchIsDetectedWhenWalkedInto()
    {
        game.Prepare(); yield return WalkTo(-2.2f);
        var first=game.evacuation.doors[0]; first.Check(); first.Use();
        yield return WalkTo(11);
        for(int i=0;i<25;i++)
        {
            player.body.Move(new Vector3(.12f,-.05f,0));
            yield return new WaitForFixedUpdate();
        }
        Assert.Greater(player.transform.position.x,2.3f,"La branche interdite doit être accessible avant la porte dangereuse.");
        Assert.IsTrue(game.score.Ledger.Failed("path"));
    }
    [UnityTest] public IEnumerator AutomaticDemoCompletesRealRouteWithoutErrors()
    {
        var demo=Object.FindAnyObjectByType<AutomaticDemo>();
        Assert.IsNotNull(demo,"Le bouton de démonstration doit être installé dans les scènes existantes.");
        demo.walkingSpeed=8;
        demo.explanationSeconds=.01f;
        demo.StartDemo();
        float deadline=Time.realtimeSinceStartup+90;
        while(demo.IsRunning && Time.realtimeSinceStartup<deadline) yield return null;
        Assert.AreEqual(ScenarioState.Completed,game.State,"La démonstration doit traverser les vrais déclencheurs jusqu'au rassemblement.");
        Assert.IsNotNull(game.Result);
        Assert.AreEqual(100,game.Result.score);
        Assert.AreEqual(0,game.Result.errorCount);
        Assert.AreEqual(5,game.Result.completedAdditionalObjectives,"La démonstration doit exécuter les cinq objectifs bonus.");
        Assert.AreEqual(5,game.Result.totalAdditionalObjectives);
        Assert.IsTrue(game.evacuation.passedSmoke && game.evacuation.passedStairs && game.evacuation.passedExit);
        foreach(var door in game.evacuation.doors.Where(door=>door.required))
        {
            Assert.IsTrue(door.Checked && door.WasOpened);
            Assert.IsFalse(door.IsOpen);
        }
    }
    [UnityTest] public IEnumerator ZeroWeightsKeepInstructionsVisible()
    {
        game.score.weights=new ScoreWeights{safePath=0,doors=0,smoke=0,elevator=0,closing=0,assembly=0};
        game.Prepare(); yield return null;
        Assert.AreEqual(ScenarioState.Instructions,game.State);
        Assert.IsFalse(game.timer.Running);
        Assert.IsNotEmpty(game.hud.instructionFeedback.text);
    }
    [UnityTest] public IEnumerator GrabSocketPracticeCanPickAndDockRadioOnPC()
    {
        var trainer=Object.FindAnyObjectByType<GrabSocketTrainer>();
        Assert.IsNotNull(trainer,"L'atelier de manipulation VR doit être présent dans la scène.");
        trainer.ResetPractice();
        player.Head.rotation=Quaternion.LookRotation(trainer.item.transform.position-player.Head.position,Vector3.up);
        Physics.SyncTransforms(); yield return null;
        Assert.IsTrue(trainer.TryDesktopInteract(player.Head),"E doit saisir la radio visée.");
        Assert.IsTrue(trainer.item.transform.IsChildOf(player.Head),"La radio doit suivre la caméra durant la prévisualisation PC.");

        player.Head.rotation=Quaternion.LookRotation(trainer.socket.transform.position-player.Head.position,Vector3.up);
        Physics.SyncTransforms(); yield return null;
        Assert.IsTrue(trainer.TryDesktopInteract(player.Head),"E doit déposer la radio visée dans le socket.");
        Assert.IsTrue(trainer.IsComplete,"Le témoin de l'atelier doit confirmer l'enclenchement.");
        Assert.AreEqual(trainer.socket.attachTransform,trainer.item.transform.parent,"Le socket doit fixer la radio au point d'accroche.");
    }
}
