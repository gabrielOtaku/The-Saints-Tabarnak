# Rapport de test 2 (jeu en mode Play, agent de test n°2)

Méthode : Unity 6000.6.5f1 ouvert, mode Play lancé par la CLI, jeu piloté par scripts C# (`script eval`). Le clavier n'étant pas simulable, les entrées sont remplacées par des appels de méthodes publiques, des téléportations (`Rigidbody.position`) et `Sante.recevoirDegats`. Aucun fichier de `Assets/` ni de `ProjectSettings/` modifié, scène non sauvegardée. Scripts de test, journaux et `.cs` temporaires : `D:\JeuxVideo\Labs\SaintsTabarnak\export\tests_agent\` (lib.ps1, s1.ps1 à s10.ps1, s2_log.txt, s3_log_*.txt, s4_log.txt). Captures : `C:\Users\theKi\Documents\SaintsTabarnak\_transfert\ag2_*.png` (copies aussi dans `D:\JeuxVideo\Labs\The Saints Tabarnak\Screenshots\`).
Multiplicateur de difficulté en M1 : `GestionnaireAttaques.multiplicateurDifficulte` = 0.8. Les tests de combat sont faits à 0.8, 1.0 et 1.2.

## Tableau des scénarios

| # | Scénario | Résultat | Mesures |
|---|---|---|---|
| 1 | Exigences du prof | OK | Menu au lancement (état Menu, timeScale 0, curseur visible). Démarrer affiche « Choisis ton président(e) ». `boutonFemme()` : Modele_Femme actif, Modele_Homme inactif, Animator actif avec contrôleur, tête à 1.56 m, clip Idle en lecture, 9 SkinnedMeshRenderer, état Jeu, timeScale 1. Pause : état Pause, bouton « Reprendre », timeScale 0. Paramètres : l'inversion Y bascule (`Parametres.inversionAxeY` false puis true), les 4 curseurs de volume réagissent (général 1, musique 0.8, effets 1, voix 1), mixer assigné. À propos : nom, développeur, règles et contrôles présents. Défaite (`recevoirDegats(9999)`) : écran « T'ES MORT » après 2 s (Invoke), état Fin, bouton « Retour au menu » ramène au menu (capture `ag2_s1_retour_menu.png`). |
| 2 | Équilibrage, joueur immobile | PROBLÈME (trop mortel) | Voir tableau plus bas. |
| 3 | Temps pour tuer au pistolet | OK (mais trop rapide, voir recommandations) | Récompenses vérifiées : cône +10, inspecteur +25, déneigeur +20, col bleu +50, Grand Cône +500. |
| 4 | Grand Cône, phases et mort | OK | Phase 2 à 480 PV (60 %), phase 3 à 220 PV (27 %), répliques affichées, mort et +500 $. Aucune réplique de mort. |
| 5 | Mission 1 | OK | Objectifs HUD corrects à chaque étape, voir détails. Étape « saut » simulée par réflexion (Espace non simulable). |
| 6 | Bugs cachés | OK avec 1 remarque | 4 zones ZoneBugDecor sur 4 testées, compteur 0 à 4, timeScale 0.4 pendant la cinématique puis 1. La plaque d'égout n'a pas de ZoneBugDecor. |
| 7 | Limites de carte | OK | Le joueur ne passe pas le mur. |
| 8 | Animations | OK | Jamais couché pendant le jeu. Mort : voir bug 2. |

## Scénario 2 : équilibrage (joueur immobile au centre, ennemis entre 8 et 12 m, toutes les ~1.5 s)

| Cas | m = 0.8 (M1) | m = 1.0 | m = 1.2 | Théorie EQUILIBRAGE.md (m = 1) | Cible |
|---|---|---|---|---|---|
| 4 cônes + 3 inspecteurs | mort à 27.6 s | 21.0 s | 18.1 s | 19 à 23 s | 35 à 60 s |
| Col bleu seul | 35.4 s | 22.8 s | non mesuré | 16 s | |
| Déneigeur seul | 56.6 s | 38.8 s | non mesuré | 20 s | |
| 1 cône seul | non mesuré | 81.6 s | non mesuré | 64 s | |
| 1 inspecteur seul | non mesuré | 83.2 s | non mesuré | 60 à 133 s | |

Détails du groupe (m = 0.8) : perte moyenne 5.4 PV/s, jetons de mêlée = 2 en permanence (jamais plus de 2 sur tous les échantillons), les 2 cônes les plus proches sont à 1 à 3 m et attaquent à tour de rôle, les autres tournent à 2 à 4 m. Les 3 inspecteurs restent à 8 à 12 m et tirent (états « Poursuite » et « Attaque » en alternance). Le col bleu à 25 de dégâts par coup frappe tous les ~3 s, un second coup (7 PV) vient des renforts à la mort.
Verdict : à M1 (m = 0.8) le groupe tue un joueur immobile en 27.6 s, sous la cible de 35 s. À 1.0 : 21 s, à 1.2 : 18 s. Les missions avancées seront donc beaucoup trop dures pour un joueur qui ne se déplace pas.

## Scénario 3 : temps pour tuer (pistolet 20 dégâts, 1 tir / 0.3 s, 70 % de précision, ennemi à 6 m, m = 1)

| Ennemi | Vie | Tirs touchés | Temps mesuré (précision ~1 s) | Temps attendu | Argent |
|---|---|---|---|---|---|
| Cône | 30 | 2 | ~0.6 s | 0.9 s | 50 à 60 (+10) |
| Inspecteur | 50 | 3 | ~1.5 s | 1.3 s | 50 à 75 (+25) |
| Déneigeur | 70 | 4 | ~2.5 s (inclut l'approche, mêlée à 2.2 m) | 1.7 s | 50 à 70 (+20) |
| Col bleu | 200 | 10 | ~4.5 s, le joueur perd 25 PV (1 coup), plus 7 PV d'un renfort | 4.3 s | 50 à 100 (+50) |
| Grand Cône | 800 | ~38 | 18.3 s, joueur immobile à 2 PV | | 50 à 550 (+500) |

L'argent arrive environ 1 s après la mort (délai de mort ou d'animation). Pas un bug. Le joueur ne subit presque rien contre les petits ennemis : ils meurent avant d'atteindre la mêlée ou après un seul coup.

## Scénario 4 : Grand Cône

- Phase 1 > 66 %, phase 2 détectée à 480 PV (60 %) avec la réplique « Vous vouliez de la fraîcheur? Je vous en ai donné! Pis gratis! », phase 3 à 220 PV (27 %) avec « PERSONNE finit les travaux! PERSONNE! ». Les seuils correspondent à `verifierPhaseDuBoss()`.
- Le boss reste en mêlée à 3.5 m du joueur (il ne s'approche pas plus). Pertes du joueur immobile : 20 PV (phase 1, ~6 s), puis 24 + 24 PV (phase 2, ~7 s), puis 30 + 30 PV (phase 3, ~5 s). 148 PV perdus en 18 s, soit 8.2 PV/s. À 800 PV et 47 PV/s infligés, le combat dure 18 s au lieu de 60 à 120 s.
- Mort : +500 $. Aucune réplique de mort n'est affichée (le dernier texte reste celui de la phase 3).
- Deuxième essai (soin forcé du joueur au-dessus de 100 PV) : même déroulé, mort du boss à 17 s.

## Scénario 5 : Mission 1 (`missionActuelle = 1` au départ ; objectif HUD lu dans `TexteObjectif`)

| Étape | Objectif HUD | Remarque |
|---|---|---|
| Départ | « Saute (Espace) » | Réplique du Maître du Jeu affichée. |
| Saut (étape forcée à ApresSaut) | « Va au sous-sol de Ti-Guy (magasin d'armes) » | Réplique « C'était un saut, ça? J'ai vu des nids-de-poule plus ambitieux. » |
| Magasin : `ouvrir()` puis `boutonAcheterPistolet()` | inchangé tant que le magasin est ouvert | Pistolet obtenu et équipé, 12 munitions, argent 50 (gratuit), `premierAchatFait` = true. |
| `fermer()` | « Essaie ton super-saut (Espace) : saute à 4 m de haut » | Super-saut débloqué. |
| Hauteur de super-saut simulée par réflexion | « Cours jusqu'au marqueur de la mission 2 » | Super-course débloquée. |
| Téléportation au marqueur M2 | « Prochaine mission : Fraude à la SAAQ (va au marqueur et appuie sur E) » | M1 terminée (`missionActuelle` = -1), réplique finale affichée, état Jeu, pas d'écran de victoire. |

## Scénario 6 : bugs cachés

| Zone | Type | Compteur | timeScale à +0.8 s | À +5 s | Position finale |
|---|---|---|---|---|---|
| Bug_MurFantome | TraverseUnMur | 0 à 1 | 0.4 | 1 | y = 2.1, normal |
| Bug_SousLaCarte | TombeSousLaCarte | 1 à 2 | 0.4 (joueur en chute à -18 m) | 1 | replacé en y = 2.4, (-734.3, 2.4, 434.7) |
| Bug_DivanVolant | ObjetQuiFlotte | 2 à 3 | 0.4 | 1 | y = 16.5, normal |
| Bug_FrigoClignotant | TextureQuiClignote | 3 à 4 | 0.4 | 1 | y = 23.1, normal |

Plaque_Egout_Louche : porte `TrouDansLaCarte` (pas `ZoneBugDecor`) : la capsule perd sa collision 1.2 s, le joueur tombe jusqu'à y = -50.9 (vitesse -40 m/s), traverse le déclencheur Bug_SousLaCarte (compteur 4 sur 4 atteint), puis est replacé à y = 2.4 en moins de 6 s. Pas de joueur perdu. Les répliques des bugs 2 à 4 n'apparaissaient pas dans les 5 s suivant chaque téléportation car `BoiteDialogue` les met en file (jusqu'à 8 s par réplique) : artefact de mes téléportations rapprochées, sans gravité.

## Scénario 7 : limites de carte

`COL_Limite_Est.001` : BoxCollider non déclencheur, centre (-884, 55, -10), 4 x 120 x 1250 m. Joueur placé 5 m à l'intérieur (x = -877), poussé à 8 m/s pendant 6 s : arrêté à 2.30 m du centre du mur (face du mur à 2.0 m, rayon de la capsule), position finale x = -881.7, y = 1.1, il ne passe pas et ne tombe pas.

## Scénario 8 : animations (homme et femme)

Pendant le jeu normal et après chaque action, tête entre 1.35 m (coup reçu) et 1.61 m, rotation X du modèle 0 degré, inclinaison 0 degré. Saut : tête jusqu'à 2.03 m (homme), clips Saut puis retour Idle en moins de 2 s, `AuSol` passe à false puis true, `VitesseVerticale` suit (1.9 puis -5.4). `TypeArme` suit l'arme équipée (0, 1, 2, 3), `Arme` vrai pour 2 et 3, clips Pistolet_Idle / Pistolet_Course pour le pistolet et le fusil, Idle normal pour le bâton. Marche et course : `DeplacementJoueur` réécrit la vitesse du Rigidbody à chaque tick, mon pilotage par vitesse n'a donc pas fait varier `Vitesse` (resté à 0.01 à 0.05). Test de remplacement : `SetFloat("Vitesse")` puis `Animator.Update` : Marche à 1.8, Course à 5.5, tête 1.53 à 1.57 m pour les deux modèles, jamais couché. Les vrais clips en course avec un joueur piloté au clavier restent à vérifier à la main.

## Bugs trouvés

1. Équilibrage (priorité haute) : mort du joueur immobile en 18 à 28 s au lieu de 35 à 60 s. Reproduction : scénario 2. Fichier : `IntelligenceEnnemi.cs`, `appliquerReglagesDuType()` (valeurs `degats`, `delaiEntreAttaques`, `degatsTir`, `delaiEntreTirs`).
2. Animation de mort coupée (cosmétique) : `Sante.mourir()` appelle `declencherDefaite` après 2 s et l'écran de fin met `timeScale = 0`. À +4 s la tête du joueur est encore à 1.10 m (clip Mort_Avant), le personnage reste figé agenouillé sous l'écran « T'ES MORT » (capture `ag2_s8_mort.png`). Fichiers : `Sante.cs` (Invoke 2 s), `EcranFin.cs` ou `GestionnaireJeu.defaite()` (timeScale 0). Correction : Animator du joueur en `AnimatorUpdateMode.UnscaledTime`, ou délai de 3.5 s.
3. Grand Cône sans réplique de mort. Fichier : `IntelligenceEnnemi.cs` (près de la ligne 1043, là où les répliques de phase sont dites) ou `GestionnaireMissions.ennemiElimine`.
4. Combat trop court contre le boss (voir recommandations) : 18 s au lieu de 60 à 120 s.
5. Remarque sur la spec : la plaque d'égout n'est pas comptée dans les bugs « trouvés » (4 sur 4 sans elle), elle déclenche le bug Bug_SousLaCarte. Pas bloquant.
6. Remarque : la réplique du Maître du Jeu pour le super-saut n'était pas visible juste après l'étape (la file d'attente affichait encore le texte de Ti-Guy). La file de `BoiteDialogue` retarde les répliques de plusieurs secondes quand plusieurs arrivent ensemble (tutoriel du magasin).

## Recommandations d'équilibrage chiffrées

Cible 35 à 60 s au centre de M1 (m = 0.8, la valeur de départ). Mesure actuelle : 27.6 s, soit une perte de 5.4 PV/s. Il faut diviser le DPS par ~1.7 (viser ~3.2 PV/s).

| Fichier / fonction | Valeur | Actuel | Proposé | Effet |
|---|---|---|---|---|
| `IntelligenceEnnemi.cs`, cône tueur | `degats` | 5 | 4 | DPS cône x0.8 |
| `IntelligenceEnnemi.cs`, cône tueur | `delaiEntreAttaques` | 2.2 s | 2.8 s | DPS cône x0.79 (total x0.63) |
| `IntelligenceEnnemi.cs`, inspecteur | `degatsTir` (ou `degats`) | 7 | 5 | DPS x0.71 |
| `IntelligenceEnnemi.cs`, inspecteur | `delaiEntreTirs` (ou `delaiEntreAttaques`) | 2.8 s | 3.6 s | DPS x0.78 (total x0.55) |

Résultat attendu : groupe de départ tué à environ 27.6 / 0.58 = 48 s à m = 0.8, 36 s à m = 1.0, 31 s à m = 1.2 (la formule en m au carré reste valable). Si on veut garder 35 s au minimum à 1.2, ne baisser que les inspecteurs et laisser les cônes à 4 dégâts / 2.5 s.

- Col bleu (25 dégâts / 3 s) : bien réglé. 22.8 s pour tuer un joueur immobile à m = 1, 4.5 s pour le tuer au pistolet. Garder.
- Déneigeur : 38.8 s à m = 1, correct. Garder.
- Cône seul (81.6 s) et inspecteur seul (83.2 s) : cohérents avec les cibles du document, garder.
- Grand Cône : `vieMaximumType` du boss 800 à 2400 (combat d'environ 45 à 55 s de tir continu, réellement 60 à 100 s avec rechargement et esquives). Pour garder la perte de PV entre 50 et 100 sur un combat 3 fois plus long : mêlée phase 1 de 20 à 14, phase 2 de 24 à 16, phase 3 de 30 à 20, charge de 39 à 28, délais de tir inchangés. Avec cette baisse, 8.2 PV/s deviennent environ 4.5 PV/s pour un joueur immobile (mort en ~33 s), ce qui laisse une marge pour le joueur qui esquive.
- Pistolet (20 dégâts, 0.25 s, 12 balles) : en l'état, 56 dégâts par seconde effectifs rendent le pistolet trop fort contre tous les types sauf le boss. Si le boss n'est pas modifié, passer les dégâts du pistolet de 20 à 12.
- `GestionnaireAttaques.nombreMaximumAttaquants` à 2 : respecté (jamais 3 en 40 échantillons).

## Ressenti de jouabilité

- Menus : cohérents avec la DA Saints Row, boutons lisibles, pause et fin de partie fiables. Seule la mort est visuellement bâclée (modèle figé à genoux).
- Début de partie : très bien guidé (objectif HUD, portrait du Maître du Jeu, mini-carte). Le sol de la zone de départ est gris uni, un peu vide.
- Combat de groupe : les 2 cônes qui frappent et les inspecteurs qui tirent de loin donnent des fenêtres d'esquive, mais le rythme est dense : 8 PV toutes les 1.5 s sans bouger, sans pouvoir réagir. Pour un joueur qui frappe, le groupe de départ tombe vite (le pistolet tue un cône en 0.6 s).
- Les ennemis ne bloquent jamais l'accès : jamais plus de 2 attaquants simultanés, les autres orbitent.
- Grand Cône : les phases sont lisibles, les répliques sont drôles, mais le combat est trop court et le boss ne bouge plus une fois à 3.5 m. La charge de la phase 3 n'a pas pu être observée sur un joueur immobile : à valider à la main.
- Tests non faits : course au clavier, souris et caméra, esquive réelle des attaques annoncées, charge du déneigeur et du boss, coups de poing et de bâton (combat au corps à corps avec le vrai code de `CombatJoueur`) car le clavier et la souris ne sont pas simulables. Les dégâts du joueur ont été appliqués par `Sante.recevoirDegats`, pas par des raycasts de tir.
