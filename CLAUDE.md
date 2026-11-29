# Saints-of-Tabarnak - jeu 3D (Blender + Unity)

Jeu 3D à l'humour québécois. Objectif visuel : réaliste, peu arcade (voir `docs/pipeline-blender-unity.md`).

## Choix du modèle (économie de tokens)
- **Haiku** (`petite-tache`) : renommer, ajuster une valeur, commentaire, git, lire un script.
- **Sonnet** (`unity-dev`) : scripts C#, collisions, animations, UI, sauvegarde. Par défaut.
- **Opus** (`direction-technique`) : architecture des scripts, pipeline de rendu, système de cinématiques,
  bug de physique ou d'animation que Sonnet n'a pas résolu après 2 essais.

## Règles de travail
- Lis seulement ce qui est nécessaire. Jamais `Library/`, `Temp/`, ni les fichiers .fbx ou .blend binaires.
- Une modification de scène ou de prefab = décris les étapes dans l'éditeur, ne modifie pas le YAML à la main
  sauf si c'est trivial.
- Avant de dire qu'une collision ou une animation fonctionne, indique comment la tester dans l'éditeur.
- Pas de résumé inutile. Propose `/clear` quand on change de tâche.

## Architecture des scripts (à compléter)
- Joueur :
- Ennemis / PNJ :
- Missions et dialogues :
- Sauvegarde :
- Cinématiques :

## Contenu original
Le jeu est une parodie québécoise : personnages, noms, logos et assets doivent rester originaux.

## Configuration Claude Code
- Ce dossier a été préparé par `setup-claude-projets.sh game <dossier>` (sous-agents dans `.claude/agents/`, `.fbx`/`.blend1`/`Library` exclus de la lecture).
- Skills Unity disponibles via le plugin `unity` : physics-3d-collision (collisions), urp-postprocessing (rendu réaliste), unity-cli (contrôle de l'éditeur), initialize-ai-navigation, ui.
- Pas de pont Blender/Unity installé pour l'instant : décrire les étapes d'export/import plutôt que de supposer un accès direct.
- Filmora 15 n'a pas d'API : le montage final se fait à la main ou par contrôle d'écran.
