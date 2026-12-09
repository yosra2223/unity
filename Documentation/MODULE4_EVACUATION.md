# Module 4 : scénario et exigences

La section 3.4 du cahier des charges fourni définit l'évacuation : couloirs, escaliers, sorties, fumée, signalisation, portes, ascenseur interdit, rassemblement, temps et respect des consignes. Le texte fourni précise les interfaces, le barème, le mode PC et la génération Editor. Ces documents servent de spécifications ; ils ne donnent pas d'instructions de suppression hors de ce projet.

## Environnement

La salle de départ se trouve à +3 m. Une porte donne sur un couloir avec ascenseur interdit, bureau latéral dangereux et zone de fumée. L'itinéraire A mène à un escalier de quinze marches de 20 cm puis à une sortie au rez-de-chaussée et à un parvis avec rassemblement. La sortie B est placée dans la branche dangereuse. Elle reste interdite dans ce scénario, même après vérification. L'alternative sécurisée est toujours la sortie A.

Le mobilier utilise des primitives légères : bureaux, chaises, écrans, fenêtres, plantes et extincteur décoratif. Ce dernier n'a aucune fonction d'extinction, qui appartient à un autre module.

Des objectifs bonus ajoutent de la décision : consulter le plan, transmettre l'alerte incendie, signaler la fumée au poste, rassurer un collègue paniqué en lui indiquant EXIT A, puis confirmer le rassemblement dehors. Le poste fumée propose une action correcte de signalement et un choix à éviter. Le collègue est un personnage 3D bas-poly interactif, utilisable au clavier et avec une gâchette XR. Des variantes de débris modifient le passage et la densité de fumée entre les sessions. Une alerte lumineuse rouge pulse dans le couloir pendant l'incident, avec un message sonore/textuel du poste de sécurité.

## Correspondance des fonctions

| Fonction | Réalisation dans les sources |
|---|---|
| F1 déplacement VR | XR Origin, pose du casque et des mains, Input Actions, rayons/directs XRI, CharacterController, marche lente et snap turn |
| F2 fumée | Particle System, matériau transparent, voile de visibilité, hauteur du casque comparée au sol local + 1,25 m |
| F3 guidage | Panneaux EXIT, bandes vertes, balises, flèche, zones interdites et jalons escalier/sortie |
| F4 portes | Vérification séparée sur bouton orange ; battant interactif ; porte dangereuse bloquée ; fermeture possible sans verrou |
| F5 ascenseur | Bouton interactif, message imposé, erreur unique ; cabine sans transport |
| F6 temps | Démarrage au début de l'exercice, suspension en pause, arrêt au rassemblement, nouvelle instance au redémarrage |
| F7 rassemblement | Trigger extérieur terminé uniquement pendant l'exercice actif |
| F8 score | Barème Inspector, normalisation sur 100, déduplication par action et catégorie, aucun bonus de vitesse |
| F9 rapport | Rapport défilant, temps, score, erreurs, actions correctes, consignes, recommandations, statut et JSON local |
| F10 objectifs bonus | Plan, transmission de l'alerte incendie, signalement fumée, dialogue avec le collègue et choix du rassemblement, affichés au HUD et au bilan |
| F11 variations et ambiance | Obstacle de couloir et intensité de fumée variables, alerte lumineuse pulsée, messages et sons de confirmation/avertissement |

## Déroulement

Avant l'entrée dans la salle, le sas propose un atelier **Grab & Socket**. En VR, maintenir Grip pour prendre la radio avec une main, puis la déposer dans le support vert. Le socket détecte la radio, l'aligne sur son point d'accroche et confirme la pose par un voyant et un son. Sur PC, la même séquence se teste en visant la radio et le support avec **E**. Cet atelier est pédagogique et facultatif ; il ne change pas le barème d'évacuation.

Le menu charge le module. L'utilisateur commence dans un sas devant la salle. Les consignes précèdent le bouton Débuter l'exercice. Ce bouton autorise le déplacement mais laisse le chronomètre à zéro. L'entrée physique dans la salle déclenche ensuite l'alarme et le chronomètre via ScenarioEntry. Vérifier le premier battant, ouvrir, passer et refermer. Éviter l'ascenseur et la branche dangereuse. Se baisser avant la zone de fumée. Descendre l'escalier, vérifier et franchir la dernière porte, puis la refermer avant le rassemblement.

## Évaluation

Les poids par défaut sont 20/15/20/15/10/20 pour parcours, vérification, fumée, ascenseur, fermeture et rassemblement. Une catégorie échouée perd son poids. Des erreurs distinctes dans la même catégorie augmentent le nombre d'erreurs, mais ne retirent pas plusieurs fois les mêmes points. Des erreurs répétées sur le même objet sont comptées une seule fois. Les portes ont des identifiants distincts.

À l'arrivée, un audit vérifie les portes obligatoires, les portes laissées ouvertes et le passage des jalons. Une ouverture non vérifiée déjà enregistrée n'est pas répétée comme vérification manquante dans cet audit. L'absence de passage de la zone de fumée est également détectée. Les points liés à l'évitement de risques sont attribués seulement à la fin d'un parcours terminé. Les valeurs négatives du barème sont ramenées à zéro ; un total nul empêche le démarrage et produit un message visible.

Le score ne certifie aucune aptitude à intervenir sur un incendie réel. Le seuil de fumée est une convention pédagogique, pas une garantie de sécurité dans une situation réelle.
