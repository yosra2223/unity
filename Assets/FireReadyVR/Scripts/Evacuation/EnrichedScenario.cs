using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace FireReadyVR.Evacuation
{
    // Runtime enrichment works with both existing saved scenes and the scene generator.
    public class EnrichedScenario : MonoBehaviour
    {
        public bool PlanRead { get; private set; }
        public bool FireReported { get; private set; }
        public bool SmokeReported { get; private set; }
        public bool ColleagueGuided { get; private set; }
        public bool AssemblyChosen { get; private set; }
        public int CompletedObjectives => (PlanRead ? 1 : 0) + (FireReported ? 1 : 0) + (SmokeReported ? 1 : 0) + (ColleagueGuided ? 1 : 0) + (AssemblyChosen ? 1 : 0);
        public int DecisionMistakes => mistakes.Count;
        readonly HashSet<SafetyDecisionKind> mistakes = new HashSet<SafetyDecisionKind>();
        readonly List<Material> materials = new List<Material>();
        readonly Dictionary<Light, Color> lightColors = new Dictionary<Light, Color>();
        readonly Dictionary<Light, float> lightIntensities = new Dictionary<Light, float>();
        GameManager game;
        Transform stations;
        TMP_FontAsset font;
        TMP_Text checklist, radioText;
        GameObject checklistPanel, radioPanel;
        AudioSource radio;
        Light emergencyLight;
        Renderer emergencyLamp;
        bool smokeMessage, outsideMessage;
        float radioUntil;
        Material dark, green, amber, red;
        Material emergencyMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        static void Attach(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "FireReadyVR_Gameplay") return;
            var manager = FindAnyObjectByType<GameManager>();
            if (manager && !manager.GetComponent<EnrichedScenario>()) manager.gameObject.AddComponent<EnrichedScenario>();
        }

        void Start()
        {
            game = GetComponent<GameManager>();
            font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            dark = Material("Panneau sécurité", new Color(.025f, .065f, .09f));
            green = Material("Choix sécurité", new Color(.04f, .35f, .25f));
            amber = Material("Signalement", new Color(.55f, .23f, .035f));
            red = Material("Mauvais choix", new Color(.35f, .075f, .055f));
            stations = new GameObject("Objectifs complémentaires").transform;
            stations.SetParent(transform, false);
            CreatePlan();
            var phone = Board("Téléphone du poste de sécurité", new Vector3(2.6f, 4.5f, 1.4f), "POSTE DE SÉCURITÉ", "Quel message transmettre ?\nExercice simulé : aucun appel réel.");
            Choice(phone, .05f, "Feu à l'étage. Évacuation par EXIT A.", SafetyDecisionKind.ReportFire, green);
            Choice(phone, -.45f, "Je prends l'ascenseur.", SafetyDecisionKind.UseElevator, red);
            Choice(phone, -.95f, "Je retourne chercher mon sac.", SafetyDecisionKind.ReturnForBag, red);
            CreateSmokeReportStation();
            var outside = Board("Responsable au point extérieur", new Vector3(1.15f, 1.5f, 33), "RESPONSABLE DE ZONE", "Vous êtes dehors. Quelle est la suite ?");
            Choice(outside, -.05f, "Rejoindre le rassemblement et se signaler.", SafetyDecisionKind.ChooseAssembly, green);
            Choice(outside, -.65f, "Retourner dans le bâtiment.", SafetyDecisionKind.ReenterBuilding, red);
            CreateColleague();
            CreateEmergencyBeacon();
            radio = gameObject.AddComponent<AudioSource>();
            radio.playOnAwake = false; radio.spatialBlend = 0; radio.volume = .16f;
            CreateHUD();
            RefreshChecklist();
        }

        void CreateSmokeReportStation()
        {
            var station = new GameObject("Poste de signalement de fumée").transform;
            station.SetParent(stations, false);
            station.position = new Vector3(1.68f, 4.2f, 7.45f);
            station.rotation = Quaternion.Euler(0, -90, 0);
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "Boîtier mural du poste"; plate.transform.SetParent(station, false);
            plate.transform.localScale = new Vector3(1.12f, .88f, .1f);
            plate.GetComponent<Renderer>().sharedMaterial = dark;
            var plateCollider = plate.GetComponent<Collider>(); if (plateCollider) Destroy(plateCollider);
            Label(station, "SIGNALER LA FUMÉE", new Vector3(0, .31f, .065f), new Vector2(1.02f, .2f), new Color(1,.72f,.25f));
            DecisionButton(station, "Transmettre au poste", "FUMÉE SIGNALÉE", new Vector3(0, .04f, .09f), SafetyDecisionKind.ReportSmoke, green);
            DecisionButton(station, "Continuer sans signaler", "IGNORER L'ALERTE", new Vector3(0, -.27f, .09f), SafetyDecisionKind.IgnoreSmoke, red);
        }

        void DecisionButton(Transform parent, string promptText, string label, Vector3 position, SafetyDecisionKind decision, Material material)
        {
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = "Action - " + decision; button.transform.SetParent(parent, false);
            button.transform.localPosition = position; button.transform.localScale = new Vector3(.96f, .24f, .08f);
            button.GetComponent<Renderer>().sharedMaterial = material;
            button.AddComponent<XRSimpleInteractable>();
            var action = button.AddComponent<SafetyDecision>();
            action.scenario = this; action.decision = decision; action.prompt = promptText;
            Label(button.transform, label, new Vector3(0, 0, .045f), new Vector2(.83f, .16f), Color.white);
        }

        void CreateColleague()
        {
            var colleague = new GameObject("Collègue paniqué - dialogue interactif");
            colleague.transform.SetParent(stations, false);
            colleague.transform.position = new Vector3(-1.18f, 3.02f, 7.15f);
            colleague.transform.rotation = Quaternion.Euler(0, 180, 0);
            var body = colleague.AddComponent<BoxCollider>();
            body.center = new Vector3(0, .92f, 0);
            body.size = new Vector3(.82f, 1.9f, .72f);
            var interactable = colleague.AddComponent<XRSimpleInteractable>();
            interactable.colliders.Add(body);
            var dialogue = colleague.AddComponent<ColleagueDialogue>();
            dialogue.scenario = this;
            dialogue.prompt = "Collègue : le chemin vers la sortie ?";

            AvatarPart(colleague.transform, PrimitiveType.Capsule, "Veste du collègue", new Vector3(0,.96f,0), new Vector3(.58f,1.08f,.38f), new Color(.12f,.38f,.58f));
            AvatarPart(colleague.transform, PrimitiveType.Sphere, "Tête", new Vector3(0,1.72f,0), new Vector3(.38f,.4f,.36f), new Color(.72f,.49f,.34f));
            AvatarPart(colleague.transform, PrimitiveType.Capsule, "Jambe gauche", new Vector3(-.16f,.34f,0), new Vector3(.2f,.68f,.22f), new Color(.12f,.17f,.24f));
            AvatarPart(colleague.transform, PrimitiveType.Capsule, "Jambe droite", new Vector3(.16f,.34f,0), new Vector3(.2f,.68f,.22f), new Color(.12f,.17f,.24f));
            var armLeft = AvatarPart(colleague.transform, PrimitiveType.Capsule, "Bras gauche", new Vector3(-.39f,1.04f,.02f), new Vector3(.17f,.65f,.18f), new Color(.72f,.49f,.34f));
            armLeft.transform.localRotation = Quaternion.Euler(0,0,-18);
            var armRight = AvatarPart(colleague.transform, PrimitiveType.Capsule, "Bras droit", new Vector3(.39f,1.04f,.02f), new Vector3(.17f,.65f,.18f), new Color(.72f,.49f,.34f));
            armRight.transform.localRotation = Quaternion.Euler(0,0,18);
            Label(colleague.transform, "J'AI BESOIN D'AIDE", new Vector3(0,2.18f,0), new Vector2(1.9f,.3f), new Color(1,.78f,.42f));
        }

        void CreateEmergencyBeacon()
        {
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lamp.name = "Gyrophare d'alerte dynamique";
            lamp.transform.SetParent(stations, false);
            lamp.transform.position = new Vector3(-1.55f,5.82f,11f);
            lamp.transform.localScale = new Vector3(.35f,.18f,.3f);
            emergencyLamp = lamp.GetComponent<Renderer>();
            emergencyMaterial = Material("Lumière du gyrophare", new Color(.28f,.035f,.025f));
            emergencyLamp.sharedMaterial = emergencyMaterial;
            var lampCollider = lamp.GetComponent<Collider>();
            if (lampCollider) Destroy(lampCollider);
            emergencyLight = lamp.AddComponent<Light>();
            emergencyLight.type = LightType.Point;
            emergencyLight.color = new Color(1,.12f,.06f);
            emergencyLight.range = 5.5f;
            emergencyLight.intensity = 0;
        }

        GameObject AvatarPart(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name; part.transform.SetParent(parent, false);
            part.transform.localPosition = position; part.transform.localScale = scale;
            var collider = part.GetComponent<Collider>();
            if (collider) Destroy(collider);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = name + " - matériau", color = color };
            materials.Add(material); part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        Material Material(string label, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = label, color = color };
            materials.Add(material);
            return material;
        }

        GameObject Box(string label, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label; box.transform.SetParent(parent, false);
            box.transform.localPosition = position; box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        void Label(Transform parent, string text, Vector3 position, Vector2 size, Color color)
        {
            var label = new GameObject(text).AddComponent<TextMeshPro>();
            label.transform.SetParent(parent, false); label.transform.localPosition = position;
            label.font = font; label.text = text; label.color = color;
            label.fontSize = 2.2f; label.enableAutoSizing = true; label.fontSizeMin = 1; label.fontSizeMax = 2.2f;
            label.alignment = TextAlignmentOptions.Center; label.rectTransform.sizeDelta = size;
        }

        Transform Board(string name, Vector3 position, string title, string question)
        {
            var board = new GameObject(name).transform;
            board.SetParent(stations, false); board.position = position;
            Box("Support", board, Vector3.zero, new Vector3(1.75f, 2.35f, .12f), dark);
            Box("Pied", board, new Vector3(0, -.9f, .12f), new Vector3(.12f, 1.2f, .12f), dark);
            Label(board, title, new Vector3(0, .89f, -.075f), new Vector2(1.6f, .34f), new Color(1, .72f, .25f));
            Label(board, question, new Vector3(0, .48f, -.075f), new Vector2(1.6f, .42f), Color.white);
            return board;
        }

        void Choice(Transform board, float y, string text, SafetyDecisionKind kind, Material color)
        {
            var button = Box("Décision - " + kind, board, new Vector3(0, y, -.13f), new Vector3(1.58f, .4f, .08f), color);
            button.AddComponent<XRSimpleInteractable>();
            var choice = button.AddComponent<SafetyDecision>();
            choice.scenario = this; choice.decision = kind; choice.prompt = text;
            Label(board, text, new Vector3(0, y, -.18f), new Vector2(1.46f, .32f), Color.white);
        }

        void CreatePlan()
        {
            var plan = Board("Plan d'évacuation consultable", new Vector3(-2.6f, 4.5f, -1.4f), "PLAN D'ÉVACUATION", "VOUS ÊTES ICI : SALLE DE DÉPART");
            Label(plan, "SALLE  /  EXIT A\nCOULOIR  /  FUMÉE\nESCALIER  /  SORTIE A\nPOINT DE RASSEMBLEMENT", new Vector3(0, -.05f, -.08f), new Vector2(1.55f, .7f), new Color(.35f, 1, .7f));
            Choice(plan, -.84f, "Consulter le parcours sécurisé", SafetyDecisionKind.ReadPlan, green);
        }

        TMP_Text HUDText(string name, Vector2 position, Vector2 size, int fontSize, out GameObject panel)
        {
            panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(game.hud.canvas.transform, false);
            var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var background = panel.GetComponent<Image>(); background.color = new Color(.015f, .04f, .06f, .94f); background.raycastTarget = false;
            var label = new GameObject("Texte", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(panel.transform, false);
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(12, 8); label.rectTransform.offsetMax = new Vector2(-12, -8);
            label.font = font; label.fontSize = fontSize; label.color = Color.white; label.raycastTarget = false;
            panel.SetActive(false);
            return label;
        }

        void CreateHUD()
        {
            checklist = HUDText("Objectifs complémentaires", new Vector2(-355, 30), new Vector2(270, 172), 15, out checklistPanel);
            radioText = HUDText("Messages du poste de sécurité", new Vector2(0, 165), new Vector2(660, 82), 20, out radioPanel);
            radioText.alignment = TextAlignmentOptions.Center;
        }

        void RefreshChecklist()
        {
            if (!checklist) return;
            checklist.text = "<color=#F6B74C>OBJECTIFS EN PLUS  " + CompletedObjectives + "/5</color>\n" +
                (PlanRead ? "[OK] " : "[  ] ") + "Plan : salle, à gauche\n" +
                (FireReported ? "[OK] " : "[  ] ") + "Alerte : salle, à droite\n" +
                (SmokeReported ? "[OK] " : "[  ] ") + "Signaler la fumée\n" +
                (ColleagueGuided ? "[OK] " : "[  ] ") + "Rassurer le collègue\n" +
                (AssemblyChosen ? "[OK] " : "[  ] ") + "Décision : dehors";
        }

        void Message(string text, bool warning = false)
        {
            if (radioText) radioText.text = "<color=#F6B74C>POSTE DE SÉCURITÉ</color>\n" + text;
            radioUntil = Time.time + 7;
            var clip = Resources.Load<AudioClip>(warning ? "Warning" : "Confirm");
            if (clip && radio) radio.PlayOneShot(clip);
            game.Feedback(text, warning);
        }

        public void Decide(SafetyDecisionKind decision)
        {
            if (!game || !game.Active) return;
            switch (decision)
            {
                case SafetyDecisionKind.ReadPlan:
                    PlanRead = true;
                    Message("Parcours repéré : EXIT A, couloir, escalier, sortie et rassemblement. Évitez la branche dangereuse.");
                    break;
                case SafetyDecisionKind.ReportFire:
                    FireReported = true;
                    Message("Message reçu : feu à l'étage, évacuation par EXIT A. Poursuivez vers la sortie balisée.");
                    break;
                case SafetyDecisionKind.ReportSmoke:
                    SmokeReported = true;
                    mistakes.Remove(SafetyDecisionKind.IgnoreSmoke);
                    game.score.Correct("smoke:reported");
                    Message("Poste de sécurité : fumée signalée. Le couloir EXIT A est confirmé comme itinéraire à suivre.");
                    break;
                case SafetyDecisionKind.IgnoreSmoke:
                    if (SmokeReported) { Message("Le poste a déjà reçu votre signalement. Continuez vers EXIT A."); break; }
                    mistakes.Add(decision);
                    Message("Alerte non transmise. Signalez la fumée au poste puis poursuivez l'évacuation.", true);
                    break;
                case SafetyDecisionKind.ChooseAssembly:
                    if (!game.evacuation.passedExit) { Message("Cette décision se prend après avoir franchi la sortie.", true); return; }
                    AssemblyChosen = true;
                    Message("Bonne décision : poursuivez jusqu'à la zone verte et signalez-vous au responsable.");
                    break;
                case SafetyDecisionKind.UseElevator:
                    mistakes.Add(decision); Message("Choix à revoir : utilisez l'escalier balisé, pas l'ascenseur.", true); break;
                case SafetyDecisionKind.ReturnForBag:
                    mistakes.Add(decision); Message("Choix à revoir : laissez vos affaires et poursuivez l'évacuation.", true); break;
                case SafetyDecisionKind.ReenterBuilding:
                    mistakes.Add(decision); Message("Choix à revoir : restez dehors et rejoignez le rassemblement.", true); break;
            }
            RefreshChecklist();
        }

        void Update()
        {
            if (!game || !game.player) return;
            if (checklistPanel) checklistPanel.SetActive(game.CanMove);
            if (radioPanel) radioPanel.SetActive(game.CanMove && Time.time < radioUntil);
            if (!game.Active) return;
            float z = game.player.transform.position.z;
            bool inIncidentZone = z > 7 && z < 18;
            if (emergencyLight)
            {
                float pulse = .5f + .5f * Mathf.Sin(Time.time * 6.5f);
                emergencyLight.intensity = game.Active && inIncidentZone ? 1.2f + pulse * 2.2f : 0;
                if (emergencyLamp)
                {
                    var color = Color.Lerp(new Color(.28f,.035f,.025f), new Color(1,.12f,.05f), pulse);
                    emergencyMaterial.color = game.Active && inIncidentZone ? color : new Color(.28f,.035f,.025f);
                }
            }
            if (!smokeMessage && z > 8 && z < 18)
            {
                smokeMessage = true;
                foreach (var light in FindObjectsByType<Light>())
                {
                    if (light.type != LightType.Point || light.transform.position.z < 7 || light.transform.position.z > 18) continue;
                    lightColors[light] = light.color; lightIntensities[light] = light.intensity;
                    light.color = new Color(1, .7f, .3f); light.intensity *= .65f;
                }
                Message("Éclairage partiellement réduit dans le couloir. Repérez EXIT A et baissez-vous AVANT la fumée.", true);
            }
            if (!outsideMessage && game.evacuation.passedExit)
            {
                outsideMessage = true;
                Message("Vous êtes dehors. Consultez le panneau du responsable puis rejoignez le rassemblement.");
            }
        }

        public void GuideColleague()
        {
            if (!game || !game.Active) return;
            if (ColleagueGuided) { Message("Merci. Je reste avec le groupe et je suis EXIT A."); return; }
            ColleagueGuided = true;
            game.score.Correct("colleague:guided");
            Message("Collègue : merci, je vous suis. Réponse correcte : EXIT A, puis le point de rassemblement.");
            RefreshChecklist();
        }

        public void ResetSession()
        {
            PlanRead = FireReported = SmokeReported = ColleagueGuided = AssemblyChosen = smokeMessage = outsideMessage = false;
            mistakes.Clear(); radioUntil = 0;
            RestoreLights(); RefreshChecklist();
        }

        public void ApplyResult(ModuleResult result)
        {
            result.completedAdditionalObjectives = CompletedObjectives;
            result.totalAdditionalObjectives = 5;
            result.additionalObjectives = new List<string>
            {
                "Plan consulté : " + (PlanRead ? "oui" : "non"),
                "Alerte correctement transmise : " + (FireReported ? "oui" : "non"),
                "Fumée signalée au poste : " + (SmokeReported ? "oui" : "non"),
                "Collègue rassuré et orienté vers EXIT A : " + (ColleagueGuided ? "oui" : "non"),
                "Choix du rassemblement : " + (AssemblyChosen ? "oui" : "non")
            };
            result.additionalDecisionErrors = new List<string>();
            foreach (var mistake in mistakes) result.additionalDecisionErrors.Add(mistake.ToString());
        }

        void RestoreLights()
        {
            foreach (var pair in lightColors) if (pair.Key) { pair.Key.color = pair.Value; pair.Key.intensity = lightIntensities[pair.Key]; }
            lightColors.Clear(); lightIntensities.Clear();
        }

        void OnDestroy()
        {
            RestoreLights();
            foreach (var material in materials) if (material) Destroy(material);
            if (checklistPanel) Destroy(checklistPanel);
            if (radioPanel) Destroy(radioPanel);
        }
    }
}
