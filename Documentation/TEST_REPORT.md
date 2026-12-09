# Rapport de vérification — Module 4 Évacuation

Dernière exécution : 9 décembre 2026. Projet vérifié avec Unity 6000.6.11f1 et URP 17.6 sur Windows.

## Comparaison avec les spécifications

La section 3.4 du cahier des charges demande le bâtiment d'évacuation, les couloirs, escaliers et sorties, la fumée, la signalisation, le parcours sécurisé, la consigne de rester bas, les portes à vérifier puis refermer, l'interdiction de l'ascenseur, le point de rassemblement, le chronomètre et l'évaluation. Le prompt étudiant 4 ajoute notamment le mode PC, le mode OpenXR, les interfaces, le score et le rapport JSON, les tests, les commandes de génération et la documentation.

Ces éléments sont implémentés dans le projet du seul module Évacuation. Le détail des fonctions et leur correspondance est dans `MODULE4_EVACUATION.md`. Le projet ne développe pas les modules des autres étudiants.

## Vérifications réellement exécutées

| Vérification | Résultat |
|---|---|
| Génération et validation des scènes dans Unity | Réussie : 0 erreur structurelle ; GrabInteractable, SocketInteractor et guidage liés dans la scène |
| Tests EditMode Unity | Réussis : 11/11 |
| Tests PlayMode Unity | 8/11 réussis. Le nouveau `GrabSocketPracticeCanPickAndDockRadioOnPC` passe. Trois échecs préexistants : score après erreurs, accès à la branche interdite, lancement depuis un bouton de menu. |
| Build Windows Unity | Réussi : `Succeeded`, 0 erreur |
| Correctif d'affichage URP | `PC_RPAsset` ajouté comme pipeline par défaut du projet ; niveaux de qualité utilisent les assets URP existants |
| Démarrage éditeur | Crochet `[InitializeOnLoad]` compilé : si la scène active est vide/Untitled, l'éditeur ouvre `MainMenu.unity` |
| Test Grab & Socket PC | Réussi : la visée/E saisit la radio, puis la dépose et la fixe au point d'accroche du socket |
| Contrôle syntaxique C# | 42 sources analysées avant le dernier test et modification de l'exercice ; aucune erreur de syntaxe. Compilation Unity confirmée ensuite par le build Windows. |

Les preuves détaillées sont conservées dans `Documentation/test-results/` : XML EditMode et PlayMode, résultats E2E JSON, statut de validation et build Windows.

## Limites de la recette

Le démarrage PC et les tests automatisés ne valident pas tous les gestes humains sur le parcours. En particulier, déplacement manuel au clavier, manettes, interaction réelle avec les boutons World Space, confort, escaliers et affichage complet du rapport doivent être vérifiés par une recette interactive.

Aucun runtime OpenXR actif ni casque n'était disponible pendant cette recette. Le cycle PC Grab & Socket est validé et la scène contient les composants XRI, mais les gestes avec les manettes, l'enclenchement réel par le socket, le suivi des poses, la locomotion, le rendu sur matériel cible et les performances restent à valider sur casque.

Android Build Support n'était pas installé ; aucun APK ni build autonome Android n'a été réalisé. La cible validée est le lecteur Windows.

## Conclusion

Le build Windows et la génération des scènes réussissent. Grab & Socket est intégré, et son parcours PC de saisie et de dépôt passe son test ciblé. La suite PlayMode générale garde trois échecs signalés plus haut ; la validation des manettes doit encore se faire sur un casque OpenXR.
