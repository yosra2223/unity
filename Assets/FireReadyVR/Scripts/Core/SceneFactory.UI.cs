using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using TMPro;
namespace FireReadyVR.Evacuation
{
    public static partial class SceneFactory
    {
        static Sprite roundedSprite;
        static Sprite ringSprite;
        static Sprite menuAccentSprite;
        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>(); rect.sizeDelta=size; rect.anchoredPosition=position; return rect;
        }
        static Canvas Canvas(Transform root,PlayerRig player)
        {
            var rect=Rect("Interface World Space",root,Vector2.zero,new Vector2(1000,700));
            var canvas=rect.gameObject.AddComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace; canvas.worldCamera=player.headCamera;
            // Une taille plus compacte évite que le menu et le HUD soient coupés
            // dans la vue étroite de la Game View et dans les casques VR.
            rect.localScale=Vector3.one*.0022f; rect.position=player.Head.position+player.Head.forward*2.2f; rect.rotation=Quaternion.LookRotation(player.Head.forward,Vector3.up);
            rect.gameObject.AddComponent<GraphicRaycaster>(); rect.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            return canvas;
        }
        static GameObject Panel(string name,Transform parent,Vector2 position,Vector2 size,Color color)
        {
            var rect=Rect(name,parent,position,size); var image=rect.gameObject.AddComponent<Image>();
            image.sprite=RoundedSprite(); image.type=Image.Type.Sliced; image.color=color; return rect.gameObject;
        }
        static void GlassStyle(GameObject panel,Color accent)
        {
            if(!panel) return;
            var rect=panel.GetComponent<RectTransform>();
            var image=panel.GetComponent<Image>();
            if(image)
            {
                image.color=new Color(.018f,.045f,.085f,Mathf.Max(image.color.a,.88f));
                image.sprite=RoundedSprite(); image.type=Image.Type.Sliced;
            }
            var outline=panel.GetComponent<Outline>()??panel.AddComponent<Outline>();
            outline.effectColor=new Color(accent.r,accent.g,accent.b,.78f); outline.effectDistance=new Vector2(2,-2);
            var shadow=panel.GetComponent<Shadow>()??panel.AddComponent<Shadow>();
            shadow.effectColor=new Color(.01f,.035f,.065f,.82f); shadow.effectDistance=new Vector2(0,-7); shadow.useGraphicAlpha=true;
            var depth=Panel("Relief vitré",panel.transform,new Vector2(7,-9),rect.sizeDelta+new Vector2(5,5),new Color(.02f,.12f,.19f,.56f));
            depth.GetComponent<Image>().raycastTarget=false;
            depth.transform.SetAsFirstSibling();
            var rail=Panel("Lueur de bord",panel.transform,new Vector2(0,rect.sizeDelta.y*.5f-5),new Vector2(Mathf.Max(40,rect.sizeDelta.x-14),3),new Color(accent.r,accent.g,accent.b,.95f));
            rail.GetComponent<Image>().raycastTarget=false;
            rail.transform.SetAsFirstSibling();
        }
        static Sprite RoundedSprite()
        {
            if(roundedSprite) return roundedSprite;
            const int size=64; var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="FireReady rounded UI"};
            texture.filterMode=FilterMode.Bilinear; var pixels=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float dx=Mathf.Max(0,Mathf.Abs(x-31.5f)-21.5f),dy=Mathf.Max(0,Mathf.Abs(y-31.5f)-21.5f);
                float distance=Mathf.Sqrt(dx*dx+dy*dy); byte alpha=(byte)Mathf.RoundToInt(Mathf.Clamp01(1.5f-distance)*255);
                pixels[y*size+x]=new Color32(255,255,255,alpha);
            }
            texture.SetPixels32(pixels); texture.Apply();
            roundedSprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(23,23,23,23));
            return roundedSprite;
        }
        static Sprite RingSprite()
        {
            if(ringSprite) return ringSprite;
            const int size=128; const float outer=61f,inner=50f; var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="FireReady score ring"};
            texture.filterMode=FilterMode.Bilinear; var pixels=new Color32[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float dx=x-63.5f,dy=y-63.5f,d=Mathf.Sqrt(dx*dx+dy*dy); byte alpha=(byte)(d>=inner && d<=outer?255:0);
                pixels[y*size+x]=new Color32(255,255,255,alpha);
            }
            texture.SetPixels32(pixels); texture.Apply();
            ringSprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100); return ringSprite;
        }
        static TMP_Text Text(string value,Transform parent,Vector2 pos,Vector2 size,float fontSize=24)
        {
            var rect=Rect("Texte",parent,pos,size); var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            label.text=value; label.fontSize=fontSize; label.color=Color.white; label.alignment=TextAlignmentOptions.MidlineLeft;
            label.fontStyle=fontSize>=30?FontStyles.Bold:FontStyles.Normal;
            label.raycastTarget=false; label.textWrappingMode=TextWrappingModes.Normal; return label;
        }
        static Button Button(string text,Transform parent,Vector2 position,UnityAction action,Color color)
        {
            var panel=Panel(text,parent,position,new Vector2(245,60),color);
            var button=panel.AddComponent<Button>(); button.targetGraphic=panel.GetComponent<Image>();
            button.transition=Selectable.Transition.ColorTint;
            button.colors=new ColorBlock{normalColor=color,highlightedColor=Color.Lerp(color,Color.white,.16f),pressedColor=Color.Lerp(color,Color.black,.18f),selectedColor=color,disabledColor=new Color(.24f,.28f,.32f,.65f),colorMultiplier=1,fadeDuration=.12f};
            var outline=panel.AddComponent<Outline>(); outline.effectColor=new Color(.75f,.88f,1,.22f); outline.effectDistance=new Vector2(1.5f,-1.5f);
            // Les actions du générateur sont recâblées après chargement par UIActions.
            Text(text,panel.transform,Vector2.zero,new Vector2(220,55),22).alignment=TextAlignmentOptions.Center;
            if(Application.isPlaying && action!=null) button.onClick.AddListener(action);
            return button;
        }
        static Button MenuLink(string text,Transform parent,Vector2 position,Vector2 size,UICommand command)
        {
            var label=Text(text,parent,position,size,13); label.alignment=TextAlignmentOptions.Center;
            label.color=new Color(.72f,.82f,.9f); label.raycastTarget=true;
            var button=label.gameObject.AddComponent<Button>(); button.targetGraphic=label;
            button.transition=Selectable.Transition.ColorTint;
            button.colors=new ColorBlock{normalColor=Color.white,highlightedColor=new Color(1,.58f,.2f),pressedColor=new Color(.6f,.8f,.9f),selectedColor=Color.white,disabledColor=new Color(.5f,.5f,.5f),colorMultiplier=1,fadeDuration=.1f};
            Wire(button,command); return button;
        }
        static void Wire(Button button,UICommand command)
        { var component=button.gameObject.AddComponent<UIActions>(); component.command=command; }
        static void CreateMenu(Transform root,PlayerRig player)
        {
            var canvas=Canvas(root,player);
            var panelObject=Panel("Menu principal translucide",canvas.transform,Vector2.zero,new Vector2(960,640),new Color(.018f,.045f,.075f,.74f));
            GlassStyle(panelObject,new Color(.12f,.86f,.94f));
            var panel=panelObject.transform;
            var outline=panel.gameObject.AddComponent<Outline>(); outline.effectColor=new Color(.42f,.78f,.83f,.3f); outline.effectDistance=new Vector2(1,-1);
            Panel("Liseré supérieur",panel,new Vector2(0,313),new Vector2(960,4),new Color(.15f,.82f,.59f,.92f));
            Panel("Accent",panel,new Vector2(-466,0),new Vector2(3,640),new Color(.15f,.82f,.59f));
            var accentTexture=Resources.Load<Texture2D>("MenuFireAccent");
            if(accentTexture)
            {
                if(!menuAccentSprite) menuAccentSprite=Sprite.Create(accentTexture,new Rect(0,0,accentTexture.width,accentTexture.height),new Vector2(.5f,.5f),100);
                var art=Rect("Illustration casque VR",panel,new Vector2(-408,-112),new Vector2(145,356));
                var artImage=art.gameObject.AddComponent<Image>(); artImage.sprite=menuAccentSprite; artImage.preserveAspect=true; artImage.raycastTarget=false; art.SetAsFirstSibling();
            }
            Panel("Logo FireReady",panel,new Vector2(-385,264),new Vector2(48,48),new Color(.84f,.12f,.14f));
            Text("FR",panel,new Vector2(-385,264),new Vector2(46,46),23).alignment=TextAlignmentOptions.Center;
            Text("FireReady <color=#e52a32>VR</color>",panel,new Vector2(-176,266),new Vector2(365,48),32);
            Text("SIMULATION IMMERSIVE  •  SÉCURITÉ INCENDIE",panel,new Vector2(-176,224),new Vector2(405,34),13).color=new Color(.78f,.84f,.9f);
            var missionBadge=Panel("Badge de mission",panel,new Vector2(-170,163),new Vector2(350,50),new Color(.12f,.28f,.34f));
            Text("EXERCICE D'ÉVACUATION",missionBadge.transform,Vector2.zero,new Vector2(330,46),19).alignment=TextAlignmentOptions.Center;
            Text("Une alerte. Des choix. Une sortie sûre.",panel,new Vector2(-170,119),new Vector2(400,32),15).color=new Color(.86f,.9f,.96f);

            var mission=Panel("Panneau briefing en verre",panel,new Vector2(258,0),new Vector2(398,548),new Color(.025f,.065f,.095f,.78f));
            GlassStyle(mission,new Color(.12f,.86f,.94f));
            var missionOutline=mission.AddComponent<Outline>(); missionOutline.effectColor=new Color(.36f,.78f,.78f,.48f); missionOutline.effectDistance=new Vector2(1,-1);
            Text("BRIEFING DE MISSION",mission.transform,new Vector2(0,239),new Vector2(350,38),21).alignment=TextAlignmentOptions.Center;
            Text("ALERTE INCENDIE  •  EXERCICE",mission.transform,new Vector2(0,207),new Vector2(340,26),12).alignment=TextAlignmentOptions.Center;
            Panel("Séparateur briefing",mission.transform,new Vector2(0,184),new Vector2(340,2),new Color(.6f,.7f,.8f,.4f));
            Text("VOTRE OBJECTIF",mission.transform,new Vector2(-135,150),new Vector2(260,28),14).color=Orange;
            Text("Évacuez sans prendre de risques.",mission.transform,new Vector2(0,116),new Vector2(340,40),23).fontStyle=FontStyles.Bold;
            Text("Suivez les repères jusqu'au point de rassemblement.",mission.transform,new Vector2(0,76),new Vector2(338,44),15).color=new Color(.78f,.84f,.9f);
            string[] steps={"Contrôlez la porte avant ouverture.","Prenez l'escalier, jamais l'ascenseur.","Dans la fumée, baissez-vous.","Suivez les sorties de secours.","Fermez les portes et rejoignez le point."};
            for(int i=0;i<steps.Length;i++)
            {
                float y=24-i*48;
                var number=Panel("Étape "+(i+1),mission.transform,new Vector2(-153,y),new Vector2(30,30),i==0?Orange:new Color(.10f,.22f,.29f));
                Text((i+1).ToString("00"),number.transform,Vector2.zero,new Vector2(28,28),11).alignment=TextAlignmentOptions.Center;
                Text(steps[i],mission.transform,new Vector2(12,y),new Vector2(290,34),15);
                if(i<steps.Length-1) Panel("Séparateur étape",mission.transform,new Vector2(16,y-24),new Vector2(300,1),new Color(.55f,.68f,.8f,.16f));
            }
            Text("SCORE SELON VOS BONNES DÉCISIONS",mission.transform,new Vector2(0,-226),new Vector2(340,24),12).color=new Color(1,.76f,.22f);

            var startButton=Button("LANCER L'EXERCICE  ›",panel,new Vector2(-170,28),null,new Color(.92f,.32f,.035f));
            startButton.GetComponent<RectTransform>().sizeDelta=new Vector2(330,72);
            startButton.GetComponentInChildren<TMP_Text>().fontSize=23;
            Wire(startButton,UICommand.Details);
            // Navigation en liens légers : un seul bouton dominant, sans pile de cartes identiques.
            MenuLink("PARCOURS",panel,new Vector2(-338,-68),new Vector2(108,34),UICommand.Modules);
            MenuLink("CONSIGNES",panel,new Vector2(-218,-68),new Vector2(108,34),UICommand.Instructions);
            MenuLink("SCORES",panel,new Vector2(-98,-68),new Vector2(88,34),UICommand.Results);
            MenuLink("OPTIONS",panel,new Vector2(10,-68),new Vector2(88,34),UICommand.Settings);
            MenuLink("QUITTER",panel,new Vector2(124,-68),new Vector2(88,34),UICommand.Quit);

            var modules=Panel("Carte de formation immersive",canvas.transform,Vector2.zero,new Vector2(960,640),new Color(.018f,.045f,.075f,.9f));
            GlassStyle(modules,new Color(.12f,.86f,.94f));
            Text("PARCOURS DE FORMATION",modules.transform,new Vector2(-250,260),new Vector2(470,58),34);
            Text("Un itinéraire pédagogique en cinq expériences",modules.transform,new Vector2(-215,218),new Vector2(540,32),16).color=new Color(.7f,.82f,.9f);
            Panel("Ligne de progression des expériences",modules.transform,new Vector2(0,112),new Vector2(650,3),new Color(.22f,.43f,.48f));
            string[] moduleNames={"EXTINCTEURS","ALERTE","EXTINCTION","ÉVACUATION","SAUVETAGE"};
            for(int i=0;i<moduleNames.Length;i++)
            {
                float x=-325+i*162.5f; bool available=i==3;
                var node=Panel("Étape de formation "+(i+1),modules.transform,new Vector2(x,112),new Vector2(56,56),available?new Color(.95f,.31f,.055f):new Color(.07f,.17f,.23f));
                var rim=node.AddComponent<Outline>(); rim.effectColor=available?new Color(1,.54f,.16f,.9f):new Color(.42f,.62f,.7f,.34f); rim.effectDistance=new Vector2(2,-2);
                Text((i+1).ToString("00"),node.transform,Vector2.zero,new Vector2(52,52),18).alignment=TextAlignmentOptions.Center;
                Text(moduleNames[i],modules.transform,new Vector2(x,63),new Vector2(145,28),12).alignment=TextAlignmentOptions.Center;
                Text(available?"À JOUER":"APERÇU",modules.transform,new Vector2(x,40),new Vector2(120,22),10).alignment=TextAlignmentOptions.Center;
                if(available)
                {
                    var select=node.AddComponent<Button>(); select.targetGraphic=node.GetComponent<Image>(); select.transition=Selectable.Transition.ColorTint;
                    Wire(select,UICommand.Details);
                }
            }
            var featured=Panel("Expérience sélectionnée",modules.transform,new Vector2(0,-107),new Vector2(850,180),new Color(.035f,.1f,.14f,.9f));
            GlassStyle(featured,new Color(.18f,.88f,.68f));
            Panel("Accent expérience active",featured.transform,new Vector2(-410,0),new Vector2(5,180),new Color(.15f,.82f,.59f));
            Text("EXPÉRIENCE ACTIVE",featured.transform,new Vector2(-285,58),new Vector2(280,26),12).color=new Color(.32f,.91f,.68f);
            Text("ÉVACUATION",featured.transform,new Vector2(-240,15),new Vector2(370,52),31).fontStyle=FontStyles.Bold;
            Text("Portes sûres · fumée · escalier · rassemblement",featured.transform,new Vector2(-190,-35),new Vector2(480,30),15).color=new Color(.76f,.85f,.9f);
            var choose=Button("VOIR LA MISSION  ›",featured.transform,new Vector2(300,0),null,new Color(.92f,.32f,.035f));
            choose.GetComponent<RectTransform>().sizeDelta=new Vector2(245,58); choose.GetComponentInChildren<TMP_Text>().fontSize=16; Wire(choose,UICommand.Details);
            Wire(Button("RETOUR",modules.transform,new Vector2(-370,-270),null,new Color(.08f,.22f,.33f)),UICommand.Back);
            Text("Cette version est consacrée à l'exercice d'évacuation.",modules.transform,new Vector2(120,-270),new Vector2(550,30),13).color=new Color(.67f,.77f,.83f);

            var details=Panel("Briefing mission évacuation",canvas.transform,Vector2.zero,new Vector2(900,600),new Color(.018f,.045f,.075f,.93f));
            GlassStyle(details,new Color(.12f,.86f,.94f));
            Text("MISSION  /  SORTIR EN SÉCURITÉ",details.transform,new Vector2(-130,232),new Vector2(650,55),31);
            Text("EXERCICE INTERACTIF · BÂTIMENT DE BUREAUX",details.transform,new Vector2(-100,190),new Vector2(590,26),12).color=new Color(.3f,.9f,.68f);
            var objectivePlate=Panel("Objectif principal",details.transform,new Vector2(0,116),new Vector2(790,92),new Color(.045f,.105f,.14f,.94f));
            Text("OBJECTIF",objectivePlate.transform,new Vector2(-320,18),new Vector2(160,26),13).color=Orange;
            Text("Évacuez le bâtiment sans vous exposer au danger.",objectivePlate.transform,new Vector2(35,0),new Vector2(560,48),21).fontStyle=FontStyles.Bold;
            Text("VOTRE ITINÉRAIRE",details.transform,new Vector2(-300,32),new Vector2(300,28),12).color=new Color(.65f,.79f,.87f);
            string[] route={"PORTE","FUMÉE","ESCALIER","SORTIE","POINT"};
            Panel("Ligne de l'itinéraire",details.transform,new Vector2(0,-14),new Vector2(650,2),new Color(.22f,.43f,.48f));
            for(int i=0;i<route.Length;i++)
            {
                float x=-325+i*162.5f;
                var marker=Panel("Repère itinéraire "+route[i],details.transform,new Vector2(x,-14),new Vector2(20,20),i==0?Orange:new Color(.15f,.45f,.4f));
                Text((i+1).ToString(),marker.transform,Vector2.zero,new Vector2(18,18),10).alignment=TextAlignmentOptions.Center;
                Text(route[i],details.transform,new Vector2(x,-39),new Vector2(130,20),10).alignment=TextAlignmentOptions.Center;
            }
            Text("5–8 MIN",details.transform,new Vector2(-260,-105),new Vector2(175,36),16).color=new Color(.8f,.88f,.92f);
            Text("SCORE SUR 100",details.transform,new Vector2(-40,-105),new Vector2(220,36),16).color=new Color(1,.75f,.24f);
            Wire(Button("RETOUR",details.transform,new Vector2(-175,-225),null,new Color(.08f,.22f,.33f)),UICommand.BackModules);
            var missionStart=Button("COMMENCER  ▶",details.transform,new Vector2(195,-225),null,new Color(.92f,.32f,.035f));
            missionStart.GetComponent<RectTransform>().sizeDelta=new Vector2(300,62); Wire(missionStart,UICommand.LoadModule);

            var instructions=Panel("Briefing visuel de sécurité",canvas.transform,Vector2.zero,new Vector2(900,600),new Color(.018f,.045f,.075f,.93f));
            GlassStyle(instructions,new Color(.12f,.86f,.94f));
            Text("BRIEFING DE SÉCURITÉ",instructions.transform,new Vector2(-110,238),new Vector2(650,58),34);
            Text("À l'entrée dans la salle, l'alarme et le chronomètre démarrent.",instructions.transform,new Vector2(-50,196),new Vector2(770,32),16).color=new Color(.7f,.82f,.9f);
            string[] rules={"Suivez les repères et le parcours sécurisé.","Touchez chaque porte : si elle est chaude, ne l'ouvrez pas.","N'utilisez jamais l'ascenseur pendant un incendie.","Dans la fumée, accroupissez-vous avant d'avancer.","Refermez les portes derrière vous sans les verrouiller.","Suivez les sorties de secours jusqu'au point de rassemblement."};
            for(int i=0;i<rules.Length;i++)
            {
                float y=137-i*48;
                var marker=Panel("Repère sécurité "+(i+1),instructions.transform,new Vector2(-345,y),new Vector2(28,28),i==2?new Color(.72f,.13f,.08f):new Color(.08f,.45f,.33f));
                Text((i+1).ToString(),marker.transform,Vector2.zero,new Vector2(26,26),11).alignment=TextAlignmentOptions.Center;
                Text(rules[i],instructions.transform,new Vector2(30,y),new Vector2(700,36),16);
            }
            Wire(Button("RETOUR AU MENU",instructions.transform,new Vector2(-175,-230),null,new Color(.08f,.22f,.33f)),UICommand.Back);
            Wire(Button("COMPRIS",instructions.transform,new Vector2(175,-230),null,new Color(.08f,.5f,.25f)),UICommand.Back);

            var results=Panel("Écran mes résultats",canvas.transform,Vector2.zero,new Vector2(900,600),new Color(.025f,.052f,.09f,.99f));
            GlassStyle(results,new Color(1,.52f,.14f));
            Text("MES RÉSULTATS",results.transform,new Vector2(0,245),new Vector2(760,70),38).alignment=TextAlignmentOptions.Center;
            var resultsText=Text("",results.transform,new Vector2(0,15),new Vector2(720,390),23);
            Wire(Button("RETOUR AU MENU",results.transform,new Vector2(0,-245),null,new Color(.08f,.29f,.55f)),UICommand.Back);
            var settings=Panel("Écran paramètres",canvas.transform,Vector2.zero,new Vector2(900,600),new Color(.025f,.052f,.09f,.99f));
            GlassStyle(settings,new Color(.12f,.86f,.94f));
            Text("RÉGLAGES AUDIO",settings.transform,new Vector2(-90,225),new Vector2(650,60),34);
            Text("Ajuste le niveau des alarmes et des retours sonores.",settings.transform,new Vector2(0,177),new Vector2(720,34),16).color=new Color(.7f,.82f,.9f);
            Text("VOLUME",settings.transform,new Vector2(-260,74),new Vector2(190,32),14).color=new Color(.32f,.91f,.68f);
            var sliderRoot=Rect("Réglage du volume",settings.transform,new Vector2(0,74),new Vector2(440,38));
            var sliderTrack=sliderRoot.gameObject.AddComponent<Image>(); sliderTrack.color=new Color(.12f,.2f,.28f); sliderTrack.sprite=RoundedSprite(); sliderTrack.type=Image.Type.Sliced;
            var fill=Rect("Remplissage volume",sliderRoot,new Vector2(-220,0),new Vector2(0,22)); fill.anchorMin=new Vector2(0,.2f); fill.anchorMax=new Vector2(0,.8f); fill.pivot=new Vector2(0,.5f);
            var fillImage=fill.gameObject.AddComponent<Image>(); fillImage.color=new Color(.08f,.78f,.55f); fillImage.sprite=RoundedSprite(); fillImage.type=Image.Type.Sliced;
            var handle=Rect("Poignée volume",sliderRoot,new Vector2(0,0),new Vector2(30,44)); var handleImage=handle.gameObject.AddComponent<Image>(); handleImage.color=new Color(.88f,.97f,1); handleImage.sprite=RoundedSprite(); handleImage.type=Image.Type.Sliced;
            var volume=sliderRoot.gameObject.AddComponent<Slider>(); volume.minValue=0; volume.maxValue=1; volume.value=1; volume.fillRect=fill; volume.handleRect=handle; volume.targetGraphic=handle.GetComponent<Image>();
            var volumeValue=Text("100 %",settings.transform,new Vector2(300,74),new Vector2(100,40),19); volumeValue.alignment=TextAlignmentOptions.Center; volumeValue.color=new Color(1,.76f,.22f);
            Wire(Button("RETOUR AU MENU",settings.transform,new Vector2(0,-245),null,new Color(.08f,.29f,.55f)),UICommand.Back);

            var menu=canvas.gameObject.AddComponent<MenuController>(); menu.homePanel=panel.gameObject; menu.modulesPanel=modules; menu.detailsPanel=details; menu.instructionsPanel=instructions; menu.resultsPanel=results; menu.settingsPanel=settings; menu.resultsText=resultsText; menu.volumeSlider=volume; menu.volumeValueText=volumeValue;
            modules.SetActive(false); details.SetActive(false); instructions.SetActive(false); results.SetActive(false); settings.SetActive(false);
        }
        static HUDController CreateHUD(Transform root,PlayerRig player)
        {
            var canvas=Canvas(root,player); var hud=canvas.gameObject.AddComponent<HUDController>(); hud.canvas=canvas;
            hud.instructionPanel=Panel("Instructions",canvas.transform,Vector2.zero,new Vector2(960,640),Navy);
            GlassStyle(hud.instructionPanel,new Color(.12f,.86f,.94f));
            hud.title=Text("BRIEFING DE SÉCURITÉ",hud.instructionPanel.transform,new Vector2(-90,235),new Vector2(720,70),36);
            Text("L'exercice commence à l'entrée dans la salle.",hud.instructionPanel.transform,new Vector2(-15,190),new Vector2(800,32),16).color=new Color(.65f,.82f,.89f);
            hud.details=Text("01   Contrôlez la porte avant de l'ouvrir.\n\n" +
                "02   Refermez les portes derrière vous, sans les verrouiller.\n\n" +
                "03   Dans la fumée, accroupissez-vous et avancez près du sol.\n\n" +
                "04   Prenez l'escalier : l'ascenseur est interdit.\n\n" +
                "05   Suivez la sortie de secours jusqu'au point de rassemblement.",hud.instructionPanel.transform,new Vector2(0,-8),new Vector2(830,350),20);
            Wire(Button("Débuter l'exercice",hud.instructionPanel.transform,new Vector2(-150,-250),null,Green),UICommand.Begin);
            hud.instructionFeedback=Text("",hud.instructionPanel.transform,new Vector2(0,-195),new Vector2(850,40),19);
            hud.instructionFeedback.color=Orange;
            Wire(Button("Retour au menu",hud.instructionPanel.transform,new Vector2(150,-250),null,new Color(.15f,.22f,.3f)),UICommand.Menu);
            var objective=Panel("Objectif dynamique",canvas.transform,new Vector2(0,274),new Vector2(700,48),new Color(.025f,.052f,.09f,.96f));
            var objectiveOutline=objective.AddComponent<Outline>(); objectiveOutline.effectColor=new Color(.65f,.72f,.82f,.55f); objectiveOutline.effectDistance=new Vector2(1,-1);
            hud.objectiveBanner=Text("PRÉPAREZ-VOUS À ÉVACUER",objective.transform,Vector2.zero,new Vector2(670,42),18); hud.objectiveBanner.alignment=TextAlignmentOptions.Center;
            hud.alarmBanner=Panel("Alerte alarme incendie",canvas.transform,new Vector2(-340,211),new Vector2(280,94),new Color(.72f,.08f,.10f,.96f));
            var alarmOutline=hud.alarmBanner.AddComponent<Outline>(); alarmOutline.effectColor=new Color(1,.42f,.28f,.65f); alarmOutline.effectDistance=new Vector2(2,-2);
            Text("ALARME INCENDIE",hud.alarmBanner.transform,new Vector2(0,18),new Vector2(255,34),20).alignment=TextAlignmentOptions.Center;
            Text("Évacuez immédiatement",hud.alarmBanner.transform,new Vector2(0,-17),new Vector2(255,34),16).alignment=TextAlignmentOptions.Center;
            hud.alarmBanner.SetActive(false);
            hud.runningPanel=Panel("HUD mission compact",canvas.transform,new Vector2(0,-238),new Vector2(920,190),new Color(.025f,.055f,.09f,.92f));
            GlassStyle(hud.runningPanel,new Color(.12f,.86f,.94f));
            var hudOutline=hud.runningPanel.AddComponent<Outline>(); hudOutline.effectColor=new Color(.34f,.67f,.75f,.25f); hudOutline.effectDistance=new Vector2(1,-1);
            hud.timer=Text("",hud.runningPanel.transform,new Vector2(-325,68),new Vector2(230,32),16);
            hud.timer.color=new Color(.72f,.84f,.92f);
            hud.scoreText=Text("SCORE  0 / 100",hud.runningPanel.transform,new Vector2(325,68),new Vector2(230,32),16);
            hud.scoreText.alignment=TextAlignmentOptions.Center; hud.scoreText.color=new Color(1,.78f,.2f);
            hud.stageText=Text("01  /  CONTRÔLER LA PORTE",hud.runningPanel.transform,new Vector2(0,66),new Vector2(470,36),21);
            hud.stageText.alignment=TextAlignmentOptions.Center; hud.stageText.color=Orange; hud.stageText.fontStyle=FontStyles.Bold;
            hud.feedback=hud.runningPanel.AddComponent<FeedbackUI>();
            hud.feedback.label=Text("",hud.runningPanel.transform,new Vector2(0,-8),new Vector2(850,38),16);
            hud.feedback.audioSource=canvas.gameObject.AddComponent<AudioSource>(); hud.feedback.audioSource.playOnAwake=false;
            hud.feedback.confirmation=Resources.Load<AudioClip>("Confirm"); hud.feedback.warning=Resources.Load<AudioClip>("Warning");
            var progressTrack=Panel("Progression — trajet sécurité",hud.runningPanel.transform,new Vector2(0,-57),new Vector2(790,8),new Color(.09f,.15f,.2f));
            hud.progressFill=Panel("Progression active",progressTrack.transform,Vector2.zero,new Vector2(790,8),new Color(.15f,.82f,.59f)).GetComponent<Image>();
            var progressRect=hud.progressFill.rectTransform; progressRect.anchorMin=new Vector2(0,.5f); progressRect.anchorMax=new Vector2(0,.5f); progressRect.pivot=new Vector2(0,.5f); progressRect.anchoredPosition=Vector2.zero; progressRect.sizeDelta=new Vector2(790,8);
            for(int i=1;i<5;i++) Panel("Repère étape "+i,progressTrack.transform,new Vector2(-395+i*158,0),new Vector2(2,14),new Color(.6f,.78f,.82f,.55f));
            hud.progressText=Text("PARCOURS SÉCURISÉ  ·  0 / 5 ÉTAPES",hud.runningPanel.transform,new Vector2(0,-79),new Vector2(830,22),11);
            hud.progressText.alignment=TextAlignmentOptions.Center; hud.progressText.color=new Color(.62f,.75f,.82f);
            hud.prompt=Text("",canvas.transform,new Vector2(0,-95),new Vector2(750,60),24); hud.prompt.alignment=TextAlignmentOptions.Center;
            hud.mode=Text("",canvas.transform,new Vector2(0,330),new Vector2(960,30),15); hud.mode.alignment=TextAlignmentOptions.Center; hud.mode.color=new Color(.84f,.9f,.96f);
            var overlay=Panel("Visibilité fumée",canvas.transform,Vector2.zero,new Vector2(1000,700),new Color(.25f,.27f,.29f,.60f));
            hud.smokeOverlay=overlay.GetComponent<Image>(); hud.smokeOverlay.raycastTarget=false; hud.smokeOverlay.enabled=false;
            // Le voile est placé derrière le HUD pour garder les consignes lisibles.
            overlay.transform.SetAsFirstSibling();
            hud.pausePanel=Panel("Pause — interface mission",canvas.transform,Vector2.zero,new Vector2(720,390),new Color(.018f,.045f,.075f,.96f));
            GlassStyle(hud.pausePanel,new Color(.12f,.86f,.94f));
            var pauseOutline=hud.pausePanel.AddComponent<Outline>(); pauseOutline.effectColor=new Color(.25f,.72f,.74f,.52f); pauseOutline.effectDistance=new Vector2(2,-2);
            Text("PAUSE",hud.pausePanel.transform,new Vector2(-20,118),new Vector2(520,60),38);
            Text("Ta progression est conservée pendant la pause.",hud.pausePanel.transform,new Vector2(0,63),new Vector2(580,34),16).color=new Color(.7f,.82f,.9f);
            Panel("Ligne pause",hud.pausePanel.transform,new Vector2(0,34),new Vector2(540,2),new Color(.3f,.64f,.7f,.5f));
            Wire(Button("REPRENDRE  ▶",hud.pausePanel.transform,new Vector2(-145,-38),null,Green),UICommand.Resume);
            Wire(Button("ABANDONNER",hud.pausePanel.transform,new Vector2(145,-38),null,new Color(.18f,.25f,.32f)),UICommand.Menu);
            hud.resultPanel=Panel("Rapport final — tableau de mission",canvas.transform,Vector2.zero,new Vector2(980,700),new Color(.018f,.045f,.075f,.98f));
            GlassStyle(hud.resultPanel,new Color(1,.52f,.14f));
            var resultOutline=hud.resultPanel.AddComponent<Outline>(); resultOutline.effectColor=new Color(.34f,.67f,.75f,.3f); resultOutline.effectDistance=new Vector2(2,-2);
            Text("MISSION TERMINÉE",hud.resultPanel.transform,new Vector2(105,292),new Vector2(620,54),34).color=new Color(.35f,.92f,.63f);
            Text("BILAN DE VOTRE ÉVACUATION",hud.resultPanel.transform,new Vector2(105,253),new Vector2(620,28),14).color=new Color(.7f,.82f,.9f);
            var ringBackRect=Rect("Anneau de score — fond",hud.resultPanel.transform,new Vector2(-365,238),new Vector2(144,144));
            var ringBack=ringBackRect.gameObject.AddComponent<Image>(); ringBack.sprite=RingSprite(); ringBack.color=new Color(.18f,.28f,.33f); ringBack.raycastTarget=false;
            var ringRect=Rect("Anneau de score — résultat",hud.resultPanel.transform,new Vector2(-365,238),new Vector2(144,144));
            hud.resultGauge=ringRect.gameObject.AddComponent<Image>(); hud.resultGauge.sprite=RingSprite(); hud.resultGauge.type=Image.Type.Filled; hud.resultGauge.fillMethod=Image.FillMethod.Radial360; hud.resultGauge.fillOrigin=(int)Image.Origin360.Top; hud.resultGauge.fillClockwise=true; hud.resultGauge.fillAmount=0; hud.resultGauge.color=Orange; hud.resultGauge.raycastTarget=false;
            hud.resultScoreText=Text("0",hud.resultPanel.transform,new Vector2(-365,244),new Vector2(115,58),34); hud.resultScoreText.alignment=TextAlignmentOptions.Center; hud.resultScoreText.fontStyle=FontStyles.Bold;
            Text("SCORE / 100",hud.resultPanel.transform,new Vector2(-365,207),new Vector2(118,25),11).alignment=TextAlignmentOptions.Center;
            // Rapport défilant pour ne jamais tronquer une longue liste d'erreurs.
            var scrollRoot=Rect("Détails du rapport",hud.resultPanel.transform,new Vector2(112,5),new Vector2(660,445));
            var viewport=Panel("Viewport du rapport",scrollRoot,Vector2.zero,new Vector2(660,445),new Color(.035f,.075f,.11f,.94f));
            viewport.AddComponent<RectMask2D>();
            var content=Rect("Contenu du rapport",viewport.transform,Vector2.zero,new Vector2(620,650));
            content.anchorMin=new Vector2(0,1); content.anchorMax=new Vector2(1,1); content.pivot=new Vector2(.5f,1); content.sizeDelta=new Vector2(-34,650);
            var result=content.gameObject.AddComponent<TextMeshProUGUI>(); result.font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            result.fontSize=18; result.alignment=TextAlignmentOptions.TopLeft; result.color=Color.white; result.raycastTarget=false;
            var fitter=content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=scrollRoot.gameObject.AddComponent<ScrollRect>(); scroll.viewport=viewport.GetComponent<RectTransform>(); scroll.content=content; scroll.horizontal=false;
            hud.resultText=result;
            hud.saveText=Text("",hud.resultPanel.transform,new Vector2(0,-225),new Vector2(900,65),16);
            Wire(Button("REJOUER",hud.resultPanel.transform,new Vector2(-150,-300),null,Green),UICommand.LoadModule);
            Wire(Button("MENU",hud.resultPanel.transform,new Vector2(150,-300),null,new Color(.15f,.22f,.3f)),UICommand.Menu);
            CreateMobileControls(root,player);
            return hud;
        }

        static RectTransform Anchored(string name,Transform parent,Vector2 min,Vector2 max,Vector2 pivot,Vector2 size,Vector2 offset)
        {
            var rect=Rect(name,parent,offset,size); rect.anchorMin=min; rect.anchorMax=max; rect.pivot=pivot; rect.anchoredPosition=offset; return rect;
        }

        static void CreateMobileControls(Transform root,PlayerRig player)
        {
            var canvasObject=new GameObject("Interface tactile téléphone",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root,false);
            var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=20;
            var scaler=canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;

            var group=Panel("Commandes tactiles",canvas.transform,Vector2.zero,new Vector2(1920,1080),new Color(0,0,0,0));
            group.GetComponent<Image>().raycastTarget=false;
            var lookRect=Anchored("Zone glisser pour regarder",group.transform,new Vector2(.47f,.12f),new Vector2(.99f,.96f),new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
            var lookImage=lookRect.gameObject.AddComponent<Image>(); lookImage.color=new Color(.1f,.2f,.3f,.012f); lookImage.raycastTarget=true;
            var look=lookRect.gameObject.AddComponent<MobileLookPad>();
            var hint=Anchored("Aide regard",group.transform,new Vector2(.55f,.82f),new Vector2(.94f,.94f),new Vector2(.5f,.5f),Vector2.zero,Vector2.zero);
            var hintText=hint.gameObject.AddComponent<TextMeshProUGUI>(); hintText.text="GLISSEZ À DROITE POUR REGARDER"; hintText.font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"); hintText.fontSize=22; hintText.color=new Color(1,1,1,.74f); hintText.alignment=TextAlignmentOptions.Center; hintText.raycastTarget=false;

            var stickRect=Anchored("Joystick déplacement",group.transform,new Vector2(0,0),new Vector2(0,0),new Vector2(0,0),new Vector2(205,205),new Vector2(48,48));
            var stickImage=stickRect.gameObject.AddComponent<Image>(); stickImage.color=new Color(.035f,.07f,.12f,.72f); stickImage.sprite=RoundedSprite(); stickImage.type=Image.Type.Sliced;
            var stickOutline=stickRect.gameObject.AddComponent<Outline>(); stickOutline.effectColor=new Color(.52f,.85f,.8f,.62f); stickOutline.effectDistance=new Vector2(2,-2);
            var stick=stickRect.gameObject.AddComponent<MobileJoystick>();
            var handleRect=Anchored("Joystick centre",stickRect,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(76,76),Vector2.zero);
            var handle=handleRect.gameObject.AddComponent<Image>(); handle.color=new Color(.2f,.82f,.62f,.88f); handle.raycastTarget=false; handle.sprite=RoundedSprite(); handle.type=Image.Type.Sliced; stick.handle=handleRect;

            Button MakeTouchButton(string label,Vector2 anchor,Vector2 pivot,Vector2 size,Vector2 offset,Color color)
            {
                var rect=Anchored("Touche - "+label,group.transform,anchor,anchor,pivot,size,offset);
                var image=rect.gameObject.AddComponent<Image>(); image.color=color; image.sprite=RoundedSprite(); image.type=Image.Type.Sliced;
                var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=image; button.transition=Selectable.Transition.ColorTint;
                button.colors=new ColorBlock{normalColor=color,highlightedColor=Color.Lerp(color,Color.white,.15f),pressedColor=Color.Lerp(color,Color.black,.2f),selectedColor=color,disabledColor=new Color(.2f,.24f,.28f,.5f),colorMultiplier=1,fadeDuration=.1f};
                var border=rect.gameObject.AddComponent<Outline>(); border.effectColor=new Color(1,1,1,.32f); border.effectDistance=new Vector2(2,-2);
                var text=Text(label,rect,new Vector2(0,0),size-new Vector2(16,10),20); text.alignment=TextAlignmentOptions.Center; text.fontStyle=FontStyles.Bold;
                return button;
            }

            var interact=MakeTouchButton("INTERAGIR",new Vector2(1,0),new Vector2(1,0),new Vector2(230,82),new Vector2(-44,48),Green);
            var crouch=MakeTouchButton("S’ACCROUPIR",new Vector2(1,0),new Vector2(1,0),new Vector2(230,68),new Vector2(-44,146),new Color(.12f,.22f,.3f,.94f));
            var pause=MakeTouchButton("PAUSE  Ⅱ",new Vector2(1,1),new Vector2(1,1),new Vector2(150,58),new Vector2(-44,-38),new Color(.12f,.22f,.3f,.9f));
            var mobile=canvasObject.AddComponent<MobileTouchControls>(); mobile.rig=player; mobile.controlsGroup=group; mobile.moveStick=stick; mobile.lookPad=look; mobile.interactButton=interact; mobile.crouchButton=crouch; mobile.pauseButton=pause;
            mobile.crouchLabel=crouch.GetComponentInChildren<TMP_Text>();
            player.desktop.mobile=mobile;
            group.SetActive(false);
        }
    }
}



