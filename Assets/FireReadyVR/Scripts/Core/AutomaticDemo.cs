using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FireReadyVR.Evacuation
{
    // Runtime installation also supports the scenes already saved in the project.
    public class AutomaticDemo : MonoBehaviour
    {
        static bool requested;
        GameManager game;
        bool running;
        bool desktopEnabled, locomotionEnabled;
        string caption = "";
        public float walkingSpeed = 1.8f;
        public float explanationSeconds = 2.5f;
        public bool IsRunning => running;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { requested = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            requested = Environment.GetCommandLineArgs().Contains("-fireReadyDemo");
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainMenu" && scene.name != "FireReadyVR_Gameplay") return;
            if (!FindAnyObjectByType<AutomaticDemo>()) new GameObject("Démonstration automatique").AddComponent<AutomaticDemo>();
        }

        IEnumerator Start()
        {
            yield return null;
            game = GameManager.Instance;
            if (!requested) yield break;
            if (!game) { SceneLoader.Module(); yield break; }
            // Wait for input / XR initialization before taking over the desktop rig.
            float deadline = Time.realtimeSinceStartup + 15;
            while (!game.player.actions && Time.realtimeSinceStartup < deadline) yield return null;
            requested = false;
            StartDemo();
        }

        public void StartDemo()
        {
            game = GameManager.Instance;
            if (!game) { requested = true; SceneLoader.Module(); return; }
            if (running || game.State != ScenarioState.Instructions) return;
            if (game.player.IsVR)
            {
                caption = "La démonstration automatique s'utilise sur écran PC, sans casque.";
                return;
            }
            running = true;
            desktopEnabled = game.player.desktop.enabled;
            locomotionEnabled = game.player.locomotion.enabled;
            game.player.desktop.enabled = false;
            game.player.locomotion.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            StartCoroutine(Demonstrate());
        }

        void Update()
        {
            if (!running || !game) return;
            // PlayerRig.Start can finish after the button was pressed.
            game.player.desktop.enabled = false;
            game.player.locomotion.enabled = false;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) game.Pause();
        }

        void OnGUI()
        {
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            var style = new GUIStyle(GUI.skin.button) { fontSize = 18, wordWrap = true };
            var label = new GUIStyle(GUI.skin.box) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            bool instructions = !GameManager.Instance || GameManager.Instance.State == ScenarioState.Instructions;
            if (!running && instructions && GUI.Button(new Rect(865, 18, 395, 54), "DÉMONSTRATION AUTOMATIQUE", style)) StartDemo();
            if (running)
            {
                GUI.Box(new Rect(210, 74, 860, 68), "DÉMONSTRATION AUTOMATIQUE\n" + caption, label);
                if (GUI.Button(new Rect(1010, 18, 250, 44), "Arrêter / retour au menu", style)) SceneLoader.Menu();
            }
            else if (!string.IsNullOrEmpty(caption)) GUI.Box(new Rect(210, 74, 860, 68), caption, label);
            GUI.matrix = oldMatrix;
        }

        IEnumerator Explain(string message)
        {
            caption = message;
            game.Feedback(message);
            yield return new WaitForSeconds(explanationSeconds);
        }

        void Crouch(bool crouched)
        {
            float height = crouched ? 1f : 1.65f;
            game.player.Head.localPosition = new Vector3(0, height, 0);
            game.player.Head.localRotation = Quaternion.identity;
            game.player.body.height = height + .12f;
            game.player.body.center = Vector3.up * game.player.body.height * .5f;
        }

        IEnumerator WalkTo(float z)
        {
            float stalled = 0;
            while (game.player.transform.position.z < z - .04f && game.State != ScenarioState.Completed)
            {
                if (game.State == ScenarioState.Paused) { yield return null; continue; }
                float before = game.player.transform.position.z;
                float step = Mathf.Min(.12f, walkingSpeed * Time.deltaTime, z - before);
                game.player.body.Move(new Vector3(0, -3f * Time.deltaTime, step));
                stalled = game.player.transform.position.z - before < .001f ? stalled + Time.deltaTime : 0;
                if (stalled > 6)
                {
                    caption = "Parcours bloqué. Revenez au menu pour relancer la démonstration.";
                    running = false;
                    RestoreControls();
                    yield break;
                }
                yield return null;
            }
        }

        void UseBonusDecision(SafetyDecisionKind kind)
        {
            var decision = FindObjectsByType<SafetyDecision>(FindObjectsSortMode.None)
                .FirstOrDefault(item => item.decision == kind);
            if (decision) decision.Use();
        }

        void GuideColleague()
        {
            var colleague = FindAnyObjectByType<ColleagueDialogue>();
            if (colleague) colleague.Use();
        }

        IEnumerator Demonstrate()
        {
            game.Prepare();
            game.player.transform.rotation = Quaternion.identity;
            Crouch(false);
            yield return Explain("Voici comment évacuer en respectant les consignes. L'entrée déclenche l'alarme.");
            yield return WalkTo(-2.2f); if (!running) yield break;
            yield return Explain("BONUS 1/5 : consulter le plan d'évacuation.");
            UseBonusDecision(SafetyDecisionKind.ReadPlan);
            yield return new WaitForSeconds(explanationSeconds);
            yield return Explain("BONUS 2/5 : transmettre l'alerte incendie au poste.");
            UseBonusDecision(SafetyDecisionKind.ReportFire);
            yield return new WaitForSeconds(explanationSeconds);
            yield return WalkTo(2.3f); if (!running) yield break;
            var first = game.evacuation.doors.First(door => door.required && !door.dangerous);
            yield return Explain("1. Vérifier la porte AVANT de l'ouvrir.");
            first.Check();
            yield return new WaitForSeconds(explanationSeconds);
            first.Use();
            yield return WalkTo(6); if (!running) yield break;
            yield return Explain("2. Refermer la porte derrière soi, sans la verrouiller.");
            first.Use();
            caption = "3. Suivre EXIT A. Éviter l'ascenseur et la branche dangereuse.";
            yield return WalkTo(7f); if (!running) yield break;
            yield return Explain("BONUS 3/5 : signaler la fumée avant d'entrer dans la zone.");
            UseBonusDecision(SafetyDecisionKind.ReportSmoke);
            yield return new WaitForSeconds(explanationSeconds);
            yield return Explain("BONUS 4/5 : rassurer le collègue et lui indiquer EXIT A.");
            GuideColleague();
            yield return new WaitForSeconds(explanationSeconds);
            yield return WalkTo(11.7f); if (!running) yield break;
            yield return Explain("4. Se baisser AVANT la fumée et rester bas pendant toute la traversée.");
            Crouch(true);
            yield return WalkTo(16.2f); if (!running) yield break;
            Crouch(false);
            yield return Explain("5. Prendre l'escalier pour descendre vers la sortie.");
            yield return WalkTo(25.5f); if (!running) yield break;
            var exit = game.evacuation.doors.Last(door => door.required && !door.dangerous);
            yield return Explain("6. Vérifier aussi la porte de sortie avant de l'ouvrir.");
            exit.Check();
            yield return new WaitForSeconds(explanationSeconds);
            exit.Use();
            yield return WalkTo(29); if (!running) yield break;
            exit.Use();
            yield return Explain("BONUS 5/5 : confirmer le point de rassemblement.");
            UseBonusDecision(SafetyDecisionKind.ChooseAssembly);
            yield return new WaitForSeconds(explanationSeconds);
            yield return Explain("7. Porte refermée : rejoindre la zone verte de rassemblement.");
            yield return WalkTo(39); if (!running) yield break;
            running = false;
            caption = "Démonstration terminée : parcours sécurisé et 5 objectifs bonus.";
            RestoreControls();
        }

        void RestoreControls()
        {
            if (!game || !game.player) return;
            game.player.desktop.enabled = desktopEnabled;
            game.player.locomotion.enabled = locomotionEnabled;
        }

        void OnDestroy() { if (running) RestoreControls(); }
    }
}
