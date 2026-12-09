using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
var files=Directory.GetFiles("Assets/FireReadyVR","*.cs",SearchOption.AllDirectories);
int count=0;
foreach(var file in files)
{
    var tree=CSharpSyntaxTree.ParseText(File.ReadAllText(file),new CSharpParseOptions(LanguageVersion.CSharp9),file);
    foreach(var diagnostic in tree.GetDiagnostics().Where(x=>x.Severity==DiagnosticSeverity.Error)) { Console.WriteLine(diagnostic); count++; }
}
Console.WriteLine($"C# syntax: {files.Length} files, {count} errors. No Unity semantic compilation performed.");
if(args.Contains("--probe-cached-assemblies"))
{
    string cache="Library/Bee/Android/Prj/IL2CPP/Il2CppBackup/Managed";
    var references=Directory.GetFiles(cache,"*.dll").Select(path=>MetadataReference.CreateFromFile(Path.GetFullPath(path)));
    var trees=files.Where(path=>path.Replace('\\','/').Contains("/Scripts/")).Select(path=>CSharpSyntaxTree.ParseText(File.ReadAllText(path),path:path));
    var probe=CSharpCompilation.Create("FireReadyVR.Probe",trees,references,new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    Directory.CreateDirectory("tmp");
    File.WriteAllLines("tmp/semantic-probe.txt",probe.GetDiagnostics().Select(d=>d.ToString()));
    Console.WriteLine("Incomplete cached-assembly probe written to tmp/semantic-probe.txt. This is not a Unity compilation.");
}
Environment.ExitCode=count==0?0:1;
