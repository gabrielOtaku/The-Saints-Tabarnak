# RAPPORT TEST V4 (en jeu, Unity 6000.6.5f1) - 2026-12-07

Methode : partie demarree via MenuPrincipal, echantillonneur EditorApplication.update (log par tick ~36 Hz), coups/tirs declenches par reflexion (les Input ne sont pas simulables). Scripts : D:\JeuxVideo\Labs\SaintsTabarnak\export\tests_agent\v4_*.cs / v4_*.ps1. Mode Play arrete a la fin, scene non modifiee (isDirty=False).

## 1. Melee - OK (1 reserve) 
| Coup | att (estEnTrainDAttaquer) | etat d'attaque seul (entree->debut sortie) | declenchement -> retour Locomotion |
|---|---|---|---|
| Poing | 0.44 s | 0.37 s | 0.63 s |
| Pied | 0.60 s | ~0.47 s | 0.79 s |
| Batte-saumon | 0.55 s | ~0.38 s | 0.75 s |
| Baton hockey | 0.58 s | ~0.44 s | 0.76 s |
| Pelle | 0.83 s | ~0.52 s | 0.78 s |
Cibles poing 0.45 / pied 0.6 / batte 0.6 : atteintes cote verrou de mouvement (0.44 / 0.60 / 0.55). La pose complete (blends inclus) depasse le verrou de 0.2 a 0.3 s (poing/pied/batte/baton) : le joueur retrouve 100 % de vitesse pendant le retour a Locomotion (visuel OK, pas de glissade mesuree). Vitesse reelle a 12 % non mesuree (pas d'entree clavier simulable) ; code verifie : DeplacementJoueur.cs:291-293 (x facteurRalentiAttaque 0.12) et :446 (pas de rotation).
Bug "batte se declenche toute seule en courant" : spam 5 clics en 0.3 s (t=0.105/0.178/0.235/0.293/0.350) -> 1 accepte, 4 refuses (CombatJoueur.cs:221 cooldown), 1 seule entree dans Baton_Frappe, triggers Frappe/Pied a False des 0.15 s, aucun rejeu 1.5-4 s apres. NON REPRODUIT par le code.
  Cause probable cote utilisateur : ProjectSettings/InputManager.asset:45 -> Fire1 = "left ctrl" (+ mouse 0). CombatJoueur.cs:174/181 utilise Input.GetButtonDown("Fire1") : appuyer sur Ctrl (courir/accroupir par reflexe) frappe. Correction : retirer left ctrl de Fire1 (positiveButton vide, garder mouse 0).

## 2. Armes a feu - OK
- Pistolet : 1 TraceurBalle, depart canon (-715.41,4.36,398.09) -> tete finale (-721.65,4.10,393.63) = dernierPointVise ; Impact cree a l'arrivee ; PV cible 5000->4980 ; marqueur X blanc (FFFFFF) immediat ; source joueur isPlaying 0.75 s au tir + son monde (Son_*) a la touche.
- Fusil : 6 TraceurBalle (depart commun (-715.38,4.18,397.75), 6 arrivees distinctes), 6 Impact, son tir 0.7 s ; a 8 m 0/6 plombs touchent un cone 0.84x1.12x0.9 m (ecart reticule 166 px) ; a 1.5 m : touche (PV -12), marqueur X, son de touche.
- Mitraillette (2 s continu) : traceurs 1->12 simultanes, jusqu'a 22 Impact, sons en continu, X blanc puis ROUGE FF3340 a l'elimination du cone (30 PV).
- Elimination au pistolet : PV 0, estMort=True, marqueur rouge FF3340.
- Recharge : AudioSource joueur isPlaying 0.93 s. Chargeur vide (munitions=0, reserve=0, peutRecharger=False) : clic joue 0.25 s.
- Lance-cones : son de tir 0.45 s ; explosion -> Son_* monde (2 sources) + marqueur X sur le cone touche.
- Canon a slush : placerJetDeSlush -> sourceDuSlush (2e AudioSource) isPlaying pendant 3 s ; arreterJetDeSlush -> arret immediat (isPlaying False).
Note equilibrage : fusil tres disperse (166 px de reticule) : 0/6 plombs a 8 m sur un cone.

## 3. Reticule - OK
Alpha CanvasGroup : menu 0 (etat Menu) ; jeu 1 ; telephone ouvert (interfaceOuverte) 0 puis 1 a la fermeture ; Pause (mettreEnPause, timeScale 0) 0 puis 1 a la reprise. Barres actives : MainsNues/Batte/Baton/Pelle = non ; Pistolet/Fusil/Mitraillette/LanceCones/CanonASlush = oui. Ecart barres : base 9.0 px ; mitraillette en continu 27 -> 126.8 px en ~2 s (plafond), retour a 17 px en ~1.5 s apres arret ; fusil fixe 166 px ; slush 156 px.
Reserve : retourAuMenu() recharge la scene (async) ; apres rechargement et nouvelle partie tout fonctionne.

## 4. Autos et signalisation - PROBLEME (feux)
- Circulation : Autos=340, Signalisation=120 (105 Panneau_Arret + 15 Feu_Circulation).
- Autos dans un batiment / sur un autre vehicule / sur un panneau : 0 / 0 / 0 (OverlapBox du BoxCollider reel x0.92).
- Sol : ecart pivot-sol = 0.00 m (min=max), ecart bas des rendus-sol = 0.00 m : aucune flottante, aucune enfoncee.
- Sur trottoir : 0 centre hors route ; 1 auto avec 1 roue hors route (Auto_Berline_Grise (555.2,26.0,-48.2), sol Terrain_Relief) ; 3 autos sur Rues_roads_pedestrian : Auto_Pickup (-19.7,19.1,480.2), Auto_VUS (186.2,22.1,517.6), Auto_Berline_Grise (-23.7,19.1,482.3). Correction : ConstructeurCirculation.cs:158 (estDeLaRoute) exclure les colliders dont le nom contient "pedestrian" pour les autos.
- Panneaux : 0 dans un obstacle (6 "sur route" apparents = collider plus haut non-route au-dessus, faux positifs).
- Degagement des entrees : auto la plus proche de MagasinArmes 41.8 m, M1 48.2 m, M2 28.2 m, clochers 24.3-49.1 m ; panneau le plus proche >= 54 m. OK.
- NavMesh depuis le depart (-715,3,398) : MagasinArmes PathComplete (16 m, directe 14), M1_Tutoriel.001 PathComplete (8 m), M2_Fraude_SAAQ.001 PathComplete (54 m, directe 35).
- Mission 1 : Generateur_SousSol_TiGuy.activer() -> 2 cones a t+5 s, 4 a t+14 s ; tous nav=True, chemin PathComplete, atteignent le joueur (distance 1.4-3.8 m sur 30 s).
- PROBLEME FEUX : sur les 15 Feu_Circulation, le bras passe au-dessus de la rue pour seulement 3 ; pour 12 il est au-dessus du trottoir/terrain, ET la rue se trouve du cote OPPOSE (bras a +4.5 m : Terrain/footway ; -4.5 m : Rues_roads). Cause : Editor/ConstructeurCirculation.cs:315 localScale (-1,1,1) inverse le bras (la rotation LookRotation(-avantDesAutos) envoie deja +X vers la rue). Correction : supprimer le miroir (ou le faire varier par modele) puis relancer Saints/12 et verifier que les feux regardent bien les autos.
- Captures (C:\Users\theKi\Documents\SaintsTabarnak\_transfert\) : v4_feu_inverse.png (bras sur trottoir : bug), v4_feu_bon.png (bras sur la rue), v4_auto.png (VUS posee, roues au sol sur bitume), v4_aerien.png (vue du toit de depart, autos le long des rues).

## 5. Console - OK
unity_console (limite 100 entrees) : 0 erreur, 0 exception, 0 avertissement runtime (seuls CS0618 de compilation preexistants). Aucune ligne ERR dans les journaux des echantillonneurs.
