# Rapport test 1 (relecture statique) - lot V3

Portée : Scripts/ et Editor/ (copie conteneur). Aucun fichier de code modifié. Pas de compilation Unity : vérifications par relecture et par recoupement automatique (appels entre classes, champs, touches, paramètres Animator).

## Bugs d'intégration

| # | Fichier:ligne | Problème | Gravité | Correction |
|---|---|---|---|---|
| 1 | Missions/GestionnaireMissions.cs:298-339, 341-362 ; Commun/Sante.cs:150-153 ; Ennemis/GenerateurEnnemis.cs:94,338 ; Editor/SaintsMonde.cs:427-444 | Tout ennemi qui meurt appelle `ennemiElimine`, y compris les ennemis du `Generateur_Rue` (patrouille de rue). M2-M5 : compteur faussé (un cône de rue tué à 100 m compte). M1 étape Libération : n'importe quel ennemi compte pour les 10 cônes. `missionProcheDuJoueur` ne retire pas les ennemis de rue déjà vivants quand la mission démarre. M6 filtre seulement par type. | bloquant | Ajouter `public bool estEnnemiDeRue` dans IntelligenceEnnemi, mis à true par `creerEnnemiAvecPrefab` quand `modePatrouilleDeRue`; au début de `ennemiElimine`, ignorer si vrai. |
| 2 | Commun/Sante.cs:155-158 + Ennemis/IntelligenceEnnemi.cs:312-316, 1148-1158 | `mourirEnnemi` met `intelligenceEnnemi.enabled = false` immédiatement : `Update` ne tourne plus, donc `gererMort()` n'est jamais appelée. La réplique de mort du Grand Cône (ligne 1157 « prends un numéro ») n'est jamais dite. | important | Dire la réplique dans une méthode publique appelée par Sante avant de désactiver, ou ne pas désactiver le script (`estActif = false`). |
| 3 | Editor/SaintsGameplay.cs:455-456, 488-502 + GenerateurEnnemis.cs:309 | M4 et M5 : `creerEnnemi` tire le prefab au hasard, l'Élite (450 PV) est dans la liste sans limite : jusqu'à 4 élites en même temps, et les renforts de l'élite (IntelligenceEnnemi.cs:996-1005) peuvent en refaire. | important | Limiter à 1 élite vivant par générateur (ou le faire apparaître une seule fois, comme le boss M6). |
| 4 | Editor/SaintsGameplay.cs:459 + Missions/GestionnaireMissions.cs:70, 436-450 | Les clochers M3 « SuperSaut » et M4 « SuperVitesse » donnent des pouvoirs déjà obtenus dans le tutoriel M1 (lignes 602, 638). Récompense nulle, mais la réplique « Nouveau pouvoir débloqué » est dite quand même. | important | Remplacer par d'autres récompenses (vie max, argent) ou adapter la réplique. |
| 5 | Ennemis/GestionnaireAttaques.cs:13-18 | `[RuntimeInitializeOnLoadMethod]` ne s'exécute qu'au lancement du jeu, pas au rechargement de scène (`retourAuMenu`). `multiplicateurDifficulte` garde la valeur de la dernière mission (jusqu'à 1.2) jusqu'au début de M1. | important (faible) | `GestionnaireAttaques.multiplicateurDifficulte = 1f;` dans `GestionnaireMissions.Awake` et retirer l'attribut. |
| 6 | Armes/RoueDesArmes.cs:50-61 ; Jeu/TelephoneMenu.cs:58-73 ; Commun/Sante.cs:131 | La roue et le téléphone s'ouvrent même si le joueur est mort. Roue ouverte = `timeScale` 0.25, et `Invoke("declencherDefaite", 3.5f)` suit le temps ralenti : défaite après ~14 s. | important | Ajouter le test `santeJoueur.estMort` dans les deux `entreeAutorisee`. |
| 7 | Armes/RoueDesArmes.cs:73,191 ; Monde/ZoneBugDecor.cs:100,119 | Trois scripts écrivent `Time.timeScale` : la fin d'une cinématique de bug remet 1.0 pendant que la roue est ouverte, et la fermeture de la roue remet 1 pendant une cinématique. | style/faible | Ne rien changer si `GestionnaireJeu.interfaceOuverte` ; ou refuser d'ouvrir la roue pendant une cinématique. |
| 8 | Joueur/DeplacementJoueur.cs:187 | Le `return` sur `timeScale == 0` passe avant le bloc de réinitialisation (205) : pause en pleine charge de super-saut, `espaceEnfonce` reste vrai, saut parasite à la reprise. | faible | Appeler `annulerCharge()` quand l'état n'est plus `Jeu`. |
| 9 | Jeu/MenuPrincipal.cs:361 | Texte des contrôles : « 1 à 4 : choisir une arme » (ancienne numérotation). Maintenant 1 à 8. Manque aussi « M + molette : zoom carte » et « maintenir Espace : super-saut ». | faible (visible) | Corriger le texte. |
| 10 | Ennemis/RepliqueEnnemi.cs:32-63 | Spec V3 demande réplique « au coup reçu » : non implémenté (détection, combat aléatoire, mort seulement). | faible | Comparer `sante.pointsDeVieActuels` à la valeur précédente et dire une réplique. |
| 11 | Commun/Sante.cs:130 | Commentaire « 2 secondes » mais `Invoke(..., 3.5f)`. | style | Aligner. |

### Vérifié sans problème
- Échap : lu uniquement par GestionnaireJeu (Magasin, Téléphone, Roue se ferment via `interfaceOuverte`). Q : RoueDesArmes seul. Tab : TelephoneMenu seul. Chiffres 1-8 : SystemeArmes seul. Molette : SystemeArmes (si M relâchée) et MiniCarte (si M tenue), les deux bloqués si `interfaceOuverte`. E : Magasin / DeclencheurMission / Clocher, zones distinctes et même garde `interfaceOuverte`.
- `TypeArme` : aucune ancienne numérotation (0-3) en C#. Les conditions Animator (SaintsAnimateurs.cs:156-185, 420-436) sont bien en 0 mains nues / 1 mêlée / 2 pistolet / 3 arme longue. Index magasin 2..8 et roue 0..8 cohérents avec l'enum.
- Paramètres Animator utilisés par le code tous créés par SaintsAnimateurs.cs:112-127.
- Appels de méthodes entre classes (`X.instance.m()`, champs typés) : aucune méthode ou champ manquant trouvé.
- Champs assignés par éditeur : MagasinArmes, RoueDesArmes, AnnoncePouvoir, SelectionPersonnage, SystemeArmes, Portefeuille, TelephoneMenu sont tous câblés (SaintsMonde.cs:172-176, ConstructeurArmes, ConstructeurAnnonce, SaintsInterface.cs:100).
- Réinitialisation au redémarrage : rechargement de scène, singletons réassignés dans Awake, ZoneBugDecor recompte à Start. Seul point restant : n°5.
- timeScale 0 : AnnoncePouvoir, HaloPouvoir, TelephoneMenu, BoiteDialogue, GestionnaireMusique utilisent le temps non mis à l'échelle ; Animator du joueur en `UnscaledTime` pendant Menu/Fin.

## Style (règles du prof)

Rien trouvé : lambdas, `=>`, LINQ, `var`, `?.`, `??`, events/delegates/Action, interfaces, variables d'une lettre ou acronymes (recherche automatique sur tous les fichiers). `AddListener(methode)` est sans lambda (acceptable).

### Commentaires en trop (dans le corps des fonctions, ou multi-lignes)
- Joueur/DeplacementJoueur.cs : 121, 462, 469 ; en-tête 2 lignes 3-4 ; 712 et 723 (« Appelée par la mission 1 » sur fonctions simples)
- Joueur/CombatJoueur.cs : 154, 263, 332, 403, 687
- Joueur/CameraJoueur.cs : 39
- Armes/SystemeArmes.cs : 109 ; Armes/MagasinArmes.cs : 112 ; Armes/RoueDesArmes.cs : 83 (+ en-tête 5-6) ; Armes/RalentissementSlush.cs : 51 (+ en-tête 4-5)
- Commun/Projectile.cs : 24 ; Commun/Sante.cs : 22, 105, 130, 170
- Ennemis/GenerateurEnnemis.cs : 341
- Ennemis/IntelligenceEnnemi.cs : 146, 270, 486, 590, 613, 686, 732, 790, 825, 935
- Missions/GestionnaireMissions.cs : 309, 333, 536, 655
- Jeu/MenuPrincipal.cs : 79 ; Jeu/GestionnaireJeu.cs : 75, 206 ; Jeu/GestionnaireGlitch.cs : 164
- Editor/ConstructeurArmes.cs : 173 (+ en-tête 7-8) ; Editor/SaintsMonde.cs : 508 (+ en-tête 1-2)
- Editor/SaintsGameplay.cs : 54, 159, 171, 323, 342, 377, 449, 476, 484, 511 ; commentaires en fin de ligne 207 et 358 ; en-tête 1-3

### Constructions à simplifier (niveau débutant)
- Opérateur ternaire `? :` : HaloPouvoir:69, SelectionPersonnage:34, TelephoneMenu:126,267, MenuPrincipal:105,300, RepliqueEnnemi:51, IntelligenceEnnemi:114,642,780,1143, DeplacementJoueur:413,417, ConstructeurArmes:227-228, SaintsMonde:175,176,196,238,239,375,380,423, SaintsGameplay:63,110,192,267,501,502,508.
- Attributs avancés : RalentissementSlush.cs:6 `[DefaultExecutionOrder(500)]` ; GestionnaireAttaques.cs:13 `[RuntimeInitializeOnLoadMethod]` (voir bug 5).
- Générique maison `recuperer<T>() where T : Component` : SaintsGameplay.cs:67 et SaintsMonde.cs:35 (SPEC_COMMUNE interdit les génériques maison). Aussi réflexion (`System.Reflection`, SaintsGameplay.cs:6, ~179), tableaux de tableaux `TypeEnnemi[][]` (450), `new[] { ... }`, `out RaycastHit touche` en ligne (SaintsMonde.cs:54, 264).
- `Invoke("nom", delai)` par chaîne : Sante.cs:131, ProjectileCone.cs:15 (acceptable, cours).
