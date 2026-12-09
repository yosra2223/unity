# Guide de tests

## Tests automatisés

Depuis la racine avec .NET 10 :

```powershell
dotnet run --project Tests/Standalone/Evacuation.LogicTests.csproj --configuration Release
```

Ce programme compile les vraies classes `EvaluationLedger` et `ModuleResult`, sans double de test. Il vérifie le barème, les points partiels des portes/de la fumée/de la fermeture, les répétitions, la vitesse, les catégories, les poids invalides, la remise à zéro et un aller-retour JSON sur disque avec System.Text.Json. Vingt contrôles autonomes passent actuellement. Ils ne testent pas JsonUtility ni le runtime Unity.

Dans Unity : Window > General > Test Runner > EditMode > Run All pour `EvaluationTests`. Exécuter aussi FireReady VR > Game - Validate Project après génération. Cette commande contrôle les ressources, scripts et références principales et écrit `Documentation/UNITY_VALIDATION.txt` uniquement si elle a réellement été exécutée.

Neuf tests PlayMode dans `ScenarioPlayModeTests` chargent les scènes et vérifient le menu, un parcours parfait à 100, un parcours avec erreurs à 50, les collisions, une porte dangereuse, la pause, le redémarrage, la branche interdite et le rejet d'un barème nul. Le test de démonstration automatique exécute maintenant aussi les cinq objectifs bonus et vérifie le bilan 5/5. Ils déplacent le vrai CharacterController et vérifient l'écriture par JsonUtility. Ils ne simulent pas les entrées physiques des contrôleurs VR. Ils sont fournis mais ne sont pas déclarés réussis tant que le Test Runner Unity ne les a pas exécutés après ces dernières modifications.

Le barème reste sur 100 : parcours sûr 20, portes 15, fumée 20, ascenseur 15, fermeture 10, rassemblement 20. Les étapes vérifiées peuvent donner des points partiels dans les catégories portes, fumée et fermeture; une erreur de sécurité limite quand même la catégorie concernée.

Pour enchaîner la génération, la validation, les tests EditMode/PlayMode et le build Windows depuis PowerShell 7 :

```powershell
./tools/Verify-Unity.ps1
```

Le script peut attendre l'installation avec `-WaitForEditor -WaitMinutes 60`, accepter un emplacement d'éditeur avec `-EditorPath`, omettre le build avec `-SkipBuild`, ou activer le rendu pendant les tests avec `-Graphics`. Ses journaux et résultats XML sont conservés dans `Documentation/test-results`. Le statut `passed` n'est écrit que si les vraies commandes Unity et les rapports XML ont réussi. Sans Editor, le statut est `blocked`, pas `passed`.

Lorsqu'un téléchargement est déjà lancé, `-InstallerProcessId <PID>` permet aussi d'attendre la fin complète de ce processus avant de démarrer Unity, même si Unity.exe apparaît pendant l'extraction. La vérification en cours a été lancée ainsi ; le fichier verification-status.json indique son état réel. Le runner force la cible Windows pour ne pas dépendre de l'ancienne cible Android du projet.

## Recette manuelle PC

| Test | Manipulation et résultat attendu |
|---|---|
| Menu | MainMenu, Play : boutons Commencer, Instructions et Quitter fonctionnels dans un build |
| Début | Débuter l'exercice : déplacement autorisé dans le sas, temps à zéro ; entrée dans la salle : alarme et chronomètre actifs |
| Déplacement | Flèches, WASD ou ZQSD ; souris ; collisions des murs et battants fermés |
| Vérification | Viser le bouton orange, E : message accessible ; viser le battant, E : ouverture |
| Fermeture | Passer puis viser le battant, E : fermeture sans verrouillage |
| Mauvaise manipulation | Ouvrir sans vérifier : une erreur, même après répétitions |
| Porte dangereuse | Vérifier puis tenter ouverture : passage bloqué, erreur unique de tentative |
| Fumée | Entrer debout : avertissement et voile ; Ctrl avant entrée : tête sous 1,25 m, pas d'erreur |
| Ascenseur | Appuyer plusieurs fois : message imposé ; une seule erreur |
| Mauvais parcours | En Play uniquement, déplacer le rig dans la branche interdite : erreur de parcours |
| Guidage | Suivre EXIT A et flèches, franchir les escaliers puis la sortie sans blocage |
| Pause | Échap : temps et mouvement suspendus ; Reprendre ou Échap : reprise |
| Fin | Rassemblement : arrêt alarme/temps, rapport lisible et défilant |
| Score | Parcours parfait : 100 ; ascenseur seul : 85 ; vérifier poids et déduplication |
| JSON | Ouvrir le fichier indiqué à l'écran : score, durée et listes identiques au rapport |
| Erreur disque | Rendre le dossier non accessible sur une machine de test : erreur visible, rapport conservé à l'écran |
| Redémarrage | Recommencer : temps zéro, portes fermées, nouvelles erreurs/actions vides |
| Retour menu | Menu puis nouvelle session : aucun ancien résultat ni contrôleur dupliqué |

## Recette au casque obligatoire

1. Vérifier OpenXR Project Validation et le runtime constructeur.
2. Démarrer avec le casque connecté ; vérifier les poses, deux mains et hauteur du sol.
3. Sélectionner tous les boutons World Space au rayon avec la gâchette.
4. Tester les portes au rayon et au contact avec la poignée, sans double activation.
5. Tester marche au joystick gauche et rotation de 30° au droit ; pas de mouvement simultané du contrôleur PC.
6. Tester les murs, les marches et un déplacement physique près d'un mur. Ajuster la protection du casque si nécessaire ; elle n'a pas été validée sur matériel.
7. S'accroupir physiquement dans la fumée ; vérifier le seuil, les avertissements et le voile.
8. Faire une session parfaite et une session avec erreurs ; vérifier rapport, défilement, sauvegarde et redémarrage.
9. Mesurer la fréquence d'affichage sur le casque cible et adapter lumières/particules si nécessaire.

Cocher et dater chaque essai réellement exécuté. Ne pas assimiler une validation structurelle ou un test C# à un essai de jouabilité ou au casque.
