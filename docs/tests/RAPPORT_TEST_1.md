# RAPPORT TEST 1 - The Saints of Tabarnak (pré-compilation Unity 6000.6)

## Méthode
- Lecture complète des 36 fichiers runtime (Scripts/) et des constructeurs d'éditeur (vérifications croisées).
- Compilation réelle : SDK dotnet 8 (csc Roslyn) installé, tous les .cs de Scripts/ compilés contre des stubs UnityEngine / UI / TMPro / AI / Audio / SceneManagement / Cinemachine écrits à la main (/tmp/stubs/Unity.cs).
  Résultat : 0 erreur, donc aucun appel inter-fichiers cassé (méthodes, champs, types, enums dupliqués, accolades, using).
  Limite : les stubs reflètent ma connaissance de l'API Unity, pas les vrais assemblies. Les signatures Unity ont été recoupées avec la doc 6000.6 (Context7) pour les points douteux.
- Editor/ : non compilé (trop d'API UnityEditor). Revue manuelle + vérification de tous les noms `FindProperty` / `definirChamp` / champs publics assignés : tous existent avec le bon type.
- Cours PDF : conventions retenues = ancien Input Manager, Rigidbody.linearVelocity, GetComponent/FindGameObjectWithTag, [Header]/[SerializeField]/[Range], coroutine simple.

## BLOQUANT (compilation)
Aucun trouvé.
Avertissements Unity 6000.6 (obsolètes, ne bloquent pas) :
- `FindFirstObjectByType` est obsolète en 6000.6 (remplacé par `FindAnyObjectByType`) : GestionnaireJeu.cs:41,45,49 ; MenuPrincipal.cs:234 ; TelephoneMenu.cs:228,283 ; GestionnaireGlitch.cs:175 ; GestionnaireMissions.cs:364. Correctif : remplacer par `FindAnyObjectByType<T>(...)` (même signature).
- `FindObjectsByType(..., FindObjectsSortMode.None)` obsolète : IntelligenceEnnemi.cs:978 ; ZoneBugDecor.cs:374 ; Editor/SaintsInterface.cs:21 ; ConstructeurCarte.cs:210 ; SaintsCaptures.cs:138,537. Correctif : `FindObjectsByType<T>()` ou `FindObjectsByType<T>(FindObjectsInactive.Include)` (sans SortMode).
- Si le projet est réellement en 6000.6 et que ces avertissements gênent, c'est cosmétique ; sinon rien à faire.

## BUG
1. **Échap double gestion (non déterministe)** - Armes/MagasinArmes.cs:94. Le magasin teste `Input.GetKeyDown(Escape)` ET GestionnaireJeu.Update le teste. Si MagasinArmes.Update passe avant, `fermer()` remet interfaceOuverte à false, puis GestionnaireJeu voit Échap sans interface ouverte et met le jeu en PAUSE : une seule touche ferme le magasin ET ouvre le menu pause (ordre d'exécution aléatoire). Correctif : ne garder que `bool jeuEnPause = ...; if (jeuEnPause) { fermer(); }` ligne 94 ; GestionnaireJeu.fermerLesInterfaces() ferme déjà le magasin.
2. **Roue des armes + Échap** - Armes/RoueDesArmes.cs:450-470. Échap pendant la roue appelle GestionnaireJeu.fermerLesInterfaces() -> interfaceOuverte=false et curseur reverrouillé, mais la roue reste ouverte et le ralenti (timeScale 0.25) continue tant que Q est maintenu : le joueur bouge et tire pendant la roue. Correctif : au début de `gererRoueOuverte()` ajouter `if (GestionnaireJeu.instance != null && !GestionnaireJeu.instance.interfaceOuverte) { fermerRoue(); return; }` (ne pas lire Échap ici pour éviter le bug 1).
3. **Paramètres Animator absents sur certains contrôleurs** - Commun/Sante.cs:482 et :522-523. `SetTrigger("Touche")`, `SetInteger("TypeMort")` sont envoyés à n'importe quel Animator ; si le contrôleur d'un ennemi (zombie, inspecteur, col bleu) n'a pas ces paramètres, Unity écrit un avertissement à chaque appel (pas de plantage). Correctif : même technique que IntelligenceEnnemi.trouverParametresDeLAnimateur (tester l'existence), ou vérifier que SaintsAnimateurs ajoute `TypeMort` à tous les contrôleurs ennemis.
4. **Fire1 inclut Ctrl gauche** - Joueur/CombatJoueur.cs:599,606,710,714 : dans l'Input Manager par défaut, "Fire1" = clic gauche OU Ctrl gauche. Pas un bug en soi (Ctrl n'est pas utilisé ailleurs), à savoir.
5. **Frames avant la sélection** - Jeu/EffetBoutonSaints.cs:622 : `dernierePositionSouris` démarre à zéro, donc au premier frame la souris est "bougée" et peut sélectionner le bouton survolé. Sans conséquence.
Vérifiés OK (pas de bug) : Time.timeScale restauré (GestionnaireJeu.changerEtat, RoueDesArmes.fermerRoue sous condition Jeu, ZoneBugDecor.terminerCinematique sous condition Jeu, victoireApresDelai en temps réel) ; interfaceOuverte remis à false à chaque changerEtat, fermé à la mort/fin (le téléphone est fermé par changerEtat, le magasin par son test de pause, la roue par son test d'état) ; curseur : verrouillé seulement en Jeu ; références nulles testées partout ; scripts d'interface portés par des objets toujours actifs (Canvas "Interface", racine MiniCarte, racine BoiteDialogue, objet RoueDesArmes) donc pas d'auto-désactivation ; Escape en Fin -> retourAuMenu (rechargement de scène, retourVersMenuDemande) OK ; paramètres ouverts depuis le téléphone : Échap ferme d'abord les paramètres.
Conflits de touches : Q = RoueDesArmes seul ; Tab = TelephoneMenu seul ; 1-4 = SystemeArmes seul ; F et R = CombatJoueur seul ; M = MiniCarte (zoom, avec molette) seul ; F9 = GestionnaireGlitch seul ; Espace = DeplacementJoueur + lecture passive du tutoriel ; Shift = DeplacementJoueur seul ; E = MagasinArmes, DeclencheurMission, Clocher (conflit seulement si leurs zones se chevauchent : garder le magasin loin des marqueurs) ; Échap = GestionnaireJeu + MagasinArmes (bug 1).

## CONFORMITÉ
- Ancien Input Manager : OK partout (aucun UnityEngine.InputSystem).
- Niveau débutant : aucun LINQ, lambda, delegate/event, interface ni générique maison. Points un peu avancés : `[RuntimeInitializeOnLoadMethod]` + classe statique (Ennemis/GestionnaireAttaques.cs:13), `StringBuilder`/`Normalize`/`CharUnicodeInfo` (Missions/BoiteDialogue.cs:382-403, à simplifier avec un tableau de clés si le prof n'a pas vu ça), enum privé imbriqué (IntelligenceEnnemi.cs:10).
- Noms : aucun nom d'une lettre ni abréviation de type rb/ui/go/dt. Reste :
  - `PnjMission` (acronyme PNJ) : Monde/PnjMission.cs:3 (classe + fichier + commentaire). Correctif : renommer en `PersonnageMission`.
  - `largeurUV`, `hauteurUV`, `centreUV` : Jeu/MiniCarte.cs:122-125. Correctif : `largeurTexture`, `hauteurTexture`, `centreTexture`.
  - `InspecteurSAAQ` (TypeEnnemi) : nom propre, toléré.
  - `agent` (mot anglais) dans IntelligenceEnnemi.cs et AnimationCone.cs : renommer `agentNavigation` comme dans Sante.cs. `dernierePointsDeVie` (AnimationCone.cs:311) : `derniersPointsDeVie`.
- Méthodes Unity sans `private` : `void Awake/Start/Update/Reset/OnTrigger*/OnEnable/OnDisable` dans MiniCarte, BoiteDialogue, PersonnageParlant, GestionnaireMissions, DeclencheurMission, Clocher, ZoneBugDecor, PnjMission. Le prof écrit `void Start()` dans mainCharacter.cs donc accepté, mais la spec dit `private void` : à uniformiser si voulu.
- Commentaires : ratios 1/14 à 1/80 (voir tableau), tous sous ou près du seuil 1/15-1/20. Les plus denses : Portefeuille 2/34, PersonnageParlant 2/36, AnimationCone 10/236 (1/24), Sante 7/179. Commentaires évidents ou de champ à supprimer : Parametres.cs:304 ("Lue par CameraJoueur"), IntelligenceEnnemi.cs:16,20,30 (champs), GenerateurEnnemis.cs:76, Clocher.cs:86, GestionnaireMissions.cs:69, Missions/BoiteDialogue.cs:317, 543. Pas de `///` ni de bannière `// ----` dans Scripts/. Editor/SaintsGameplay.cs a des bannières `// ----------` (:134 etc.), toléré pour l'éditeur.
- Exigences menu/pause/paramètres/fin (SPEC_V2) : Démarrer OK ; choix homme/femme au premier Démarrer OK ; inversion Y (Parametres.inversionAxeY lu par CameraJoueur) OK ; 4 volumes via AudioMixer (SetFloat en dB, repli AudioListener) OK, mixer assigné par SaintsInterface.cs:80 ; Quitter OK (arrêt du mode Play dans l'éditeur) ; À propos = nom + règles + contrôles OK ; Échap = pause -> menu avec « Reprendre » OK ; fin = fenêtre + message -> bouton ou Échap -> menu OK. Contrôles listés dans À propos correspondent au code (Q, 1-4, R, F, E, Tab, Échap).
- Fichier hors spec : Editor/SaintsCaptures.cs (555 lignes) : outil de capture, non vérifié en détail.

## DÉTAIL
- Joueur/DeplacementJoueur.cs:210 : `Physics.SphereCastNonAlloc` existe encore en 6000.6 (doc vérifiée), pas d'avertissement connu.
- Jeu/GestionnaireGlitch.cs:560 : `animateur.Rebind()` remet tous les paramètres Animator à leur valeur par défaut ; OK car `AuSol` a défaut true dans SaintsAnimateurs.cs:115.
- Monde/ZoneBugDecor.cs:322-325 : `cameraBug.Priority.Value/.Enabled` valide seulement si `Priority` est un champ (c'est le cas dans Cinemachine 3) ; à surveiller si Unity signale CS1612.
- Ennemis/IntelligenceEnnemi.cs:1122 : OnDrawGizmosSelected écrit `recompense` en mode édition (inoffensif).
- Joueur/CombatJoueur.cs:621-642 : coups de poing et de pied partagent le même minuteur `tempsProchainCoup` (voulu, mais F pendant un poing est ignoré).

## Tableau par fichier (lignes, commentaires = lignes // seules, conforme)
| Fichier | Lignes | Comm. | Ratio | Conforme |
|---|---|---|---|---|
| Armes/MagasinArmes.cs | 480 | 4 | 1/120 | non (bug Échap l.94) |
| Armes/Portefeuille.cs | 34 | 2 | 1/17 | oui |
| Armes/RoueDesArmes.cs | 183 | 4 | 1/46 | non (bug Échap/roue) |
| Armes/SystemeArmes.cs | 339 | 6 | 1/56 | oui |
| Commun/Projectile.cs | 79 | 3 | 1/26 | oui |
| Commun/Sante.cs | 179 | 7 | 1/26 | oui (détail animator) |
| Ennemis/AnimationCone.cs | 236 | 10 | 1/24 | oui (noms agent) |
| Ennemis/GenerateurEnnemis.cs | 209 | 3 | 1/70 | oui |
| Ennemis/GestionnaireAttaques.cs | 61 | 3 | 1/20 | oui (attribut avancé) |
| Ennemis/IntelligenceEnnemi.cs | 1143 | 29 | 1/39 | oui (noms agent) |
| Jeu/AffichageJoueur.cs | 169 | 2 | 1/85 | oui |
| Jeu/EcranFin.cs | 89 | 1 | 1/89 | oui |
| Jeu/EffetBoutonSaints.cs | 79 | 2 | 1/40 | oui |
| Jeu/GestionnaireGlitch.cs | 311 | 4 | 1/78 | oui |
| Jeu/GestionnaireJeu.cs | 278 | 8 | 1/35 | oui |
| Jeu/GestionnaireMusique.cs | 187 | 5 | 1/37 | oui |
| Jeu/MenuPrincipal.cs | 366 | 10 | 1/37 | oui |
| Jeu/MiniCarte.cs | 229 | 5 | 1/46 | non (noms UV, void sans private) |
| Jeu/Parametres.cs | 133 | 4 | 1/33 | oui |
| Jeu/SelectionPersonnage.cs | 59 | 2 | 1/30 | oui |
| Jeu/TelephoneMenu.cs | 296 | 3 | 1/99 | oui |
| Joueur/CameraJoueur.cs | 63 | 3 | 1/21 | oui |
| Joueur/CombatJoueur.cs | 457 | 12 | 1/38 | oui |
| Joueur/DeplacementJoueur.cs | 351 | 14 | 1/25 | oui |
| Missions/BoiteDialogue.cs | 333 | 13 | 1/26 | non (StringBuilder/Normalize, void sans private) |
| Missions/Clocher.cs | 139 | 3 | 1/46 | oui (void sans private) |
| Missions/DeclencheurMission.cs | 78 | 1 | 1/78 | oui (void sans private) |
| Missions/GestionnaireMissions.cs | 603 | 10 | 1/60 | oui (void sans private) |
| Missions/PersonnageParlant.cs | 36 | 2 | 1/18 | oui |
| Monde/PnjMission.cs | 117 | 2 | 1/58 | non (nom PNJ) |
| Monde/ZoneBugDecor.cs | 221 | 2 | 1/110 | oui (void sans private) |
| Editor/ConstructeurArmes.cs | 249 | 3 | - | oui (souple) |
| Editor/ConstructeurCarte.cs | 503 | 5 | - | oui |
| Editor/OutilsInterface.cs | 168 | 5 | - | oui |
| Editor/SaintsAnimateurs.cs | 591 | 16 | - | oui |
| Editor/SaintsCaptures.cs | 555 | 4 | - | non vérifié en détail |
| Editor/SaintsGameplay.cs | 521 | 21 | - | oui (bannières tolérées) |
| Editor/SaintsInterface.cs | 565 | 18 | - | oui |
