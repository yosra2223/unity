using FireReadyVR.Evacuation;
using System.Text.Json;
int passed=0;
void Check(string name, Action test)
{
    test(); passed++; Console.WriteLine("PASS " + name);
}
void Equal<T>(T expected,T actual) { if(!Equals(expected,actual)) throw new Exception($"Expected {expected}; got {actual}"); }
void Perfect(EvaluationLedger l,bool checkSecond=true,bool closeSecond=true,bool crouchedInSmoke=true)
{
    foreach(var id in new[]{"Porte de départ:checked","stairs","exit","smoke:passed","Porte de départ:closed","assembly"}) l.RecordCorrect(id);
    if(checkSecond) l.RecordCorrect("Sortie de secours A:checked");
    if(closeSecond) l.RecordCorrect("Sortie de secours A:closed");
    if(crouchedInSmoke) l.RecordCorrect("Zone fumée:crouched");
}
Check("perfect score",()=>{var l=new EvaluationLedger();Perfect(l);Equal(100,l.Finish(new ScoreWeights(),65,true).score);});
Check("no speed bonus",()=>{var a=new EvaluationLedger();var b=new EvaluationLedger();Perfect(a);Perfect(b);Equal(a.Finish(new ScoreWeights(),1,true).score,b.Finish(new ScoreWeights(),10000,true).score);});
Check("unique correct actions",()=> { var l=new EvaluationLedger(); l.RecordCorrect("a"); l.RecordCorrect("a"); l.RecordCorrect("b"); Equal(2,l.Finish(new ScoreWeights(),0,true).correctActions); });
Check("unique errors",()=> { var l=new EvaluationLedger(); Perfect(l); for(int i=0;i<100;i++) l.RecordError("lift","elevator","Ascenseur"); var r=l.Finish(new ScoreWeights(),4,true); Equal(1,r.errorCount); Equal(85,r.score); });
Check("distinct doors counted independently",()=> {var l=new EvaluationLedger(); Perfect(l); l.RecordError("A","doors","A"); l.RecordError("B","doors","B"); var r=l.Finish(new ScoreWeights(),0,true); Equal(2,r.errorCount); Equal(95,r.score);});
Check("correct action does not erase error",()=>{var l=new EvaluationLedger(); Perfect(l); l.RecordError("A","doors","Erreur"); l.RecordCorrect("A"); Equal(95,l.Finish(new ScoreWeights(),0,true).score);});
Check("one verified door earns partial credit",()=>{var l=new EvaluationLedger();Perfect(l,checkSecond:false);l.RecordError("door:missed","doors","Non vérifiée");var r=l.Finish(new ScoreWeights(),0,true);Equal(93,r.score);Equal(true,r.scoreBreakdown[1].Contains("8 / 15"));});
Check("smoke traversal and crouch retain partial credit",()=>{var l=new EvaluationLedger();Perfect(l);l.RecordError("standing","smoke","Trop haut");var r=l.Finish(new ScoreWeights(),0,true);Equal(95,r.score);Equal(true,r.scoreBreakdown[2].Contains("15 / 20"));});
Check("smoke traversal without crouch earns half credit",()=>{var l=new EvaluationLedger();Perfect(l,crouchedInSmoke:false);l.RecordError("standing","smoke","Trop haut");var r=l.Finish(new ScoreWeights(),0,true);Equal(90,r.score);Equal(true,r.scoreBreakdown[2].Contains("10 / 20"));});
Check("closing one door earns partial credit",()=>{var l=new EvaluationLedger();Perfect(l,closeSecond:false);l.RecordError("left-open","closing","Restée ouverte");var r=l.Finish(new ScoreWeights(),0,true);Equal(95,r.score);Equal(true,r.scoreBreakdown[4].Contains("5 / 10"));});
Check("all errors produce zero",()=>{var l=new EvaluationLedger(); foreach(var c in new[]{"path","doors","smoke","elevator","closing","assembly"}) l.RecordError(c,c,c); Equal(0,l.Finish(new ScoreWeights(),0,true).score);});
Check("incomplete cannot pass",()=>{var r=new EvaluationLedger().Finish(new ScoreWeights(),8,false); Equal(0,r.score); Equal("Incomplet",r.status);});
Check("weights normalized to 100",()=>{var l=new EvaluationLedger(); Perfect(l); l.RecordError("a","elevator","Erreur"); var w=new ScoreWeights{safePath=10,doors=10,smoke=10,elevator=10,closing=10,assembly=50}; Equal(90,l.Finish(w,1,true).score);});
Check("negative weights clamped",()=>{var w=new ScoreWeights{safePath=-20}; Equal(80,w.Total);var l=new EvaluationLedger();Perfect(l);Equal(100,l.Finish(w,0,true).score);});
Check("empty weights rejected",()=>{bool threw=false;try{new EvaluationLedger().Finish(new ScoreWeights{safePath=0,doors=0,smoke=0,elevator=0,closing=0,assembly=0},0,true);}catch(InvalidOperationException){threw=true;} Equal(true,threw);});
Check("negative duration clamped",()=>Equal(0f,new EvaluationLedger().Finish(new ScoreWeights(),-10,true).elapsedSeconds));
Check("session ids unique",()=>{var l=new EvaluationLedger(); Equal(false,l.Finish(new ScoreWeights(),0,true).sessionId==l.Finish(new ScoreWeights(),0,true).sessionId);});
Check("recommendations reflect errors",()=>{var l=new EvaluationLedger();Perfect(l);l.RecordError("a","smoke","Fumée");var r=l.Finish(new ScoreWeights(),0,true);Equal(1,r.recommendations.Count);Equal(5,r.respectedInstructions.Count);});
Check("new ledger resets session",()=>{var l=new EvaluationLedger();l.RecordError("a","path","Erreur");var fresh=new EvaluationLedger();Perfect(fresh);Equal(100,fresh.Finish(new ScoreWeights(),0,true).score);});
Check("JSON roundtrip to disk",()=>{
    var l=new EvaluationLedger();l.RecordError("door","doors","Porte non vérifiée");var r=l.Finish(new ScoreWeights(),42.5f,true);
    var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
    string path=Path.Combine(Path.GetTempPath(),"FireReadyVR-"+Guid.NewGuid()+".json");
    try{File.WriteAllText(path,JsonSerializer.Serialize(r,options));var copy=JsonSerializer.Deserialize<ModuleResult>(File.ReadAllText(path),options)!;Equal(r.score,copy.score);Equal("Porte non vérifiée",copy.errors[0]);Equal(r.elapsedSeconds,copy.elapsedSeconds);}finally{File.Delete(path);}
});
Console.WriteLine($"{passed} tests passed. Pure C# logic only; Unity runtime and JsonUtility not exercised.");
