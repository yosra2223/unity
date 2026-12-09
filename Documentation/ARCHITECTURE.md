# Architecture

Tout le code runtime appartient à l'espace de noms `FireReadyVR.Evacuation` et à l'assembly homonyme. L'assembly Editor et les tests EditMode sont séparés. Aucun backend ni service externe n'est utilisé à l'exécution.

| Composant | Responsabilité |
|---|---|
| GameManager | États Instructions, ReadyToEnter, Running, Paused, Completed ; coordination du temps, du score et du rapport |
| ScenarioEntry | Déclenche l'alarme et le chronomètre lorsque l'utilisateur entre dans la salle après les instructions |
| SceneLoader | Chargement du menu/module ; rétablissement de Time.timeScale |
| TimerManager | Temps écoulé actif et format mm:ss |
| SceneBootstrap | Construction en mémoire des scènes d'entrée avant génération Editor |
| SceneFactory | Construction du bâtiment, du rig, de la signalisation et des références |
| SceneFactory.UI | Canvas World Space, menus, HUD et rapport défilant |
| EvacuationManager | Réinitialisation et audit des obligations avant clôture |
| TrainingInteractable | Action commune aux interactions PC et aux événements selectEntered XRI |
| DoorInteraction / DoorCheck | État du battant, vérification séparée et actions uniques |
| SmokeZone | Détection géométrique du casque et comparaison au niveau de fumée |
| SafePath / GuidanceSystem | Jalons de parcours, zones interdites et direction vers les balises |
| ElevatorWarning / AssemblyPoint | Erreur d'ascenseur et déclenchement de fin |
| EnrichedScenario / SafetyDecision / ColleagueDialogue | Objectifs bonus, interactions de décision, dialogue du collègue, messages radio, variations d'ambiance et éclairage d'urgence |
| ScoreManager / EvaluationLedger | Barème Inspector et calcul C# indépendant de Unity |
| ModuleResult / ReportManager | Données sérialisables et écriture JSON temporaire puis renommage |
| PlayerRig | Initialisation XR, Input Actions et choix exclusif des contrôleurs de locomotion ; vérification d'un affichage XR actif avant d'activer le mode VR |
| DesktopTestController / VRLocomotion | Déplacement PC ou VR, collisions et hauteur |
| HUDController / FeedbackUI / ResultUI | Affichage contextuel, son, voile de fumée et présentation du résultat |
| UIActions | Recâblage des boutons après chargement des scènes enregistrées |
| EvacuationSceneBuilder | Configuration XR, sauvegarde des scènes/prefabs/matériaux et validation structurelle |
| EvacuationBuild | Build Windows contrôlé et rapport de compilation dans Documentation/test-results |

## Flux de données

Les interactions alimentent `ScoreManager.Ledger`. Les clés contiennent l'objet et l'action, par exemple `Porte de départ:unchecked`. Le registre conserve les réussites dans un HashSet et les erreurs dans un dictionnaire. La catégorie échouée reste échouée même si l'action est ensuite corrigée. L'audit évite d'ajouter une deuxième erreur pour une ouverture sans vérification déjà enregistrée. Le rapport est une photographie de fin, avec identifiant unique et date UTC.

`Complete()` est protégé par l'état Running, ce qui évite plusieurs sauvegardes lors de passages répétés dans le trigger. Un échec d'écriture laisse le rapport affiché et indique explicitement l'erreur de sauvegarde. Le bouton Recommencer recharge la scène : aucun état du scénario précédent n'est conservé.

## Génération

La factory construit les mêmes objets à l'exécution et dans l'éditeur. Le générateur crée une scène vide à chaque génération, persiste les matériaux, crée les prefabs et enregistre les deux scènes avec des chemins stables. Les objets ne s'accumulent pas à chaque passage. Les prefabs de portes incluent la référence du bouton au battant. Les variantes PC/VR utilisent le même rig mais des composants de déplacement exclusifs.

`Resources/FireReadyInput.inputactions` contient les liaisons de pose, locomotion, sélection et commandes PC. `tools/prepare_project.py` permet de reproduire les sons, la texture de fumée et les scènes d'entrée ; **ne pas le relancer après édition manuelle des scènes générées**, puisqu'il remet les scènes d'entrée.
