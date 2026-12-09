# Questions du jury

**Quel est le périmètre de l'étudiant 4 ?**
L'évacuation : suivre les sorties, rester bas sous la fumée, vérifier et refermer les portes, éviter l'ascenseur, rejoindre le rassemblement et analyser le respect des consignes.

**Pourquoi conserver un mode PC ?**
Il accélère le développement et permet une démonstration sans casque. Il ne remplace pas la recette VR. PlayerRig active un seul contrôleur de locomotion selon l'initialisation XR.

**Comment la fumée est-elle évaluée ?**
Une zone compare la hauteur réelle du casque au sol local plus un seuil de 1,25 m. Ctrl simule cette posture en mode PC. Les particules et le voile réduisent la visibilité. Ce seuil est une convention de simulation.

**Comment vérifie-t-on une porte ?**
Avec une action séparée sur un bouton orange. Le battant enregistre les ouvertures sans vérification. Une porte dangereuse reste bloquée et invite à suivre l'autre sortie.

**Pourquoi ne pas donner de bonus de temps ?**
L'objectif est le respect des procédures, pas une course. La durée est enregistrée séparément.

**Comment éviter de compter plusieurs fois une erreur ?**
Une clé unique par objet/action est enregistrée dans un dictionnaire. Les catégories de score échouent une seule fois, même avec plusieurs erreurs différentes.

**Les poids doivent-ils toujours totaliser 100 ?**
Non : le total positif est normalisé sur 100. Les valeurs négatives valent zéro et un total nul est rejeté.

**Comment garantit-on la remise à zéro ?**
Recommencer recharge la scène, ce qui recrée le registre, les états de portes et le chronomètre. La nouvelle sauvegarde reçoit un identifiant unique.

**Où les données sont-elles stockées ?**
Localement dans Application.persistentDataPath/EvacuationReports. Un fichier temporaire est renommé après écriture. Une erreur d'écriture apparaît dans le rapport à l'écran.

**Pourquoi un générateur de scène ?**
Il recrée la même structure, les colliders, les références et l'interface sans doublons. Il enregistre aussi les matériaux et prefabs pour que le jury puisse inspecter les objets dans Unity.

**Qu'est-ce qui a réellement été testé ?**
Consulter TEST_REPORT.md et les rapports XML pour les résultats observés : 16 tests C# autonomes, 7 tests Unity EditMode et 9 tests Unity PlayMode réussis. Les tests PlayMode chargent les scènes, déplacent le vrai CharacterController, vérifient les portes, la fumée, les zones, le temps, la pause, le redémarrage et la sauvegarde JSON. Ils ne remplacent pas une recette avec les contrôleurs et le casque physiques.

**Quelles sont les limites ?**
Environnement volontairement simple, fumée non physique, vérification pédagogique abstraite et validation au casque encore requise. La compatibilité avec la version du projet commun doit être testée lors de l'intégration.
