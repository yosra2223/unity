# FireReadyVR_Evacuation

Module 4 de FireReady VR : formation virtuelle aux procédures d'évacuation. Les autres modules ne sont pas développés. L'ancien projet WalkAndHatch a été retiré des sources, scènes, ressources et dépendances.

## Démarrage

1. Ouvrir ce dossier avec Unity Hub, version **6000.6.11f1**, utilisée pour la validation réelle du projet avec URP 17.6.
2. Laisser Package Manager importer OpenXR 1.18.0, XR Interaction Toolkit 3.6.1 et les dépendances du manifeste.
3. Ouvrir `Assets/FireReadyVR/Scenes/MainMenu.unity`, puis Play et Commencer. Les scènes, matériaux et prefabs sont déjà générés.
4. Pour reconstruire le contenu généré, utiliser **FireReady VR > Module 4 - Generate Complete Scene**. Cette commande configure OpenXR et remplace les scènes générées.

Si Unity ouvre une scène vide `Untitled`, le projet charge maintenant automatiquement `MainMenu` à l'ouverture de l'éditeur. Le Play démarre donc sur le menu FireReady VR au lieu de l'écran du ciel.

Les deux scènes contiennent désormais les objets réels enregistrés dans Unity. `SceneBootstrap` reste disponible comme solution de repli pour reproduire des scènes d'entrée, mais ne doit pas être ajouté aux scènes déjà générées. Les préfabs sont dans `Assets/FireReadyVR/Prefabs`.

## Commandes

### Atelier Grab & Socket

Dans le sas d'accueil, avant le parcours, une radio de sécurité sert d'exercice pratique. En VR, approcher une main et maintenir **Grip** pour saisir la radio, puis la déposer dans le socket vert : le support l'aligne, le témoin passe au vert et un son confirme la pose. Sur PC, viser la radio et appuyer sur **E**, puis viser le socle et appuyer encore sur **E**. Un test PlayMode vérifie ce cycle de prise et d'enclenchement.

### Scénario enrichi

Trois objectifs complémentaires sont proposés : consulter le plan dans la salle à gauche, transmettre le bon message au poste de sécurité dans la salle à droite, puis choisir de rejoindre le rassemblement sur le panneau extérieur. Viser les boutons physiques et appuyer sur **E**, ou utiliser la sélection XR. Les mauvaises décisions reçoivent une explication et restent consignées dans le rapport ; le suivi **0/3** est distinct de la note de sécurité sur 100. Dans le couloir, un incident réduit partiellement l'éclairage et déclenche un message du poste de sécurité accompagné d'un signal sonore. Les messages sont textuels, sans voix enregistrée ni appel réel. Ces ajouts sont installés à l'exécution, y compris dans les scènes déjà enregistrées.

Pour enregistrer une visite guidée sur PC, cliquer sur **DÉMONSTRATION AUTOMATIQUE** en haut à droite du menu. Le personnage réalise le parcours et les gestes de sécurité automatiquement, avec des explications à l'écran. Échap met en pause ; **Arrêter / retour au menu** interrompt la visite. Ce mode s'utilise sans casque VR. L'argument `-fireReadyDemo -fireReadyDesktop` lance directement la démonstration dans le lecteur Windows.

| Mode | Commandes |
|---|---|
| PC | WASD ou ZQSD ; souris ; E pour interagir ; Ctrl pour se baisser ; Échap pour pause |
| VR OpenXR | Joystick gauche : marche ; droit : rotation par pas de 30° ; gâchette : rayon et UI ; poignée : interaction directe ; bouton menu gauche : pause |
| Téléphone Android | Joystick tactile gauche : marcher ; glisser à droite : regarder ; boutons Interagir, S'accroupir et Pause |

Utiliser le bouton orange **VÉRIFIER** avant d'ouvrir une porte. Refermer le battant après passage. Se baisser avant la fumée, suivre EXIT A, descendre l'escalier, vérifier la sortie et rejoindre la zone verte extérieure.

Après lecture des instructions, avancer depuis le sas jusque dans la salle : cette entrée déclenche l'alarme et le chronomètre. Pour lancer toute la vérification automatisée et le build Windows, utiliser PowerShell 7 : `./tools/Verify-Unity.ps1`.

Le score est normalisé sur 100 à partir du barème du composant `ScoreManager`. La vitesse ne rapporte aucun point. Le rapport JSON est sauvegardé dans `Application.persistentDataPath/EvacuationReports`, généralement `%USERPROFILE%/AppData/LocalLow/FireReadyVR/FireReadyVR_Evacuation/EvacuationReports` sous Windows.

## Vérification et limites actuelles

Voir [le rapport de tests](Documentation/TEST_REPORT.md) et les fichiers dans `Documentation/test-results`. La dernière exécution Unity a validé la génération des scènes (0 erreur) et les 11 tests EditMode. En PlayMode, 8/11 tests passent, dont le nouveau test PC qui saisit la radio et l'enclenche dans le socket. Trois tests PlayMode restent en échec : le score après erreurs, l'accès à la branche interdite et le lancement depuis un bouton de menu. Le build Windows a été généré avec 0 erreur. La recette physique au casque reste à effectuer.

Pour tester sur téléphone Android, installer Android Build Support, Android SDK & NDK Tools et OpenJDK pour Unity 6000.6.11f1, puis lancer **FireReady VR > Module 4 - Build Android APK**. L'APK est produit dans `Builds/FireReadyVR_Evacuation/FireReadyVR_Evacuation.apk`. Le jeu utilise le paysage et des commandes tactiles quand aucun casque XR n'est détecté.

## Documentation

- [Installation](Documentation/GUIDE_INSTALLATION.md)
- [Fonctionnalités et correspondance au cahier des charges](Documentation/MODULE4_EVACUATION.md)
- [Architecture](Documentation/ARCHITECTURE.md)
- [Tests et recette](Documentation/GUIDE_TESTS.md)
- [Intégration au projet commun](Documentation/GUIDE_INTEGRATION.md)
- [Questions du jury](Documentation/QUESTIONS_JURY.md)
- [Ressources et licences](Documentation/ASSETS_LICENSES.md)

Toutes les situations sont virtuelles et pédagogiques. Dans une situation réelle, suivre les consignes locales et celles des responsables de sécurité.
