using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using TMPro;
namespace FireReadyVR.Evacuation
{
    // Même constructeur pour les scènes d'entrée et pour les scènes enregistrées par l'éditeur.
    public static partial class SceneFactory
    {
        public static readonly Color Navy=new Color(.035f,.07f,.12f);
        public static readonly Color Green=new Color(.08f,.65f,.44f);
        public static readonly Color Orange=new Color(1,.40f,.12f);
        static Transform environment;
        static Material wall,floor,trim,green,orange,red,wood,glass;
        public static GameObject Build(bool menu)
        {
            var root=new GameObject(menu?"FireReadyVR_MainMenu":"FireReadyVR_Gameplay");
            environment=Child("Environment",root.transform).transform;
            wall=Mat("Plâtre ivoire",new Color(.76f,.80f,.81f));
            floor=Mat("Sol bleu ardoise",new Color(.16f,.22f,.27f));
            trim=Mat("Métal bleu nuit",Navy); green=Mat("Sécurité",Green);
            orange=Mat("Alerte",Orange); red=Mat("Danger",new Color(.7f,.08f,.06f));
            wood=Mat("Bois clair",new Color(.56f,.36f,.22f)); glass=Mat("Fenêtre bleu pâle",new Color(.32f,.65f,.76f));
            var sun=Child("Lumière naturelle",root.transform).AddComponent<Light>();
            sun.type=LightType.Directional; sun.intensity=1.15f; sun.transform.rotation=Quaternion.Euler(48,-25,0);
            RenderSettings.ambientLight=new Color(.48f,.55f,.64f);
            RenderSettings.fog=false;
            Child("XR Interaction Manager",root.transform).AddComponent<XRInteractionManager>();
            var es=Child("EventSystem",root.transform); es.AddComponent<EventSystem>();
            es.AddComponent<XRUIInputModule>();
            var touchModule=es.AddComponent<InputSystemUIInputModule>();
            touchModule.AssignDefaultActions(); touchModule.enabled=false;
            var player=CreatePlayer(root.transform,menu?Vector3.zero:new Vector3(0,3.05f,-6.5f));
            if(menu)
            {
                Box("Plateforme accueil",new Vector3(0,-.15f,1),new Vector3(20,.3f,20),floor);
                Box("Mur accueil",new Vector3(0,2.5f,9),new Vector3(16,5,.25f),trim);
                Box("Mur latéral gauche",new Vector3(-8,2.5f,5),new Vector3(.25f,5,8),wall);
                Box("Mur latéral droit",new Vector3(8,2.5f,5),new Vector3(.25f,5,8),wall);
                Box("Panneau vitré gauche",new Vector3(-5.6f,2.6f,8.82f),new Vector3(4.4f,3.3f,.06f),glass,false);
                Box("Panneau vitré droit",new Vector3(5.6f,2.6f,8.82f),new Vector3(4.4f,3.3f,.06f),glass,false);
                var ceiling=GlowMat("Lumière indirecte froide",new Color(.16f,.62f,.78f));
                Box("Lumière plafond",new Vector3(0,4.96f,5.3f),new Vector3(5.6f,.035f,1.2f),ceiling,false);
                CreateMenuPortal();
                CreateMenu(root.transform,player);
                return root;
            }
            var game=Child("Scenario",root.transform).AddComponent<GameManager>();
            game.timer=game.gameObject.AddComponent<TimerManager>();
            game.score=game.gameObject.AddComponent<ScoreManager>();
            game.reports=game.gameObject.AddComponent<ReportManager>();
            game.evacuation=game.gameObject.AddComponent<EvacuationManager>();
            game.player=player;
            game.alarm=game.gameObject.AddComponent<AudioSource>();
            game.alarm.clip=Resources.Load<AudioClip>("Alarm"); game.alarm.loop=true; game.alarm.volume=.12f; game.alarm.playOnAwake=false;
            CreateBuilding(game);
            CreateGrabSocketPractice(root.transform);
            game.hud=CreateHUD(root.transform,player);
            return root;
        }
        public static GameObject Child(string name,Transform parent)
        { var item=new GameObject(name); item.transform.SetParent(parent,false); return item; }
        static Material Mat(string name,Color color)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader) shader=Shader.Find("Standard");
            var material=new Material(shader){name=name,color=color};
            if(material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness",.42f);
            return material;
        }
        static Material GlowMat(string name,Color color)
        {
            var material=Mat(name,color);
            if(material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color*1.65f);
            }
            return material;
        }
        static void CreateMenuPortal()
        {
            // Une sortie de secours en volume remplace les bandes décoratives répétées.
            float x=3.15f,z=8.72f;
            var portal=GlowMat("Contour lumineux sortie",new Color(.12f,.94f,.61f));
            var amber=GlowMat("Balise orange",new Color(1,.36f,.08f));
            var dark=Mat("Porte sortie anthracite",new Color(.035f,.085f,.105f));
            Box("Porte de la sortie",new Vector3(x,2.05f,z+.1f),new Vector3(2.65f,4.1f,.28f),dark);
            Box("Montant gauche sortie",new Vector3(x-1.55f,2.1f,z),new Vector3(.18f,4.35f,.22f),portal,false);
            Box("Montant droit sortie",new Vector3(x+1.55f,2.1f,z),new Vector3(.18f,4.35f,.22f),portal,false);
            Box("Traverse supérieure sortie",new Vector3(x,4.2f,z),new Vector3(3.28f,.18f,.22f),portal,false);
            Box("Seuil lumineux",new Vector3(x,.035f,z-.42f),new Vector3(3.15f,.035f,1.5f),portal,false);
            Sign("EXIT A  /  ZONE SÛRE",new Vector3(x,4.63f,z-.08f),2.9f,.42f,Green);
            for(int i=0;i<3;i++)
            {
                float distance=1.1f+i*1.15f;
                float width=1.35f+i*.42f;
                Box("Repère de trajectoire "+(i+1),new Vector3(x,.02f,z-distance),new Vector3(width,.025f,.12f),portal,false);
            }
            var beacon=Child("Balise d'évacuation",environment); beacon.transform.position=new Vector3(x+1.95f,3.65f,z);
            var lens=GameObject.CreatePrimitive(PrimitiveType.Sphere); lens.name="Lentille de balise"; lens.transform.SetParent(beacon.transform,false); lens.transform.localScale=new Vector3(.22f,.22f,.12f);
            lens.GetComponent<Renderer>().sharedMaterial=amber; Object.DestroyImmediate(lens.GetComponent<Collider>());
            var point=beacon.AddComponent<Light>(); point.type=LightType.Point; point.color=new Color(1,.27f,.08f); point.intensity=1.8f; point.range=5;
        }
        static GameObject Box(string name,Vector3 position,Vector3 size,Material material, bool collider=true)
        {
            var item=GameObject.CreatePrimitive(PrimitiveType.Cube); item.name=name;
            item.transform.SetParent(environment,false); item.transform.position=position; item.transform.localScale=size;
            item.GetComponent<Renderer>().sharedMaterial=material;
            if(!collider) Object.DestroyImmediate(item.GetComponent<Collider>());
            return item;
        }
        static TMP_Text Sign(string text,Vector3 position,float width=3,float height=.6f,Color? color=null,float yaw=0)
        {
            var obj=Child("Signal - "+text,environment); obj.transform.position=position; obj.transform.rotation=Quaternion.Euler(0,yaw,0);
            var label=obj.AddComponent<TextMeshPro>(); label.text=text; label.fontSize=3;
            label.alignment=TextAlignmentOptions.Center; label.color=color??Color.white;
            label.rectTransform.sizeDelta=new Vector2(width,height); label.textWrappingMode=TextWrappingModes.Normal;
            label.font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            return label;
        }
        static PlayerRig CreatePlayer(Transform root,Vector3 position)
        {
            var obj=Child("XR Origin - PC ou VR",root); obj.layer=2; obj.transform.position=position;
            var body=obj.AddComponent<CharacterController>(); body.radius=.25f; body.height=1.8f;
            body.center=new Vector3(0,.9f,0); body.stepOffset=.25f; body.slopeLimit=45; body.skinWidth=.025f;
            var offset=Child("Camera Offset",obj.transform);
            var cam=Child("Main Camera",offset.transform); cam.tag="MainCamera";
            cam.transform.localPosition=new Vector3(0,1.65f,0);
            var camera=cam.AddComponent<Camera>(); camera.nearClipPlane=.05f; camera.farClipPlane=120;
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.25f,.38f,.48f);
            cam.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>().enabled=false;
            cam.AddComponent<AudioListener>();
            var origin=obj.AddComponent<XROrigin>(); origin.Camera=camera; origin.CameraFloorOffsetObject=offset;
            origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset=1.65f;
            var rig=obj.AddComponent<PlayerRig>(); rig.headCamera=camera; rig.cameraOffset=offset.transform; rig.body=body;
            rig.enableOpenXRInEditor=true;
            rig.desktop=obj.AddComponent<DesktopTestController>(); rig.desktop.rig=rig; rig.desktop.enabled=false;
            rig.locomotion=obj.AddComponent<VRLocomotion>(); rig.locomotion.rig=rig; rig.locomotion.enabled=false;
            rig.hands=new GameObject[2];
            for(int i=0;i<2;i++)
            {
                var hand=Child(i==0?"Left Controller":"Right Controller",offset.transform); hand.layer=2;
                var rayObj=Child("XR Ray Interactor",hand.transform); rayObj.layer=2;
                var ray=rayObj.AddComponent<XRRayInteractor>(); ray.maxRaycastDistance=4; ray.enableUIInteraction=true;
                ray.raycastTriggerInteraction=QueryTriggerInteraction.Ignore;
                var line=rayObj.AddComponent<LineRenderer>();
                line.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Rayon VR",color=Green};
                line.startWidth=line.endWidth=.008f;
                rayObj.AddComponent<XRInteractorLineVisual>();
                var handVisual=GameObject.CreatePrimitive(PrimitiveType.Sphere); handVisual.name="Repère main";
                handVisual.layer=2; handVisual.transform.SetParent(hand.transform,false); handVisual.transform.localScale=Vector3.one*.07f;
                Object.DestroyImmediate(handVisual.GetComponent<Collider>()); handVisual.GetComponent<Renderer>().sharedMaterial=green;
                var direct=Child("XR Direct Interactor",hand.transform); direct.layer=2;
                var sphere=direct.AddComponent<SphereCollider>(); sphere.radius=.12f; sphere.isTrigger=true;
                var rb=direct.AddComponent<Rigidbody>(); rb.isKinematic=true; rb.useGravity=false;
                direct.AddComponent<XRDirectInteractor>();
                rig.hands[i]=hand; hand.SetActive(false);
            }
            return rig;
        }
        static DoorInteraction Door(string id,Vector3 position,bool danger,bool required,float yaw=0)
        {
            var root=Child(id,environment); root.transform.position=position; root.transform.rotation=Quaternion.Euler(0,yaw,0);
            var hinge=Child("Charnière",root.transform); hinge.transform.localPosition=new Vector3(-1,0,0);
            var panel=Box("Battant",Vector3.zero,new Vector3(2,2.4f,.12f),danger?red:wood);
            panel.transform.SetParent(hinge.transform,false); panel.transform.localPosition=new Vector3(1,1.2f,0);
            panel.name=id;
            panel.AddComponent<XRSimpleInteractable>();
            var door=panel.AddComponent<DoorInteraction>(); door.label=id; door.prompt="Ouvrir / refermer la porte";
            door.hinge=hinge.transform; door.required=required; door.dangerous=danger;
            foreach(float side in new[]{-1f,1f})
            {
                var check=Box("Vérification "+side,Vector3.zero,new Vector3(.38f,.28f,.08f),orange);
                check.transform.SetParent(root.transform,false); check.transform.localPosition=new Vector3(1.35f,1.25f,side*.2f);
                check.AddComponent<XRSimpleInteractable>();
                var action=check.AddComponent<DoorCheck>(); action.door=door; action.prompt="Vérifier la porte";
                var label=Sign("VÉRIFIER",root.transform.TransformPoint(new Vector3(1.35f,1.65f,side*.22f)),1,.3f,Orange,yaw+(side>0?180:0));
            }
            return door;
        }
        static T Trigger<T>(string name,Vector3 position,Vector3 size) where T:Component
        {
            var item=Child(name,environment); item.transform.position=position;
            var collider=item.AddComponent<BoxCollider>(); collider.size=size; collider.isTrigger=true;
            return item.AddComponent<T>();
        }
        static void CreateBuilding(GameManager game)
        {
            // Niveau +3 m : salle de départ, couloir, bureaux et branche interdite.
            Box("Sol départ",new Vector3(0,2.85f,0),new Vector3(8,.3f,8),floor);
            foreach(float x in new[]{-2.55f,2.55f})
                Box("Mur sud",new Vector3(x,4.6f,-4),new Vector3(3.1f,3.2f,.2f),wall);
            Box("Linteau accueil",new Vector3(0,5.85f,-4),new Vector3(2,.7f,.2f),wall);
            Box("Sol sas d'accueil",new Vector3(0,2.85f,-6),new Vector3(4,.3f,4),floor);
            Box("Fond sas",new Vector3(0,4.6f,-8),new Vector3(4,3.2f,.2f),wall);
            foreach(float x in new[]{-2f,2f})
                Box("Cloison sas",new Vector3(x,4.6f,-6),new Vector3(.2f,3.2f,4),wall);
            Trigger<ScenarioEntry>("Entrée salle - démarrage alarme",new Vector3(0,4.5f,-3),new Vector3(3,3,1));
            foreach(float x in new[]{-4f,4f}) Box("Mur départ",new Vector3(x,4.6f,0),new Vector3(.2f,3.2f,8),wall);
            foreach(float x in new[]{-2.55f,2.55f}) Box("Cloison entrée",new Vector3(x,4.6f,4),new Vector3(3.1f,3.2f,.2f),wall);
            Box("Linteau départ",new Vector3(0,5.85f,4),new Vector3(2,.7f,.2f),wall);
            Box("Couloir",new Vector3(0,2.85f,11),new Vector3(4,.3f,14),floor);
            Box("Plafond départ",new Vector3(0,6.3f,0),new Vector3(8,.2f,8),wall);
            Box("Plafond couloir",new Vector3(0,6.3f,11),new Vector3(4,.2f,14),wall);
            Box("Mur couloir ouest",new Vector3(-2,4.6f,11),new Vector3(.2f,3.2f,14),wall);
            Box("Mur couloir est sud",new Vector3(2,4.6f,7),new Vector3(.2f,3.2f,6),wall);
            Box("Mur couloir est nord",new Vector3(2,4.6f,15),new Vector3(.2f,3.2f,6),wall);
            Box("Linteau branche",new Vector3(2,5.85f,11),new Vector3(.2f,.7f,2),wall);
            Box("Bureau latéral",new Vector3(5.5f,2.85f,11),new Vector3(7,.3f,8),floor);
            Box("Mur bureau est",new Vector3(9,4.6f,11),new Vector3(.2f,3.2f,8),wall);
            Box("Mur bureau sud",new Vector3(5.5f,4.6f,7),new Vector3(7,3.2f,.2f),wall);
            Box("Mur bureau nord gauche",new Vector3(3.5f,4.6f,15),new Vector3(3,3.2f,.2f),wall);
            Box("Mur bureau nord droit",new Vector3(8,4.6f,15),new Vector3(2,3.2f,.2f),wall);
            var first=Door("Porte de départ",new Vector3(0,3,4),false,true);
            Box("Cloison bureau sud",new Vector3(4,4.6f,8.5f),new Vector3(.2f,3.2f,3),wall);
            Box("Cloison bureau nord",new Vector3(4,4.6f,13.5f),new Vector3(.2f,3.2f,3),wall);
            Box("Linteau bureau",new Vector3(4,5.85f,11),new Vector3(.2f,.7f,2),wall);
            var hot=Door("Porte dangereuse",new Vector3(4,3,11),true,false,90);
            var second=Door("Sortie secondaire",new Vector3(6,3,15),true,false);
            var exit=Door("Sortie de secours A",new Vector3(0,0,27),false,true);
            game.evacuation.doors=new[]{first,hot,second,exit};
            Sign("EXIT  /  SORTIE A",new Vector3(0,5.65f,3.8f),3,.5f,Green);
            Sign("SORTIE B  /  ACCÈS DANGEREUX",new Vector3(2.15f,5.5f,11),3,.6f,Orange,90);
            Sign("EXIT B",new Vector3(6,5.65f,14.8f),2,.5f,Green);
            Trigger<SafePath>("Branche interdite",new Vector3(3.1f,4.4f,11),new Vector3(1.6f,2.8f,2)).zoneType=PathZoneType.Forbidden;
            Box("Seuil zone interdite",new Vector3(2.3f,3.025f,11),new Vector3(.16f,.025f,1.9f),red,false);
            CreateVisibleFire(new Vector3(7.2f,3.02f,11.2f));
            // Ascenseur fermé : aucun mécanisme de transport n'est créé.
            Box("Cabine ascenseur",new Vector3(-1.82f,4.25f,10),new Vector3(.12f,2.5f,1.7f),trim);
            var button=Box("Bouton ascenseur",new Vector3(-1.7f,4.3f,8.7f),new Vector3(.12f,.35f,.35f),orange);
            button.AddComponent<XRSimpleInteractable>(); button.AddComponent<ElevatorWarning>().prompt="Appeler l'ascenseur";
            Sign("ASCENSEUR\nINTERDIT EN CAS D'INCENDIE",new Vector3(-1.65f,5.4f,10),2,.8f,Orange,-90);
            // Fumée cantonnée au couloir ; hauteur mesurée depuis le sol du niveau.
            var smoke=Trigger<SmokeZone>("Zone fumée",new Vector3(0,3,14),new Vector3(3.8f,3,3));
            smoke.volume=smoke.GetComponent<BoxCollider>(); smoke.volume.center=new Vector3(0,1.5f,0);
            var particleObj=Child("Fumée Particle System",smoke.transform); particleObj.transform.localPosition=new Vector3(0,1.65f,0);
            var particles=particleObj.AddComponent<ParticleSystem>(); smoke.particles=particles;
            var main=particles.main; main.startLifetime=7; main.startSpeed=.08f; main.startSize=2.2f;
            main.startColor=new Color(.48f,.52f,.56f,.58f); main.maxParticles=180; main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var emission=particles.emission; emission.rateOverTime=30;
            var shape=particles.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(3.3f,.65f,2.7f);
            var material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="Fumée douce"};
            material.SetFloat("_Surface",1); material.SetFloat("_Blend",0); material.SetFloat("_SrcBlend",5); material.SetFloat("_DstBlend",10); material.SetFloat("_ZWrite",0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue=3000;
            material.mainTexture=Resources.Load<Texture2D>("Smoke");
            particleObj.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;
            var layouts=new[]
            {
                DebrisLayout("Variante parcours 1",new Vector3(-.9f,3.34f,9.2f)),
                DebrisLayout("Variante parcours 2",new Vector3(.9f,3.34f,11.4f)),
                DebrisLayout("Variante parcours 3",new Vector3(-.9f,3.34f,8.8f),new Vector3(.9f,3.34f,12.4f))
            };
            game.variation=game.gameObject.AddComponent<ScenarioVariation>();
            game.variation.layouts=layouts; game.variation.smoke=particles;
            // Quinze marches descendent de +3 m à l'extérieur, avec contremarches de 20 cm.
            for(int i=0;i<15;i++)
            {
                float top=3-(i+1)*.2f;
                Box("Marche "+(i+1),new Vector3(0,top-.1f,18+(i+.5f)*.5333333f),new Vector3(4,.2f,.54f),floor);
                Box("Nez de marche",new Vector3(0,top+.005f,18+i*.5333333f),new Vector3(3.8f,.015f,.045f),green,false);
            }
            foreach(float x in new[]{-2f,2f})
            {
                Box("Paroi escalier",new Vector3(x,2.8f,22.5f),new Vector3(.2f,7,9),wall);
                var rail=Box("Main courante",new Vector3(x*.88f,2.6f,22),new Vector3(.07f,.07f,8.55f),trim);
                rail.transform.rotation=Quaternion.Euler(20.56f,0,0);
            }
            Box("Palier bas",new Vector3(0,-.15f,26.5f),new Vector3(4,.3f,1),floor);
            foreach(float x in new[]{-1.55f,1.55f}) Box("Encadrement sortie",new Vector3(x,1.6f,27),new Vector3(1.1f,3.2f,.2f),wall);
            Box("Linteau sortie",new Vector3(0,2.8f,27),new Vector3(2,.8f,.2f),wall);
            Sign("EXIT  /  SORTIE DE SECOURS A",new Vector3(0,2.75f,26.8f),3,.4f,Green);
            Trigger<SafePath>("Passage escalier",new Vector3(0,3.5f,18),new Vector3(3.8f,3,1)).zoneType=PathZoneType.Stairs;
            Trigger<SafePath>("Sortie franchie",new Vector3(0,1.3f,28.4f),new Vector3(4,2.6f,1)).zoneType=PathZoneType.Exit;
            Box("Parvis extérieur",new Vector3(0,-.2f,38),new Vector3(30,.4f,24),Mat("Parvis",new Color(.38f,.43f,.40f)));
            Box("Chemin extérieur",new Vector3(0,.015f,33),new Vector3(3,.025f,12),floor);
            Box("Point de rassemblement au sol",new Vector3(0,.04f,39),new Vector3(5,.06f,5),green,false);
            Box("Panneau rassemblement",new Vector3(0,2,42),new Vector3(5,1.6f,.15f),green);
            Sign("POINT DE RASSEMBLEMENT\nZONE SÉCURISÉE",new Vector3(0,2,41.9f),4.8f,1.4f);
            Trigger<AssemblyPoint>("Arrivée rassemblement",new Vector3(0,1.5f,39),new Vector3(5,3,5));
            // Signalisation répétée, éclairages et mobilier léger sans modèles externes.
            foreach(float z in new[]{6f,10f,16f})
            {
                Box("Bande guidage",new Vector3(0,3.02f,z),new Vector3(.14f,.02f,1.2f),green,false);
                Sign("EXIT A",new Vector3(0,5.65f,z),2,.5f,Green);
                var lightObj=Child("Éclairage urgence",environment); lightObj.transform.position=new Vector3(0,5.8f,z);
                var light=lightObj.AddComponent<Light>(); light.type=LightType.Point; light.range=7; light.intensity=1.7f; light.color=new Color(.7f,1,.8f);
                Box("Bloc lumineux",lightObj.transform.position,new Vector3(.8f,.08f,.25f),green,false);
            }
            Decor(new Vector3(-2.5f,3,-1)); Decor(new Vector3(6,3,9));
            foreach(float x in new[]{-3.85f,3.85f}) Box("Fenêtre",new Vector3(x,4.8f,-1),new Vector3(.04f,1.3f,2),glass,false);
            Box("Extincteur décoratif",new Vector3(1.65f,4,6),new Vector3(.25f,.65f,.25f),red);
            Sign("DÉCORATION",new Vector3(1.65f,4.6f,5.8f),1,.3f);
            var guidance=game.gameObject.AddComponent<GuidanceSystem>();
            var positions=new[]{new Vector3(0,3,5),new Vector3(0,3,16),new Vector3(0,0,26),new Vector3(0,0,29),new Vector3(0,0,39)};
            guidance.waypoints=new Transform[positions.Length];
            for(int i=0;i<positions.Length;i++) { guidance.waypoints[i]=Child("Balise "+i,environment).transform; guidance.waypoints[i].position=positions[i]; }
            guidance.arrow=GroundArrow(new Vector3(0,3.04f,7));
            GroundArrow(new Vector3(0,3.04f,10));
            GroundArrow(new Vector3(0,.05f,32));
            GroundArrow(new Vector3(0,.05f,35));
        }

        static void CreateVisibleFire(Vector3 basePosition)
        {
            var ember=GlowMat("Flamme rouge",new Color(1f,.12f,.025f));
            var flame=GlowMat("Flamme orange",new Color(1f,.34f,.035f));
            var core=GlowMat("Cœur jaune du feu",new Color(1f,.72f,.12f));
            FlameShape("Flamme rouge principale",basePosition+new Vector3(0,.65f,0),new Vector3(.62f,1.45f,.52f),ember,-8f);
            FlameShape("Flamme orange",basePosition+new Vector3(-.34f,.43f,.18f),new Vector3(.38f,1.02f,.38f),flame,13f);
            FlameShape("Flamme orange secondaire",basePosition+new Vector3(.35f,.4f,-.12f),new Vector3(.36f,.92f,.34f),flame,-16f);
            FlameShape("Cœur lumineux du feu",basePosition+new Vector3(0,.3f,-.22f),new Vector3(.22f,.62f,.22f),core,2f);
            var lightObject=Child("Lueur du foyer",environment); lightObject.transform.position=basePosition+new Vector3(0,.8f,0);
            var light=lightObject.AddComponent<Light>(); light.type=LightType.Point; light.color=new Color(1f,.22f,.045f); light.intensity=3f; light.range=7f;
        }

        static void CreateGrabSocketPractice(Transform root)
        {
            // Petite station optionnelle dans le sas avant l'exercice : saisie de
            // la radio avec Grip, puis dépôt magnétique dans le socket XRI.
            var panel=Box("Panneau atelier Grab et Socket",new Vector3(-1.86f,4.12f,-5.85f),new Vector3(.12f,1.3f,2.1f),trim,false);
            panel.transform.rotation=Quaternion.Euler(0,90,0);
            Box("Bord lumineux atelier",new Vector3(-1.77f,4.12f,-5.85f),new Vector3(.04f,1.24f,2.02f),GlowMat("Contour atelier VR",new Color(.12f,.65f,.92f)),false).transform.rotation=Quaternion.Euler(0,90,0);
            Sign("ATELIER VR\nVR : poignée Grip / PC : E\nSaisir puis poser sur le socle",new Vector3(-1.70f,4.65f,-5.85f),1.75f,.9f,new Color(.82f,.92f,1f),90);

            var radio=Box("Radio sécurité à saisir",new Vector3(-1.30f,3.78f,-6.35f),new Vector3(.16f,.42f,.28f),Mat("Boîtier radio sécurité",new Color(.07f,.13f,.19f)));
            radio.transform.rotation=Quaternion.Euler(0,90,0);
            var body=radio.AddComponent<Rigidbody>(); body.isKinematic=true; body.useGravity=false; body.interpolation=RigidbodyInterpolation.Interpolate;
            var grab=radio.AddComponent<XRGrabInteractable>(); grab.throwOnDetach=false;
            var screen=AttachedBox("Écran radio",radio.transform,new Vector3(.088f,.20f,.014f),new Vector3(.018f,.13f,.09f),GlowMat("Écran radio allumé",new Color(.08f,.78f,.62f)));
            AttachedBox("Haut-parleur radio",radio.transform,new Vector3(.088f,-.045f,.014f),new Vector3(.018f,.08f,.12f),Mat("Grille haut-parleur",new Color(.3f,.38f,.43f)));
            AttachedBox("Bouton radio orange",radio.transform,new Vector3(.092f,-.16f,.07f),new Vector3(.03f,.06f,.045f),orange);
            var antenna=GameObject.CreatePrimitive(PrimitiveType.Cylinder); antenna.name="Antenne radio"; antenna.transform.SetParent(radio.transform,false);
            antenna.transform.localPosition=new Vector3(0,.245f,-.08f); antenna.transform.localScale=new Vector3(.018f,.11f,.018f);
            antenna.GetComponent<Renderer>().sharedMaterial=trim; Object.DestroyImmediate(antenna.GetComponent<Collider>());

            var socketBase=Box("Socle magnétique radio",new Vector3(-1.52f,3.43f,-5.35f),new Vector3(.38f,.12f,.52f),GlowMat("Socle socket lumineux",new Color(.08f,.68f,.47f)),false);
            socketBase.transform.rotation=Quaternion.Euler(0,90,0);
            var socketObject=Child("Socket - support radio",root); socketObject.transform.position=new Vector3(-1.30f,3.76f,-5.35f);
            var socketCollider=socketObject.AddComponent<BoxCollider>(); socketCollider.isTrigger=true; socketCollider.size=new Vector3(.34f,.48f,.36f);
            var socketBody=socketObject.AddComponent<Rigidbody>(); socketBody.isKinematic=true; socketBody.useGravity=false;
            var socket=socketObject.AddComponent<XRSocketInteractor>();
            var attach=Child("Point d'accroche socket",socketObject.transform); attach.transform.localPosition=new Vector3(0,0,0);
            attach.transform.localRotation=Quaternion.Euler(0,90,0); socket.attachTransform=attach.transform;
            socket.interactableHoverScale=1.04f;
            socket.showInteractableHoverMeshes=true;
            socket.hoverSocketSnapping=true;

            var indicator=GameObject.CreatePrimitive(PrimitiveType.Sphere); indicator.name="Témoin radio clipsée";
            indicator.transform.SetParent(socketObject.transform,false); indicator.transform.localPosition=new Vector3(0,.31f,0); indicator.transform.localScale=Vector3.one*.07f;
            var indicatorRenderer=indicator.GetComponent<Renderer>(); var idle=Mat("Témoin socket attente",new Color(.95f,.55f,.08f));
            var docked=GlowMat("Témoin socket verrouillé",new Color(.08f,.9f,.48f)); indicatorRenderer.sharedMaterial=idle;
            Object.DestroyImmediate(indicator.GetComponent<Collider>());
            var status=Sign("1  SAISIR LA RADIO\nVR : maintenez Grip / PC : E",new Vector3(-1.70f,3.75f,-5.85f),1.75f,.65f,new Color(.82f,.92f,1f),90);
            var trainer=socketObject.AddComponent<GrabSocketTrainer>();
            trainer.item=grab; trainer.socket=socket; trainer.statusLight=indicatorRenderer; trainer.statusText=status;
        }

        static GameObject AttachedBox(string name,Transform parent,Vector3 localPosition,Vector3 localScale,Material material)
        {
            var visual=GameObject.CreatePrimitive(PrimitiveType.Cube); visual.name=name; visual.transform.SetParent(parent,false);
            visual.transform.localPosition=localPosition; visual.transform.localScale=localScale;
            visual.GetComponent<Renderer>().sharedMaterial=material;
            var collider=visual.GetComponent<Collider>(); if(collider) Object.DestroyImmediate(collider);
            return visual;
        }

        static void FlameShape(string name,Vector3 position,Vector3 size,Material material,float tilt)
        {
            var shape=GameObject.CreatePrimitive(PrimitiveType.Sphere); shape.name=name;
            shape.transform.SetParent(environment,false); shape.transform.position=position; shape.transform.localScale=size;
            shape.transform.rotation=Quaternion.Euler(0,0,tilt);
            shape.GetComponent<Renderer>().sharedMaterial=material;
            var collider=shape.GetComponent<Collider>(); if(collider) Object.DestroyImmediate(collider);
        }
        static Transform GroundArrow(Vector3 position)
        {
            // Géométrie simple : aucune dépendance à un glyphe de flèche absent de la police TMP.
            var arrow=Child("Flèche directionnelle",environment).transform; arrow.position=position;
            var shaft=Box("Tige flèche",Vector3.zero,new Vector3(.1f,.025f,1),green,false);
            shaft.transform.SetParent(arrow,false); shaft.transform.localPosition=new Vector3(0,0,-.05f);
            for(int side=-1;side<=1;side+=2)
            {
                var tip=Box("Pointe flèche",Vector3.zero,new Vector3(.1f,.025f,.6f),green,false);
                tip.transform.SetParent(arrow,false); tip.transform.localPosition=new Vector3(side*.2f,0,.25f);
                tip.transform.localRotation=Quaternion.Euler(0,-side*45,0);
            }
            return arrow;
        }
        static GameObject DebrisLayout(string name,params Vector3[] positions)
        {
            var layout=Child(name,environment);
            foreach(var position in positions)
            {
                var debris=Box("Débris de bureau",position,new Vector3(.8f,.68f,.85f),wood);
                debris.transform.SetParent(layout.transform,true);
                var marker=Box("Marquage de débris",position+new Vector3(0,.35f,0),new Vector3(.55f,.035f,.58f),orange,false);
                marker.transform.SetParent(layout.transform,true);
            }
            layout.SetActive(false);
            return layout;
        }
        static void Decor(Vector3 p)
        {
            Box("Bureau",p+new Vector3(0,.75f,0),new Vector3(1.5f,.1f,.75f),wood);
            foreach(float x in new[]{-.6f,.6f}) Box("Pied bureau",p+new Vector3(x,.35f,0),new Vector3(.08f,.7f,.6f),trim);
            Box("Écran",p+new Vector3(0,1.15f,.12f),new Vector3(.7f,.45f,.07f),trim);
            Box("Chaise",p+new Vector3(0,.45f,-.8f),new Vector3(.55f,.1f,.55f),trim);
            Box("Dossier",p+new Vector3(0,.8f,-1.05f),new Vector3(.55f,.6f,.1f),trim);
            Box("Pot",p+new Vector3(1,.2f,1),new Vector3(.35f,.4f,.35f),wood);
            Box("Plante stylisée",p+new Vector3(1,.7f,1),new Vector3(.55f,.7f,.55f),green,false);
        }
    }
}
