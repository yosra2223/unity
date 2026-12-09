using NUnit.Framework;
using FireReadyVR.Evacuation;
public class EvaluationTests
{
    static EvaluationLedger PerfectLedger(bool checkSecondDoor=true,bool closeSecondDoor=true,bool crouchedInSmoke=true)
    {
        var ledger=new EvaluationLedger();
        foreach(var id in new[]{"Porte de départ:checked","stairs","exit","smoke:passed","Porte de départ:closed","assembly"}) ledger.RecordCorrect(id);
        if(crouchedInSmoke) ledger.RecordCorrect("Zone fumée:crouched");
        if(checkSecondDoor) ledger.RecordCorrect("Sortie de secours A:checked");
        if(closeSecondDoor) ledger.RecordCorrect("Sortie de secours A:closed");
        return ledger;
    }
    [Test] public void PerfectRunIs100() { Assert.AreEqual(100,PerfectLedger().Finish(new ScoreWeights(),42,true).score); }
    [Test] public void RepeatedErrorCountsOnce()
    {
        var ledger=PerfectLedger(); ledger.RecordError("elevator","elevator","Ascenseur"); ledger.RecordError("elevator","elevator","Ascenseur");
        var report=ledger.Finish(new ScoreWeights(),42,true); Assert.AreEqual(1,report.errorCount); Assert.AreEqual(85,report.score);
    }
    [Test] public void CorrectActionsAreUnique()
    {
        var ledger=new EvaluationLedger(); ledger.RecordCorrect("door:A"); ledger.RecordCorrect("door:A"); ledger.RecordCorrect("door:B");
        Assert.AreEqual(2,ledger.Finish(new ScoreWeights(),0,true).correctActions);
    }
    [Test] public void SpeedHasNoInfluence()
    { var first=PerfectLedger(); var second=PerfectLedger(); Assert.AreEqual(first.Finish(new ScoreWeights(),5,true).score,second.Finish(new ScoreWeights(),500,true).score); }
    [Test] public void FailedCategoryCannotBeRecoveredByRepeatedAction()
    {
        var ledger=PerfectLedger(); ledger.RecordError("door:A","doors","Erreur"); ledger.RecordCorrect("door:A");
        Assert.AreEqual(95,ledger.Finish(new ScoreWeights(),10,true).score);
    }
    [Test] public void PartialDoorChecksEarnPartialCredit()
    {
        var ledger=PerfectLedger(checkSecondDoor:false); ledger.RecordError("door:B:unchecked","doors","Non vérifiée");
        Assert.AreEqual(93,ledger.Finish(new ScoreWeights(),10,true).score);
    }
    [Test] public void SmokeTraversalAndCrouchingEarnSeparateCredit()
    {
        var ledger=PerfectLedger(); ledger.RecordError("smoke:standing","smoke","Trop haut");
        var result=ledger.Finish(new ScoreWeights(),10,true);
        Assert.AreEqual(95,result.score);
        StringAssert.Contains("15 / 20",result.scoreBreakdown[2]);
    }
    [Test] public void PassingSmokeWithoutCrouchingEarnsHalfSmokeCredit()
    {
        var ledger=PerfectLedger(crouchedInSmoke:false); ledger.RecordError("smoke:standing","smoke","Trop haut");
        var result=ledger.Finish(new ScoreWeights(),10,true);
        Assert.AreEqual(90,result.score);
        StringAssert.Contains("10 / 20",result.scoreBreakdown[2]);
    }
    [Test] public void ClosingOneOfTwoDoorsEarnsPartialCredit()
    {
        var ledger=PerfectLedger(closeSecondDoor:false); ledger.RecordError("door:B:left-open","closing","Restée ouverte");
        Assert.AreEqual(95,ledger.Finish(new ScoreWeights(),10,true).score);
    }
    [Test] public void IncompleteIsNotSuccessful()
    { var result=new EvaluationLedger().Finish(new ScoreWeights(),5,false); Assert.AreEqual(0,result.score); Assert.AreEqual("Incomplet",result.status); }
    [Test] public void EmptyWeightsAreRejected()
    { Assert.Throws<System.InvalidOperationException>(()=>new EvaluationLedger().Finish(new ScoreWeights{safePath=0,doors=0,smoke=0,elevator=0,closing=0,assembly=0},0,true)); }
}
