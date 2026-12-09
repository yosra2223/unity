# Installation

## Environnement

Le projet est maintenant ouvert et vérifié avec Unity 6000.6.11f1 et URP 17.6. Le dossier initial utilisait 6000.6.6f1. Ne pas changer uniquement `ProjectVersion.txt` pour annoncer une compatibilité LTS : tester une migration sur une copie avec l'équipe.

Installer Unity Editor depuis Unity Hub avec le support Windows. Pour construire et tester sur un téléphone Android, ajouter **Android Build Support**, **Android SDK & NDK Tools** et **OpenJDK**, puis relancer Setup Project. Unity Hub permet d'ajouter ces modules aux installations existantes. Le build du téléphone est un mode tactile PC ; il ne remplace pas la VR sur casque.

## Ouverture

1. Ajouter le dossier racine dans Unity Hub, puis ouvrir.
2. Attendre la résolution de `Packages/manifest.json`. Une connexion aux registres Unity est nécessaire au premier import des nouveaux paquets XR.
3. Vérifier que la Console ne signale aucune erreur. Les ressources essentielles TMP sont conservées dans `Assets/TextMesh Pro` ; si elles manquent, utiliser Window > TextMeshPro > Import TMP Essential Resources.
4. Exécuter FireReady VR > Game - Generate Complete Scene.
5. Ouvrir MainMenu et démarrer Play.

Le menu fournit aussi Setup Project, Generate Environment, Generate UI et Validate Project. Les commandes Environment et UI régénèrent volontairement l'ensemble cohérent des deux scènes pour éviter les références croisées obsolètes. La régénération remplace ces scènes et les prefabs générés : conserver les modifications manuelles dans des prefabs indépendants avant de régénérer.

## OpenXR

Setup active le loader OpenXR sur Standalone et Android, prépare les profils Oculus Touch, Valve Index, Microsoft Motion Controller et KHR Simple disponibles et désactive l'initialisation automatique. `PlayerRig` initialise le loader, démarre les sous-systèmes et active le contrôleur VR si un loader est disponible. Sinon le contrôleur PC est activé. Les deux contrôleurs de déplacement sont exclusifs.

Le choix VR exige aussi un sous-système d'affichage XR réellement actif. Si le loader existe mais ne fournit aucun affichage après initialisation, le module revient au mode PC. Pour une recette PC même sur un poste équipé d'un runtime XR, passer l'argument `-fireReadyDesktop` à Unity ou au lecteur Windows.

Sur PC, activer le runtime OpenXR du casque dans son application constructeur. Ouvrir Edit > Project Settings > XR Plug-in Management > OpenXR > Project Validation et corriger les points propres au casque. Pour Android, sélectionner la plateforme puis adapter le profil constructeur, l'architecture ARM64, IL2CPP et les paramètres graphiques. Ne pas installer ARCore pour ce module.

Les déplacements utilisent un CharacterController, une vitesse modérée et une rotation par pas. Configurer correctement le sol du casque pour que le seuil de fumée soit cohérent. La position physique reste suivie même quand la locomotion est suspendue.

## Build

Après génération et validation, ajouter les deux scènes dans Build Profiles (MainMenu en premier ; le générateur le fait aussi dans EditorBuildSettings). Construire d'abord un lecteur Windows pour la recette PC. Construire ensuite pour le matériel VR cible et mesurer la fluidité. Aucun exécutable précompilé n'est livré.

Le menu FireReady VR > Game - Build Windows appelle la validation puis construit `Builds/FireReadyVR_Evacuation/FireReadyVR_Evacuation.exe`. `tools/Verify-Unity.ps1` enchaîne la génération, les tests et ce build, et conserve les preuves dans Documentation/test-results.

Pour un téléphone Android, connecter ou transférer le fichier `Builds/FireReadyVR_Evacuation/FireReadyVR_Evacuation.apk`, autoriser l'installation de cette application de test sur le téléphone, puis ouvrir l'APK. Le build configure ARM64, OpenXR et l'identifiant `com.firereadyvr.evacuation`. Avec Android Platform Tools et le débogage USB activé, l'installation peut aussi être faite par `adb install -r Builds/FireReadyVR_Evacuation/FireReadyVR_Evacuation.apk`. Sur l'écran du téléphone, utiliser le joystick à gauche, glisser dans la moitié droite pour regarder, puis toucher Interagir ou S'accroupir.
