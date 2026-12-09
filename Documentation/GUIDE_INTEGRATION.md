# Intégration au projet commun

1. Faire une copie du projet commun et choisir une version Unity compatible avec son pipeline de rendu. Cette livraison est vérifiée avec 6000.6.11f1 ; la compatibilité avec une autre version LTS n'a pas été testée.
2. Copier `Assets/FireReadyVR` avec tous ses fichiers `.meta`. Importer les ressources essentielles TMP si le projet commun ne les possède pas.
3. Ajouter les paquets OpenXR, XR Interaction Toolkit, XR Management, XR Core Utilities, Input System, UGUI et URP selon le manifeste, en coordonnant les versions avec les autres étudiants.
4. Pour un projet autonome, exécuter Generate Complete Scene. **Dans un projet commun existant, cette commande remplace EditorBuildSettings.scenes et la configuration XR générale** : conserver la liste commune et les réglages XR avant exécution, puis les rétablir/compléter. On peut aussi générer dans ce projet séparé et importer les scènes et assets résultants.
5. Ajouter MainMenu et FireReadyVR_Gameplay à la liste des scènes. Le menu commun peut appeler `SceneLoader.Module()` ou charger la scène par son nom.
6. Ne garder qu'un XR Origin et un EventSystem actifs dans la scène du module. Désactiver le rig persistant commun pendant ce module, ou adapter la factory et réaffecter `GameManager.player`/les caméras des Canvas au rig commun.
7. Le résultat se trouve dans `GameManager.Result` à la fin de la session. Le gestionnaire commun peut le copier avant de changer de scène, puis agréger les résultats des cinq modules. Ce module ne crée pas les autres modules et ne débloque pas le scénario global.

Les classes sont isolées dans `FireReadyVR.Evacuation` pour éviter les collisions avec les GameManager et ScoreManager des autres étudiants. Le registre d'évaluation n'a aucune dépendance Unity, ce qui facilite la réutilisation. Les rapports possèdent un champ module, un identifiant de session et une date UTC.

Les primitives et les matériaux sont originaux et ne dépendent d'aucun modèle téléchargé. Le rendu est prévu pour URP ; adapter les shaders en cas de pipeline différent. Les cinématiques, personnages et fonctions d'extinction appartiennent aux autres modules.
