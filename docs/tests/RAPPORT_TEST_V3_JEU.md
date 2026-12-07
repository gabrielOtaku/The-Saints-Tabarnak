# Rapport de test V3 (jeu en mode Play, agent de test 2)

Méthode : Unity 6000.6.5f1, mode Play via la CLI, pilotage par `script eval` (réflexion sur les champs privés, téléportation du Rigidbody, appels de méthodes publiques). Rien dans Assets/ ni la scène modifié, scène non sauvegardée, Play arrêté à la fin. Scripts de test : `D:\JeuxVideo\Labs\SaintsTabarnak\export\tests_agent\v3*.ps1 / v3_*.cs` (journaux v3_b2_run2.txt, v3_i_log.txt, v3_l_log.txt, v3_l4_log.txt). Captures : `C:\Users\theKi\Documents\SaintsTabarnak\_transfert\ag2_v3_*.png`.

## Résultats

| # | Point | Verdict |
|---|---|---|
| 1 | Démarrage | OK |
| 2 | Mission 1, cônes du sous-sol | PROBLÈME BLOQUANT (soft-lock) |
| 3 | Magasin | OK |
| 4 | Armes | OK |
| 5 | Pouvoirs | OK |
| 6 | Élite | OK à la limite (25 s) + PROBLÈME casque |
| 7 | Patrouilles de rue | OK |
| 8 | Captures | OK (course, devanture, balise) |

### 1. Démarrage : OK
Console : aucune exception ni erreur de jeu (seules traces : erreurs de la CLI pour mes captures, et warnings « Failed to create agent » causés par mes propres instanciations hors NavMesh). Au menu : état Menu, timeScale 0, Modele_Homme avec rotation X/Z = 0, sommet des SkinnedMeshRenderer à 1.84 m au-dessus de la position : debout. Après `boutonDemarrer` + `boutonHomme` : état Jeu, 1 réplique affichée (« Numéro 666… guichet 3. ») + 3 en file (Évidemment. / Votre dossier est complet… / Ton formulaire a planté…) = 4 répliques SAAQ. Reconfirmé sur 3 démarrages.

### 2. Mission 1 : PROBLÈME BLOQUANT
Ce qui marche : le générateur (enfant de MagasinArmes) a `nombreTotalAFaireApparaitre = 10`, `nombreMaximum = 4`, 4 points d'apparition tous dans le trigger du magasin (x -726.2..-719.5, z 387..393). Jamais plus de 4 vivants (max mesuré 4), 10 apparus au total, objectif « (n/10) » à jour, passage à ApresLiberation à 10/10 (log `v3_b2_run2.txt`).
**Bug** : la majorité des cônes apparaissent sur une couche NavMesh isolée à y = 6.6-6.7 (au-dessus du plancher à y = 3.2-3.8 de la devanture). Ils y restent figés en état Poursuite (agent : `PathPartial`, `pathPending`, vitesse 0), ne bougent jamais et ne meurent jamais. Mesures : 7 cônes sur 8 apparus dans une série sont sur cette couche ; 4 de ces cônes bloqués = 4 vivants = le générateur n'en crée plus, donc le joueur ne peut jamais atteindre 10 (observé : 2/10 après 120 s, puis plus rien). Les cônes sur le plancher (y 3.8) atteignent bien le joueur dans la rue (NavMesh OK, `PathComplete`, tués à < 2.5 m par mon script).
Cause : `GenerateurEnnemis.cs:348` `NavMesh.SamplePosition(positionSouhaitee + decalage, out impact, rayonRecherchePosition (5 m), AllAreas)` choisit le point NavMesh le plus proche en 3D : le plancher de la devanture est troué (grille 1 m : beaucoup de cellules n'ont que la couche y 6.6, calculée sur un toit/plafond du modèle) et le décalage horizontal aléatoire de 1.5 m + le rayon de 5 m renvoient la couche haute.
Correction (une ligne) : après SamplePosition, rejeter le point si `Mathf.Abs(impact.position.y - positionSouhaitee.y) > 1.5f` (réessayer avec décalage 0) et/ou `NavMesh.CalculatePath(impact.position, joueur, ...)` doit être `PathComplete`. Corriger aussi le bake : exclure le toit/plafond de la devanture (y 6.6) du NavMesh (ou NavMeshModifier area « Not Walkable »).
Autre constat : **la zone de départ du joueur (z >= ~417-421 autour de x -724) est une île NavMesh** non reliée à la rue : tous les chemins depuis la rue s'arrêtent à (-732.1, 2.7, 419.6), à 7 m du point de départ (-724.8, 2.85, 426.7). Un ennemi ne peut pas atteindre le joueur tant qu'il reste dans cette zone (marqueur M1 à (-728.75, 2.77, 426.69), M2 à (-748.9, 2.1, 439.8)). Sans conséquence si le joueur doit marcher jusqu'à la rue avant le sous-sol, mais les cônes ne peuvent pas rejoindre le joueur à l'apparition. Correction : relier l'île (bake : réduire `agent radius`/`step`, ou ajouter un NavMeshLink) ; à vérifier aussi aux marches de la devanture que je n'ai pas isolées visuellement (la couche y 3.7 est reliée à la rue : PathComplete depuis tous les points du plancher).

### 3. Magasin : OK
Joueur téléporté dans le trigger : `joueurDansLaZone = true`. 7 armes en vente (Bâton 150, Pelle 250, Pistolet 0 au premier achat puis 300, Fusil 900, Mitraillette 1400, Lance-cônes 2000, Slush 1600). `ouvrir()` : panneau actif, interfaceOuverte. Achats avec Portefeuille : montants débités exacts (5000 → 4850 → 4600 → 4600 pistolet gratuit → 3700 → 2300 → 300), arme ajoutée et équipée. Slush refusé avec 300 $ (argent insuffisant, pas de débit). `fermer()` OK.

### 4. Armes : OK
8/8 `modelesArmes` non nuls ; à chaque `equiperArme` un seul modèle actif, parenté `hand_r`, TypeArme animateur 1/1/1/2/3/3/3/3. Dégâts (appel des méthodes privées de CombatJoueur par réflexion, cible CapsuleCollider cône à 6 m) : pistolet 20 ; mitraillette 5 tirs = 45 (9 par balle) ; fusil 1 tir à 6 m = 12 (1 plomb sur 6 touche, dispersion 8°, normal) ; bâton 35, batte-saumon 22, pelle 55 ; lance-cônes : explosion 60 à 0.5 / 1.5 / 2.6 m, 0 à 3.4 m (rayon 3 m OK), tir réel d'un cône sur cible à 8 m = 60 ; slush : 4 dégâts/tick, vitesse agent 3.5 → 1.4 (x0.4) pendant ~2.0 s puis retour à 3.5 ; pelle : recul de ~1.2-1.4 m. (Non testés : entrée clavier/souris réelle.)

### 5. Pouvoirs : OK
`debloquerSuperSaut()` : AnnoncePouvoir affiche « SUPER-SAUT DÉBLOQUÉ » (alpha 1, bandeau actif) ; `debloquerSuperVitesse()` : « SUPER-COURSE DÉBLOQUÉE ». HaloPouvoir présent (lumière + particules). Hauteur de saut (relâche d'Espace simulée : `espaceEnfonce = true` + `chargeSuperSaut` réglé, la vraie logique de lireSaut/sauter applique ensuite) : charge 0 % = 1.15 m (saut normal, voulu : `if (chargeSuperSaut > 0f)` dans DeplacementJoueur.cs ~l.335), 1 % = 3.03 m, 50 % = 8.37 m, 100 % = 13.83 m. Attendu 3-14 m : OK (le 0 % exact est le saut normal de 1.2 m).

### 6. Élite : OK limite + PROBLÈME casque
Temps de mort d'un joueur immobile (150 PV, m = 1.0, élite à 10 m, PV du joueur remis à fond à chaque échantillon et dégâts cumulés) : 25.2 s, 24.9 s, 25.1 s (cible >= 25 s : à la limite, précision ±0.5 s ; inclut 5 s de `delaiAvantPremiereAttaque` + approche). Renforts : à 47 % (210/450 PV) `renfortsAppeles = true` et 2 cônes apparaissent (N = 3) : OK. PV max de l'élite 450 (fixé au Start de l'IA : si l'IA est désactivée il reste à 100).
**Casque-cône : mal placé.** Gros plan (`ag2_v3_elite_gros_plan.png`) : le casque (Casque_Cone, enfant du bone head, renderer actif, matériau Casque_Cone_Plastique_Orange) apparaît comme un anneau orange/noir DERRIÈRE la tête, pas posé dessus. Mesure en course : os head y 4.51, centre du casque y 4.54 / z +0.30 derrière la tête, sommet du corps y 4.89 : il devrait être centré vers y 5.0. Cause : `Editor/SaintsGameplay.cs:252` place le casque à `tete.position + Vector3.up * 0.1f` dans la pose du prefab (os de la tête non orientés comme en animation), le décalage local est donc mal orienté une fois animé. Correction : script LateUpdate sur le casque (position = head.position + Vector3.up * 0.5f, rotation = Quaternion.identity) ou recalculer la position locale avec l'orientation réelle du squelette.
Note : hors caméra, les humanoïdes ennemis (culling Animator) apparaissent couchés (hauteur 0.55 m) ; ce n'est pas un bug, ils se redressent dès qu'ils sont visibles.

### 7. Patrouilles de rue : OK
Hors mission (`missionActuelle = -1`, nécessaire : avec la M1 active et son marqueur à < 80 m, aucun ennemi n'apparaît, c'est voulu), Generateur_Rue (prefabs cône + déneigeur) crée 2 ennemis (cible 2-3) en ~3-6 s. Distances à la première observation : 49.5 m et 37.2 m ; après téléportation à 120 m : 45.1 m ; distance minimale jamais observée 32.5 m (< 25 m : jamais). Les ennemis éloignés > 110 m sont recyclés.

### 8. Captures : OK
- Joueur en course : `ag2_v3_joueur_course.png` (clip Course, vitesse 5.5, jambes normales, aucune jambe tordue ; le Modele_Homme tient la batte-saumon).
- Devanture de Ti-Guy : `ag2_v3_devanture.png` (petite façade en brique, auvent rayé violet/orange, enseigne « SOUS-SOL À TI-GUY RADIO • ARMURERIE », marches) : propre.
- Balise de mission vue de loin : `ag2_v3_balise_loin.png` (balise M2 à ~45 m : colonne fine orange/crème LUMINEUSE, pas noire ; matériau M_BaliseMission HDRP/Unlit base (1, 0.55, 0.1), émissif (3, 0.8, 0)). La balise est très fine (0.6 m x 40 m) : lisible mais discrète de loin. Les LumiereBalise sont `enabled = false` au départ (intensité animée 47 à 30000).
- Autres : `ag2_v3_elite_casque.png` (élite à 4-5 m, vue du jeu), `ag2_v3_elite_gros_plan.png`.

## Pistes pour la suite
1. (Bloquant) Filtrer en hauteur les points d'apparition du générateur du sous-sol (y +-1.5 m) et retirer la couche NavMesh y 6.6 de la devanture.
2. Corriger le placement du casque de l'élite (LateUpdate world-up).
3. Relier l'île NavMesh de la zone de départ à la rue.
4. Élite à 25 s pile : ajouter un peu de marge (ex. `delaiEntreAttaques` 2.6 → 2.8 s).
