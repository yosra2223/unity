using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using FireReadyVR.Evacuation;
using Unity.XR.CoreUtils;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEditor.XR.OpenXR.Features;
using System.Reflection;

[InitializeOnLoad]
public static class EvacuationSceneBuilder
{
    const string Root="Assets/FireReadyVR";
    static EvacuationSceneBuilder()
    {
        // A fresh Unity window can start on an unsaved "Untitled" scene. Load
        // the project's actual entry scene so pressing Play never shows only sky.
        EditorApplication.delayCall += OpenMenuWhenNoSceneIsLoaded;
    }

    static void OpenMenuWhenNoSceneIsLoaded()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        var active=EditorSceneManager.GetActiveScene();
        if(active.IsValid() && !string.IsNullOrEmpty(active.path)) return;
        string path=Root+"/Scenes/MainMenu.unity";
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
            EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
    }

    [MenuItem("FireReady VR/Game - Setup Project")]
    public static void Setup()
    {
        foreach(var folder in new[]{"Scenes","Prefabs","Models","Materials","Audio","XR","Resources"}) Directory.CreateDirectory(Root+"/"+folder);
        AssetDatabase.Refresh();
        // Force URP as the project default as well as at each quality level.
        // Without the global fallback, Unity can draw URP materials and TMP labels pink.
        var pcPipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        var mobilePipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
        if(pcPipeline)
        {
            GraphicsSettings.defaultRenderPipeline=pcPipeline;
            var qualitySettings=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
            if(qualitySettings)
            {
                var serializedQuality=new SerializedObject(qualitySettings);
                var levels=serializedQuality.FindProperty("m_QualitySettings");
                for(int quality=0;quality<levels.arraySize;quality++)
                {
                    var pipeline=levels.GetArrayElementAtIndex(quality).FindPropertyRelative("customRenderPipeline");
                    if(pipeline!=null) pipeline.objectReferenceValue=quality==0 && mobilePipeline?mobilePipeline:pcPipeline;
                }
                serializedQuality.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(qualitySettings);
            }
            EditorUtility.SetDirty(pcPipeline);
            if(mobilePipeline) EditorUtility.SetDirty(mobilePipeline);
        }
        PlayerSettings.productName="FireReadyVR_Evacuation";
        PlayerSettings.companyName="FireReadyVR";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.firereadyvr.evacuation");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        // Le paquet expose sa fabrique sur une classe Editor interne : utiliser sa méthode publique
        // pour créer les réglages exactement comme le panneau Project Settings.
        var providerType=typeof(FeatureHelpers).Assembly.GetType("UnityEditor.XR.OpenXR.OpenXRPackageSettings",true);
        providerType.GetMethod("GetOrCreateInstance",BindingFlags.Public|BindingFlags.Static).Invoke(null,null);
        // Unity 6 du projet d'origine conservé pour ne pas modifier les assets URP.
        var settings=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(Root+"/XR/GeneralSettings.asset");
        if(!settings) { settings=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>(); AssetDatabase.CreateAsset(settings,Root+"/XR/GeneralSettings.asset"); }
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey,settings,true);
        foreach(var group in new[]{BuildTargetGroup.Standalone,BuildTargetGroup.Android})
        {
            if(group==BuildTargetGroup.Android && !BuildPipeline.IsBuildTargetSupported(group,BuildTarget.Android))
            { Debug.Log("Android Build Support absent : OpenXR Windows est configuré ; relancer Setup après installation du module Android pour un casque autonome."); continue; }
            var general=settings.SettingsForBuildTarget(group);
            if(!general)
            {
                general=ScriptableObject.CreateInstance<XRGeneralSettings>();
                AssetDatabase.CreateAsset(general,Root+"/XR/"+group+"General.asset"); settings.SetSettingsForBuildTarget(group,general);
            }
            string managerPath=Root+"/XR/"+group+"Manager.asset";
            var manager=AssetDatabase.LoadAssetAtPath<XRManagerSettings>(managerPath);
            if(!manager)
            {
                // A prior partial setup can leave an empty .asset file that prevents CreateAsset.
                if(File.Exists(managerPath)) AssetDatabase.DeleteAsset(managerPath);
                manager=ScriptableObject.CreateInstance<XRManagerSettings>();
                AssetDatabase.CreateAsset(manager,managerPath);
            }
            general.Manager=manager;
            general.InitManagerOnStart=false;
            EditorUtility.SetDirty(general);
            if(!XRPackageMetadataStore.AssignLoader(general.Manager,"UnityEngine.XR.OpenXR.OpenXRLoader",group))
                throw new InvalidOperationException("Impossible d'activer OpenXR pour "+group+". Vérifier Package Manager.");
            FeatureHelpers.RefreshFeatures(group);
            var openxr=OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if(!openxr) throw new InvalidOperationException("Réglages OpenXR absents : ouvrir Project Settings > XR Plug-in Management > OpenXR puis relancer Setup.");
            foreach(var feature in openxr.GetFeatures<OpenXRFeature>())
            {
                string type=feature.GetType().Name;
                if(type=="OculusTouchControllerProfile" || type=="MetaQuestTouchPlusControllerProfile" || type=="MetaQuestTouchProControllerProfile" || type=="HTCViveControllerProfile" || type=="HPReverbG2ControllerProfile" || type=="ValveIndexControllerProfile" || type=="MicrosoftMotionControllerProfile" || type=="KHRSimpleControllerProfile" || (group==BuildTargetGroup.Android && type=="MetaQuestFeature"))
                { feature.enabled=true; EditorUtility.SetDirty(feature); }
            }
            EditorUtility.SetDirty(openxr); EditorUtility.SetDirty(general.Manager); EditorUtility.SetDirty(general);
        }
        // AssignLoader writes a platform-specific XRGeneralSettings under the shared key.
        // Restore the per-build-target container after configuring every platform.
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey,settings,true);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        XRGeneralSettings.Instance=settings.SettingsForBuildTarget(BuildTargetGroup.Standalone);
        EditorUtility.SetDirty(settings);
        var playerSettings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var input=playerSettings.FindProperty("activeInputHandler"); if(input!=null) { input.intValue=1; playerSettings.ApplyModifiedPropertiesWithoutUndo(); }
        AssetDatabase.SaveAssets();
        Debug.Log("FireReadyVR : OpenXR, profils contrôleurs et Input System configurés. Vérifier Project Validation pour le casque retenu.");
    }

    [MenuItem("FireReady VR/Game - Generate Environment")]
    public static void Environment() { Complete(); }
    [MenuItem("FireReady VR/Game - Generate UI")]
    public static void UI() { Complete(); }
    [MenuItem("FireReady VR/Game - Generate Complete Scene")]
    public static void Complete()
    {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Setup();
        if(!Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"))
            throw new InvalidOperationException("Importer les ressources TMP : Window > TextMeshPro > Import TMP Essential Resources.");
        Generate(true,"MainMenu"); Generate(false,"FireReadyVR_Gameplay");
        AssetDatabase.DeleteAsset(Root+"/Scenes/Module4_Evacuation.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Root+"/Scenes/MainMenu.unity",true),new EditorBuildSettingsScene(Root+"/Scenes/FireReadyVR_Gameplay.unity",true)};
        AssetDatabase.SaveAssets();
        Validate();
        EditorSceneManager.OpenScene(Root+"/Scenes/MainMenu.unity");
    }
    static void Generate(bool menu,string sceneName)
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=SceneFactory.Build(menu);
        PersistMaterials(root);
        if(!menu)
        {
            var rig=root.GetComponentInChildren<PlayerRig>();
            PrefabUtility.SaveAsPrefabAsset(rig.gameObject,Root+"/Prefabs/PlayerRig.prefab");
            var doors=root.GetComponentsInChildren<DoorInteraction>();
            for(int i=0;i<doors.Length;i++) PrefabUtility.SaveAsPrefabAsset(doors[i].hinge.parent.gameObject,Root+"/Prefabs/Door_"+i+".prefab");
            var smoke=root.GetComponentInChildren<SmokeZone>();
            PrefabUtility.SaveAsPrefabAsset(smoke.gameObject,Root+"/Prefabs/SmokeZone.prefab");
        }
        EditorSceneManager.SaveScene(scene,Root+"/Scenes/"+sceneName+".unity");
    }
    static void PersistMaterials(GameObject root)
    {
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var materials=renderer.sharedMaterials;
            for(int i=0;i<materials.Length;i++)
            {
                var material=materials[i]; if(!material || AssetDatabase.Contains(material)) continue;
                string name=string.Concat(material.name.Select(c=>char.IsLetterOrDigit(c)?c:'_'));
                string path=Root+"/Materials/"+name+".mat";
                var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(existing) { EditorUtility.CopySerialized(material,existing); materials[i]=existing; }
                else AssetDatabase.CreateAsset(material,path);
            }
            renderer.sharedMaterials=materials;
        }
    }
    [MenuItem("FireReady VR/Game - Validate Project")]
    public static void Validate()
    {
        int errors=0;
        Action<bool,string> require=(condition,message)=> { if(!condition) { errors++; Debug.LogError(message); } };
        foreach(string resource in new[]{"FireReadyInput","Alarm","Confirm","Warning","Smoke","MenuFireAccent","Fonts & Materials/LiberationSans SDF"})
            require(Resources.Load(resource)!=null,"Ressource absente : "+resource);
        var previous=EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach(string sceneName in new[]{"MainMenu","FireReadyVR_Gameplay"})
            {
                var scene=EditorSceneManager.OpenScene(Root+"/Scenes/"+sceneName+".unity",OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();
                require(!roots.Any(r=>r.GetComponent<SceneBootstrap>()),sceneName+" : scène d'entrée, lancer Generate Complete Scene pour enregistrer le contenu.");
                foreach(var root in roots)
                    foreach(var transform in root.GetComponentsInChildren<Transform>(true))
                    {
                        require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject)==0,"Script absent : "+transform.name);
                        foreach(var component in transform.GetComponents<Component>())
                        {
                            if(!component) continue;
                            if(component is MobileTouchControls mobile)
                            {
                                require(mobile.rig,"Rig tactile absent : "+transform.name);
                                require(mobile.controlsGroup,"Groupe de commandes tactiles absent : "+transform.name);
                                require(mobile.interactButton && mobile.crouchButton && mobile.pauseButton && mobile.crouchLabel,
                                        "Boutons tactiles incomplets : "+transform.name);
                            }
                            var serialized=new SerializedObject(component);
                            var property=serialized.GetIterator();
                            while(property.NextVisible(true))
                                if(property.propertyType==SerializedPropertyType.ObjectReference)
                                {
                                    // Ces deux références de scène utilisent EntityId dans Unity 6 et ne se résolvent pas comme ObjectReference en batch.
                                    if(component is MobileTouchControls && (property.propertyPath=="moveStick" || property.propertyPath=="lookPad"))
                                    {
                                        require(property.objectReferenceValue!=null || property.objectReferenceEntityIdValue!=UnityEngine.EntityId.None,
                                            "Référence tactile non sérialisée : "+transform.name+"."+property.propertyPath);
                                        continue;
                                    }
                                    require(property.objectReferenceValue!=null || property.objectReferenceEntityIdValue==UnityEngine.EntityId.None,
                                        "Référence manquante : "+transform.name+"."+property.propertyPath);
                                }
                        }
                    }
                require(roots.Sum(root=>root.GetComponentsInChildren<EventSystem>(true).Length)==1,"Un unique EventSystem est requis");
                var rig=UnityEngine.Object.FindAnyObjectByType<PlayerRig>(); require(rig!=null,"XR Origin absent");
                if(rig)
                {
                    require(rig.GetComponent<XROrigin>() && rig.headCamera && rig.cameraOffset && rig.body && rig.desktop && rig.locomotion,"Références du rig incomplètes");
                    require(rig.hands!=null && rig.hands.Length==2,"Deux contrôleurs VR requis");
                    if(rig.hands!=null) foreach(var hand in rig.hands)
                        require(hand && hand.GetComponentInChildren<XRRayInteractor>(true) && hand.GetComponentInChildren<XRDirectInteractor>(true),"Rayon ou interaction directe absent d'une main");
                }
                foreach(var canvas in roots.SelectMany(root=>root.GetComponentsInChildren<Canvas>(true)))
                    require(canvas.renderMode==RenderMode.WorldSpace && canvas.worldCamera ||
                            canvas.renderMode==RenderMode.ScreenSpaceOverlay && canvas.GetComponent<CanvasScaler>(),
                        "Canvas ou caméra UI invalide : "+canvas.name);
                foreach(var check in roots.SelectMany(root=>root.GetComponentsInChildren<DoorCheck>(true)))
                    require(check.door,"Bouton de vérification sans porte : "+check.name);
                if(sceneName=="FireReadyVR_Gameplay")
                {
                    var game=UnityEngine.Object.FindAnyObjectByType<GameManager>(); require(game!=null,"GameManager absent");
                    if(game)
                    {
                        require(game.hud && game.player && game.timer && game.score && game.reports && game.evacuation,"Référence du scénario absente");
                        if(game.evacuation)
                        {
                            require(game.evacuation.doors!=null && game.evacuation.doors.Length>=3,"Portes absentes");
                            if(game.evacuation.doors!=null)
                            {
                                foreach(var door in game.evacuation.doors) require(door && door.hinge && door.GetComponent<Collider>(),"Référence ou collider de porte absent");
                                require(game.evacuation.doors.Count(door=>door && door.required)>=2,"Deux portes obligatoires sont requises");
                            }
                        }
                        if(game.hud) require(game.hud.instructionFeedback && game.hud.resultText && game.hud.saveText && game.hud.feedback,"Références UI incomplètes");
                        if(game.score) require(game.score.weights!=null && game.score.weights.Total>0,"Barème nul");
                    }
                    var xr=UnityEngine.XR.Management.XRGeneralSettings.Instance;
                    require(xr && xr.Manager && xr.Manager.activeLoaders.Any(loader=>loader && loader.GetType().Name=="OpenXRLoader"),"OpenXR loader Standalone absent");
                    var perTarget=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(Root+"/XR/GeneralSettings.asset");
                    var android=perTarget?perTarget.SettingsForBuildTarget(BuildTargetGroup.Android):null;
                    require(android && android.Manager && android.Manager.activeLoaders.Any(loader=>loader && loader.GetType().Name=="OpenXRLoader"),"OpenXR loader Android absent");
                    var androidOpenXR=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
                    require(androidOpenXR && androidOpenXR.GetFeatures<OpenXRFeature>().Any(feature=>feature && feature.GetType().Name=="MetaQuestFeature" && feature.enabled),"Support Meta Quest OpenXR Android absent");
                    var smoke=UnityEngine.Object.FindAnyObjectByType<SmokeZone>();
                    require(smoke && smoke.volume && smoke.particles && smoke.volume.isTrigger,"Fumée ou références de sa zone absentes");
                    var grab=UnityEngine.Object.FindAnyObjectByType<XRGrabInteractable>();
                    require(grab && grab.GetComponent<Rigidbody>() && grab.GetComponent<Collider>(),"Objet VR Grab ou Rigidbody absent");
                    var socket=UnityEngine.Object.FindAnyObjectByType<XRSocketInteractor>();
                    require(socket && socket.attachTransform && socket.GetComponent<Collider>() && socket.GetComponent<Collider>().isTrigger,"Socket VR ou point d'accroche absent");
                    var trainer=UnityEngine.Object.FindAnyObjectByType<GrabSocketTrainer>();
                    require(trainer && trainer.item && trainer.socket==socket && trainer.statusLight && trainer.statusText,
                        "Atelier Grab & Socket : guidage ou références incomplètes");
                    if(trainer && trainer.item)
                        require(trainer.item.movementType==XRBaseInteractable.MovementType.Instantaneous || trainer.item.GetComponent<Rigidbody>().isKinematic,
                            "Objet Grab : mouvement VR incompatible avec son Rigidbody");
                    require(UnityEngine.Object.FindAnyObjectByType<AssemblyPoint>()!=null,"Rassemblement absent");
                    require(UnityEngine.Object.FindAnyObjectByType<ScenarioEntry>()!=null,"Déclencheur d'entrée dans la salle absent");
                    require(UnityEngine.Object.FindAnyObjectByType<ElevatorWarning>()!=null,"Bouton d'ascenseur absent");
                }
            }
        }
        finally
        {
            // Un lancement batch Android peut démarrer sans aucune scène chargée.
            // RestoreSceneManagerSetup rejette un tableau vide (ou sans scène active).
            if(previous!=null && previous.Length>0 && previous.Any(scene=>scene.isActive))
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            else if(EditorSceneManager.GetSceneManagerSetup().Length==0 || !EditorSceneManager.GetActiveScene().IsValid())
                EditorSceneManager.OpenScene(Root+"/Scenes/MainMenu.unity",OpenSceneMode.Single);
        }
        Directory.CreateDirectory("Documentation");
        File.WriteAllText("Documentation/UNITY_VALIDATION.txt",DateTime.UtcNow.ToString("O")+"\nValidation structurelle Unity : "+errors+" erreur(s).\nLes tests de jouabilité et au casque restent distincts.");
        if(errors>0) throw new InvalidOperationException("Validation : "+errors+" erreur(s), voir Console.");
        Debug.Log("FireReady VR : validation structurelle réussie.");
    }
}
