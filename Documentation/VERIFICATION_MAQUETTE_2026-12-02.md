# Vérification de l’interface FireReady VR

Date : 2 décembre 2026

## Sources et périmètre

La maquette fournie et les PDF décrivent une navigation commune et plusieurs parcours, mais le prompt de l’Étudiant 4 limite le livrable jouable au parcours Évacuation. L’écran de sélection présente les cinq parcours; seul Évacuation est activable et les quatre autres sont signalés comme non inclus.

## Correspondance maquette / projet

| Maquette ou exigence | Réalisation | Vérification |
|---|---|---|
| Accueil FireReady VR | Écran d’accueil avec identité, briefing, Commencer, Parcours, Consignes, Résultats, Paramètres et Quitter | Parcours de navigation PlayMode |
| Sélection des modules | Cinq cartes visibles; seule la carte Évacuation est activable dans ce livrable | Génération et validation Unity |
| Fiche de mission | Objectif, environnement de bureaux, durée estimée, score sur 100 et lancement | Parcours de navigation PlayMode |
| Consignes d’évacuation | Portes, fumée, escalier sans ascenseur, fermeture des portes et rassemblement | Scène de briefing validée |
| Évacuation et rapport | Scénario jouable, chronomètre, actions évaluées, sauvegarde JSON et rapport | 9 tests PlayMode réussis |
| Barème et données | Pondérations et sérialisation du résultat | 7 tests EditMode réussis |

## Résultats Unity

- Génération des scènes et validation structurelle : réussies.
- Tests avant la révision du barème : 7 EditMode et 9 PlayMode réussis (`test-results/EditMode.xml`, `test-results/PlayMode.xml`), dont l’ouverture de la fiche puis le lancement depuis celle-ci. Ces rapports ne couvrent pas la révision de score ci-dessous.
- Après révision : 20 tests C# autonomes réussis (`dotnet run --project Tests/Standalone/Evacuation.LogicTests.csproj --configuration Release`). Cette suite compile le vrai barème, mais ne teste pas le runtime Unity ni `JsonUtility`.
- Barème révisé : total maintenu à 100 points; des points partiels sont donnés pour les portes vérifiées, la traversée/posture dans la fumée et les portes refermées. Le parcours, l’ascenseur et le rassemblement conservent leurs poids de sécurité.
- Build Windows : le build a démarré, mais Unity n’a pas produit de rapport final vérifiable; il n’est donc pas déclaré réussi.
- Build Android : le build précédent a réussi le 2 décembre 2026, IL2CPP ARM64, 0 erreur. Il ne contient pas la révision actuelle du barème. APK précédent : `Builds/FireReadyVR_Evacuation/FireReadyVR_Evacuation.apk`, package `com.firereadyvr.evacuation`, Android minimum API 26.
- Casque VR et téléphone physique : non testés sur matériel.

## Installer sur Android

Copier l’APK sur le téléphone (USB en mode transfert de fichiers, ou un service de transfert), l’ouvrir depuis Téléchargements et autoriser l’installation de cette application si Android le demande. L’application apparaît sous **FireReadyVR_Evacuation**. ADB n’a pas détecté de téléphone connecté pendant cette vérification.

## Test dans Unity sur PC

1. Ouvrir le projet `C:\Users\MOHAMED AMINE\My project (1)` dans Unity Hub.
2. Ouvrir `Assets/FireReadyVR/Scenes/MainMenu.unity`.
3. Cliquer sur ▶ Play.
4. Dans la fenêtre Game, choisir **COMMENCER**, puis **LANCER LA MISSION**, lire les consignes et débuter l’exercice.
5. Se déplacer avec **↑ ↓ ← →**, **ZQSD** (AZERTY) ou **WASD** (QWERTY), regarder avec la souris, interagir avec **E**, s’accroupir avec **Ctrl** et mettre en pause avec **Échap**.

