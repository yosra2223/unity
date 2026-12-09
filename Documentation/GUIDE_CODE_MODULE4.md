# Guide du code - FireReady VR, Module 4

Ce document explique le code du module d'évacuation en français. Le code complet est dans les fichiers C# indiqués ci-dessous ; il n'est pas recopié dans ce guide pour éviter les versions divergentes.

## 1. Technologies et organisation

- **C#** : règles du jeu, interactions, score et menus.
- **Unity 6.6.11f1** : scènes, objets 3D, collisions, lumières et compilation.
- **Input System** : actions clavier, souris, tactile et contrôleurs XR.
- **XR Interaction Toolkit et OpenXR** : casque, mains, rayons de sélection et locomotion VR.
- **URP** : rendu graphique du bâtiment et des effets.
- **TextMesh Pro / UGUI** : consignes, HUD, menus et résultats.

Les scripts de jeu sont rangés dans `Assets/FireReadyVR/Scripts`. Les scripts d'éditeur Unity sont dans `Assets/FireReadyVR/Editor`; les tests sont dans `Assets/FireReadyVR/Tests`.

## 2. Comment une session se déroule dans le code

1. `SceneFactory` assemble le joueur, le bâtiment, les portes, les jalons, les lumières et les composants du jeu.
2. `SceneFactory.UI` crée les menus, les instructions, le HUD, la pause et l'écran de résultat.
3. `GameManager` commence dans l'état `Instructions`. Le joueur lit les consignes puis prépare la mission.
4. `ScenarioEntry` détecte l'entrée dans la salle. `GameManager.Begin()` démarre alors le chrono et l'alarme.
5. Chaque interaction appelle un composant de scénario et enregistre une action ou une erreur dans `ScoreManager`.
6. `AssemblyPoint` termine la partie. `EvacuationManager` contrôle les obligations manquantes, le score est calculé, puis le résultat est sauvegardé et affiché.
7. En mode démonstration, `AutomaticDemo` déplace le joueur et joue les cinq objectifs bonus pour montrer le parcours.

États utilisés par `GameManager` :

```text
Instructions -> ReadyToEnter -> Running -> Completed
                                 |   ^
                                 v   |
                               Paused
```

## 3. Scripts du jeu

### Noyau du jeu - `Scripts/Core`

| Fichier | Rôle |
|---|---|
| `GameManager.cs` | Chef d'orchestre. Gère les états, prépare ou démarre la mission, met en pause et termine la session. À la fin, il demande l'audit, calcule le résultat et lance sa sauvegarde. |
| `TimerManager.cs` | Démarre, suspend, arrête et formate le temps de la mission. |
| `SceneLoader.cs` | Charge le menu ou la scène du module et remet le temps du jeu à l'échelle normale. |
| `SceneBootstrap.cs` | Prépare les scènes et leurs points d'entrée en mémoire avant la génération Editor. |
| `SceneFactory.cs` | Fabrique la scène 3D : bâtiment, pièces, portes, sortie, guidage, joueur, managers et lumières. |
| `SceneFactory.UI.cs` | Fabrique les panneaux, le briefing, les boutons, le HUD, la pause et l'écran de bilan. |
| `AutomaticDemo.cs` | Déroule le parcours automatiquement, affiche les consignes étapes par étapes et exécute les cinq objectifs bonus. |

La démonstration automatique appelle notamment les actions suivantes :

```csharp
UseBonusDecision(SafetyDecisionKind.ReadPlan);
UseBonusDecision(SafetyDecisionKind.ReportFire);
UseBonusDecision(SafetyDecisionKind.ReportSmoke);
GuideColleague();
UseBonusDecision(SafetyDecisionKind.ChooseAssembly);
```

`UseBonusDecision` retrouve le bouton interactif du type choisi et appelle son action. `GuideColleague` appelle l'interaction du personnage. Le test PlayMode correspondant doit vérifier un résultat de 5 objectifs bonus sur 5.

### Évacuation - `Scripts/Evacuation`

| Fichier | Rôle |
|---|---|
| `TrainingInteractable.cs` | Classe commune des objets utilisables. Le PC l'active par rayon et la touche E ; XRI l'active par sélection du contrôleur. |
| `DoorCheck.cs` | Gère la vérification séparée de la température simulée d'une porte. |
| `DoorInteraction.cs` | Ouvre ou referme le battant, bloque une porte dangereuse et enregistre l'action. |
| `ScenarioEntry.cs` | Démarre l'exercice quand le joueur entre dans la salle après les consignes. |
| `SmokeZone.cs` | Détecte le passage dans la fumée et compare la hauteur du joueur au seuil pédagogique. Affiche aussi l'effet de fumée. |
| `SafePath.cs` | Enregistre les jalons nécessaires du parcours, par exemple escalier et sortie. |
| `GuidanceSystem.cs` | Oriente le joueur vers la prochaine balise de sécurité. |
| `ElevatorWarning.cs` | Affiche l'avertissement et comptabilise la tentative d'utilisation de l'ascenseur. |
| `AssemblyPoint.cs` | Déclenche la fin lorsque le joueur atteint le rassemblement en dehors du bâtiment. |
| `EvacuationManager.cs` | Réinitialise les portes et audite en fin de mission les portes, la fumée et les jalons manquants. |
| `ScenarioVariation.cs` | Change la disposition de débris et la densité de fumée d'une session à l'autre. |
| `SafetyDecision.cs` | Relie un bouton de décision à son type : plan, alerte, fumée, rassemblement ou choix incorrect. |
| `EnrichedScenario.cs` | Crée et suit les objectifs bonus, le panneau de signalement, le collègue 3D, les messages radio et le gyrophare dynamique. |
| `ColleagueDialogue.cs` | Relie l'interaction du collègue au scénario bonus pour le rassurer et lui indiquer EXIT A. |

`EnrichedScenario` suit cinq objectifs bonus : consulter le plan, signaler le feu, signaler la fumée, guider le collègue et confirmer le rassemblement. Les mauvais choix affichent des rappels et sont inscrits dans le résultat complémentaire.

### Évaluation et sauvegarde - `Scripts/Evaluation`

| Fichier | Rôle |
|---|---|
| `ScoreManager.cs` | Point d'entrée Unity pour enregistrer une action correcte ou une erreur. Contient les poids du barème configurables dans l'Inspector. |
| `EvaluationLedger.cs` | Calcule le score sans dépendre directement de la scène Unity. Évite de compter deux fois les mêmes actions/erreurs et produit le détail par catégorie. |
| `ModuleResult.cs` | Structure sérialisable contenant score, durée, erreurs, actions et objectifs bonus. |
| `ReportManager.cs` | Écrit le résultat JSON dans le dossier local `EvacuationReports`. |

Le score principal est sur 100 et porte sur le parcours sûr, les portes, la fumée, l'ascenseur, la fermeture et le rassemblement. Les objectifs bonus sont affichés séparément et ne changent pas ce barème.

### Interface - `Scripts/UI`

| Fichier | Rôle |
|---|---|
| `MenuController.cs` | Change les panneaux du menu et lance les scènes. |
| `UIActions.cs` | Relie les boutons sauvegardés aux commandes correspondantes après chargement. |
| `InstructionToggle.cs` | Ouvre ou ferme les instructions du module. |
| `HUDController.cs` | Met à jour le chrono, le score, l'objectif courant, les étapes, les messages et les panneaux de jeu. |
| `FeedbackUI.cs` | Affiche un retour temporaire et joue le son de confirmation ou d'avertissement. |
| `ResultUI.cs` | Formate le bilan, les détails du score, les recommandations et les objectifs bonus. |
| `MobileTouchControls.cs` | Relie joystick tactile, regard, interaction, accroupissement et pause. |
| `MobileJoystick.cs` | Transforme le toucher en vecteur de déplacement. |
| `MobileLookPad.cs` | Transforme le glissement du doigt en mouvement de regard. |

### Joueur et VR - `Scripts/VR`

| Fichier | Rôle |
|---|---|
| `PlayerRig.cs` | Initialise les actions d'entrée et tente OpenXR. Active le déplacement VR seulement si l'affichage XR est effectivement actif ; sinon il sélectionne le mode PC ou tactile. |
| `DesktopTestController.cs` | Déplacement au clavier/souris, accroupissement, visée et interaction avec E. Sert également au mode tactile. |
| `VRLocomotion.cs` | Marche avec le joystick VR, rotation par pas, hauteur du casque et collisions du CharacterController. |

## 4. Outils Editor et tests

| Fichier | Rôle |
|---|---|
| `Editor/EvacuationSceneBuilder.cs` | Menu Unity pour configurer XR, générer les scènes et valider les références du projet. |
| `Editor/EvacuationBuild.cs` | Lance et vérifie la construction Windows. |
| `Tests/EditMode/EvaluationTests.cs` | Contrôle le calcul du score, les points partiels, les répétitions et les catégories d'erreur. |
| `Tests/PlayMode/ScenarioPlayModeTests.cs` | Contrôle les scènes et les interactions en jeu ; le test de démonstration vise aussi les cinq objectifs bonus. |

Un contrôle de syntaxe C# ne remplace pas la compilation Unity. Les tests PlayMode doivent réellement tourner dans le Test Runner ou dans Unity en ligne de commande pour être déclarés réussis. Ils ne simulent pas les entrées d'un casque physique.

## 5. Où modifier une fonctionnalité

- Déplacement PC ou VR : `Scripts/VR`.
- Une porte ou son vérificateur : `Scripts/Evacuation/DoorInteraction.cs` et `DoorCheck.cs`.
- Nouvel objectif ou dialogue : `Scripts/Evacuation/EnrichedScenario.cs` et `SafetyDecision.cs`.
- Ordre des étapes en démonstration : `Scripts/Core/AutomaticDemo.cs`.
- Pondération du score : `Scripts/Evaluation/EvaluationLedger.cs` et `ScoreManager.cs`.
- Apparence des menus ou du HUD générés : `Scripts/Core/SceneFactory.UI.cs`.
- Résultat affiché : `Scripts/UI/ResultUI.cs`.

La démo automatique PC suit le scénario par code. Pour vérifier un casque VR, il faut effectuer une session distincte avec le casque et son runtime OpenXR.
