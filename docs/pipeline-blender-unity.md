# Pipeline art -> Unity (The Saints of Tabarnak)

Sources hors projet : `D:\JeuxVideo\Labs\SaintsTabarnak\` (blender\, cc5\, export\, textures\).
Les exports arrivent dans `Assets/_Project/` avec `export\copier_vers_unity.ps1 -Persos -Anims -Map -Vehicules`.

## Personnages (Character Creator 5, version d'essai)
- Fiches reproductibles : `cc5\persos_specs.py` (base, vetements de la garde-robe, teintes, textures).
- Construction + export : `cc5\faire_perso.ps1 -Persos Boss_H,Ginette -Export` (pont CC5 port 9877).
- Export FBX preset Unity, textures PNG 1024, maillage cache retire -> `export\Personnages_CC5\<Nom>\`.
- Limite de l'essai : pas de curseurs Morph du corps ; la silhouette vient du personnage de base
  (Kevin, Camila, Susan, Caleb, CC3 Base Male...). Ne jamais `RemoveObject` un avatar (plante CC5).
- Unity : `Models/Personnages/<Nom>/` -> rig Humanoid automatique (Editor/SaintsImport.cs).

## Animations (Mixamo, sans skin, "FBX for Unity", 30 i/s, sur place)
- `Animation/Mixamo/*.fbx` -> Humanoid, clip nomme comme le fichier, boucle pour Idle/Marche/Course/Zombie_*/Pistolet_Idle/Course/Conduite.
- Controleurs : `Animation/Controllers/AC_Joueur|AC_Zombie|AC_Ennemi|AC_PNJ` (menu Saints/2).
  Parametres : `Vitesse` (float m/s), triggers `Saut Frappe Pied Touche Tir Victoire Defaite`, bools `Mort Arme Conduite`.

## Map (Blender 5.3)
- `blender\SaintsTabarnak_Plateau.blend`, scripts `plateau_*.py` dans l'ordre ; details urbains : `plateau_17_details.py`.
- Export arriere-plan : `blender -b SaintsTabarnak_Plateau.blend --python plateau_18_export_bg.py`
  -> `Map_Plateau_QuartierLatin.fbx` (jouable) + `Decor_MontRoyal_Alentours.fbx` (hors jeu, sans collision).
- Propriete personnalisee `unity_collider = false` sur un objet Blender = pas de MeshCollider dans Unity
  (fils d'Hydro, details de toits). Empties : `LUM_Lampadaire_*` (lumieres), `SPAWN_ConeTueur_*` (chantiers).

## Scene (menus Saints/ dans l'editeur)
1. Construire la scene Montreal 2037 (map, decor, soleil d'hiver, Volume HDRP, lampadaires).
2. Animator Controllers et prefabs des personnages (`Prefabs/Personnages/P_<Nom>`).
3. Placer le joueur (Boss_H).
4. Cameras Cinemachine (3e personne avec collision camera + plans cinematiques `CM_Cine_*`).
