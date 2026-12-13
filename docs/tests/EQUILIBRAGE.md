# Équilibrage des ennemis (V2, agent B)

Référence pour l'agent de test. Joueur : 150 PV, marche 1.8 m/s, course 5.5 m/s.
Dégâts du joueur : poing 15 (0.4 s), pied 25, bâton 35, pistolet 20 (0.25 s). Tous les ennemis sont donc plus lents que la course du joueur.

Les valeurs sont dans `appliquerReglagesDuType()` et `appliquerReglagesDePhase()` de `IntelligenceEnnemi.cs`.
Multiplicateur de difficulté `m` (`GestionnaireAttaques.multiplicateurDifficulte`, 0.8 à 1.2) : dégâts x m, délai entre attaques / m.
Le DPS (dégâts par seconde) varie donc en m au carré : x0.64 à 0.8, x1.44 à 1.2. Les temps ci-dessous sont à m = 1 (diviser par m au carré pour les autres).

## Valeurs par ennemi (m = 1)

| Ennemi | Vie | Dégâts | Délai entre attaques | Portée | Vitesse patrouille / poursuite / orbite | Préparation | Étourdi si touché | Récompense |
|---|---|---|---|---|---|---|---|---|
| Cône tueur | 30 | 5 (mêlée) | 2.2 s | 1.8 m | 1.7 / 2.8 / 2.2 | 0.4 à 0.6 s | 0.4 s | 10 |
| Déneigeur zombie | 70 | 12 (mêlée), 15.6 (charge) | 2.4 s, charge toutes les 6 s | 2.2 m | 1.9 / 3.2 / 2.6 | 0.4 à 0.6 s (charge : 0.7 s) | 0.4 s | 20 |
| Inspecteur SAAQ | 50 | 7 (contravention) | 2.8 s | tir 18 m, garde 8 à 12 m | 1.8 / 3.0 / 2.4 | 0.4 à 0.6 s | 0.4 s | 25 |
| Col bleu | 200 | 25 (mêlée) | 3.0 s | 2.5 m | 1.1 / 1.9 / 1.5 | 0.55 à 0.6 s | 0.25 s | 50 |
| Grand Cône | 800 | voir phases | voir phases | 3.5 m | voir phases | 0.5 à 0.6 s | aucun | 500 |

### Grand Cône (3 phases, selon la vie : > 66 %, 33 à 66 %, < 33 %)

| Phase | Vitesse | Mêlée | Délai mêlée | Tirs | Autre |
|---|---|---|---|---|---|
| 1 | 3.0 | 20 | 2.4 s | aucun | |
| 2 | 3.5 | 24 | 2.2 s | 1 projectile de 10, toutes les 3.5 s, jusqu'à 22 m, dispersion 4 degrés | réplique |
| 3 | 4.0 | 30 | 2.0 s | 3 projectiles de 8 en éventail (14 degrés), toutes les 3.2 s | charge en ligne droite (7.2 m/s, 1.5 s, dégâts 39) toutes les 7 s, annoncée 0.7 s |

Le boss n'utilise pas de jeton d'attaque (il attaque toujours). Il n'est jamais étourdi.

## Règles communes

- Jetons : 2 attaquants de mêlée au maximum. Les autres orbitent entre 4 et 7 m (le jeton est demandé quand il reste 1.2 s de délai, puis rendu après le coup, à l'étourdissement, à la mort ou à la désactivation).
- Attaque annoncée : arrêt, rotation vers le joueur (figée pendant les 35 % finaux), trigger `Frappe` / `Tir` / `Lancer`, puis impact seulement si le joueur est à portée + 0.4 m et devant (angle <= 65 degrés). Un joueur qui se décale ou recule pendant la préparation esquive.
- Étourdissement : une baisse de `Sante.pointsDeVieActuels` annule l'attaque en cours, recule l'ennemi et le fige pour sa durée. Ensuite 1 s sans nouvel étourdissement (pas de blocage permanent à la mitraillette).
- Tir de l'Inspecteur : dispersion +/- 5 degrés, prédiction légère (la moitié du déplacement du joueur, max 3 m). Un joueur immobile est touché environ 45 % du temps, un joueur qui court bien moins.
- Charge du Déneigeur : seulement entre 5 et 12 m, ligne droite fixée au départ, 6.4 m/s pendant 1.3 s, elle exige un jeton. Si elle rate, 0.8 s d'essoufflement.
- Col bleu : appelle 2 renforts une seule fois sous 50 % de vie.

## Temps estimé pour tuer un joueur immobile de 150 PV (m = 1)

Hypothèse haute : tous les coups touchent. Le DPS d'un attaquant est dégâts / délai.

| Cas | DPS | Temps |
|---|---|---|
| 1 cône seul | 2.3 | 64 s |
| 1 déneigeur seul (mêlée + charge) | 5.0 + 2.6 | 20 s |
| 1 inspecteur seul, tout touche | 2.5 | 60 s |
| 1 inspecteur seul, immobile (45 % touchent) | 1.1 | 133 s |
| 1 col bleu seul | 8.3 | 16 s |
| Grand Cône seul, phase 1 | 8.3 | 18 s |
| Grand Cône seul, phase 2 (mêlée + tirs) | 10.9 + 2.9 | 11 s |
| Grand Cône seul, phase 3 (mêlée + éventail + charge, tout touche) | 15 + 7.5 + 5.6 | 5.4 s |

| Groupe | DPS | Temps |
|---|---|---|
| 2 cônes + 1 inspecteur | 4.5 + 1.1 | 26 s |
| 3 cônes + 1 déneigeur (2 jetons : déneigeur + cône) | 5.0 + 2.3 | 21 s |
| 4 cônes + 3 inspecteurs (le test V1) | 4.5 + 3.4 | 19 s (23 s si les orbiteurs perdent 30 % du temps) |
| Col bleu + 2 cônes (jetons : col bleu + cône) | 8.3 + 2.3 | 14 s |

Ce sont des pires cas théoriques pour un joueur qui ne bouge pas, ne frappe pas et ne se soigne pas. Au premier test V1, le même groupe (4 cônes + 3 inspecteurs, DPS théorique d'environ 36, soit 4 s) tuait en 20 s, donc la réalité est plusieurs fois plus lente que la théorie (portée, déplacements, foule). Le test doit mesurer le vrai temps.

## Cibles pour l'agent de test

- Joueur immobile au milieu de 4 cônes + 3 inspecteurs : mort en 35 à 60 s. Si < 30 s, baisser les dégâts des cônes ou allonger leur délai. Si > 75 s, faire l'inverse.
- Joueur qui bouge et frappe au poing : un cône meurt en 2 coups (30 PV), le groupe de départ est vaincu avec moins de 60 PV perdus.
- Jamais plus de 2 ennemis en préparation de mêlée en même temps (`GestionnaireAttaques.nombreDAttaquants()` <= 2).
- Le Col bleu doit être battable avec 6 à 8 coups de bâton sans perdre plus de 75 PV.
- Grand Cône : combat de 60 à 120 s au pistolet, joueur à 50 à 100 PV de perte si les attaques annoncées sont esquivées.
- Réglages à ajuster en premier : `degats`, `delaiEntreAttaques`, `degatsTir` et `delaiEntreTirs` par type.
