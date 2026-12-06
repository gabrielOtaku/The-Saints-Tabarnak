// Menu Saints/2 : Animator Controllers et prefabs des personnages (animation seulement, aucun code de gameplay).
// Paramètres : Vitesse, VitesseVerticale, MultiplicateurAnimation (float) ; AuSol, Mort, Arme, Conduite, Parler (bool) ;
// TypeMort, TypeArme (int) ; Saut, Frappe, Pied, Touche, Tir, Lancer, Victoire, Defaite (triggers).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SaintsAnimateurs
{
    private const string DossierClips = "Assets/_Project/Animation/Mixamo/";
    private const string DossierControleurs = "Assets/_Project/Animation/Controllers/";
    private const string DossierModeles = "Assets/_Project/Models/Personnages/";
    private const string DossierPrefabs = "Assets/_Project/Prefabs/Personnages/";

    private const float SeuilMarche = 1.8f;
    private const float SeuilCourse = 5.5f;
    private const string ParametreMultiplicateurAnimation = "MultiplicateurAnimation";

    private enum TypePersonnage { Joueur, Zombie, Ennemi, PersonnageNonJoueur }

    private class ConditionArme
    {
        public AnimatorConditionMode mode;
        public int seuil;

        public ConditionArme(AnimatorConditionMode modeCondition, int seuilCondition)
        {
            mode = modeCondition;
            seuil = seuilCondition;
        }
    }

    private class Locomotions
    {
        public AnimatorState normale;
        public AnimatorState pistolet;
        public AnimatorState fusil;
    }

    // Retourne null (avec un avertissement) si le clip n'existe pas, pour ne jamais planter
    private static AnimationClip chargerClip(string nomClip, bool avertirSiAbsent = true)
    {
        Object[] objets = AssetDatabase.LoadAllAssetsAtPath(DossierClips + nomClip + ".fbx");
        foreach (Object objet in objets)
        {
            AnimationClip clip = objet as AnimationClip;
            if (clip != null && !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }
        if (avertirSiAbsent)
        {
            Debug.LogWarning("[Saints] clip manquant : " + nomClip);
        }
        return null;
    }

    // Active "Loop Time" dans l'import du clip s'il n'y est pas déjà
    private static void activerBoucle(string nomClip)
    {
        string chemin = DossierClips + nomClip + ".fbx";
        ModelImporter importeur = AssetImporter.GetAtPath(chemin) as ModelImporter;
        if (importeur == null)
        {
            return;
        }

        ModelImporterClipAnimation[] clipsImportes = importeur.clipAnimations;
        if (clipsImportes == null || clipsImportes.Length == 0)
        {
            clipsImportes = importeur.defaultClipAnimations;
        }

        bool modifie = false;
        for (int index = 0; index < clipsImportes.Length; index++)
        {
            if (!clipsImportes[index].loopTime)
            {
                clipsImportes[index].loopTime = true;
                modifie = true;
            }
        }
        if (modifie)
        {
            importeur.clipAnimations = clipsImportes;
            importeur.SaveAndReimport();
        }
    }

    private static void ajouterParametre(AnimatorController controleur, string nom, AnimatorControllerParameterType type, float flottantParDefaut = 0f, bool booleenParDefaut = false)
    {
        foreach (AnimatorControllerParameter parametreExistant in controleur.parameters)
        {
            if (parametreExistant.name == nom)
            {
                return;
            }
        }
        AnimatorControllerParameter nouveauParametre = new AnimatorControllerParameter();
        nouveauParametre.name = nom;
        nouveauParametre.type = type;
        nouveauParametre.defaultFloat = flottantParDefaut;
        nouveauParametre.defaultBool = booleenParDefaut;
        controleur.AddParameter(nouveauParametre);
    }

    private static void creerParametres(AnimatorController controleur)
    {
        ajouterParametre(controleur, "Vitesse", AnimatorControllerParameterType.Float);
        ajouterParametre(controleur, "VitesseVerticale", AnimatorControllerParameterType.Float);
        ajouterParametre(controleur, ParametreMultiplicateurAnimation, AnimatorControllerParameterType.Float, 1f);
        ajouterParametre(controleur, "AuSol", AnimatorControllerParameterType.Bool, 0f, true);
        foreach (string nomBooleen in new string[] { "Mort", "Arme", "Conduite", "Parler" })
        {
            ajouterParametre(controleur, nomBooleen, AnimatorControllerParameterType.Bool);
        }
        foreach (string nomEntier in new string[] { "TypeMort", "TypeArme" })
        {
            ajouterParametre(controleur, nomEntier, AnimatorControllerParameterType.Int);
        }
        foreach (string nomTrigger in new string[] { "Saut", "Frappe", "Pied", "Touche", "Tir", "Lancer", "Victoire", "Defaite" })
        {
            ajouterParametre(controleur, nomTrigger, AnimatorControllerParameterType.Trigger);
        }
    }

    // Blend tree de locomotion calé sur les vitesses réelles pour éviter que les pieds glissent
    private static AnimatorState creerLocomotion(AnimatorController controleur, string nomEtat, AnimationClip repos, AnimationClip marche, AnimationClip course)
    {
        BlendTree arbre;
        AnimatorState etat = controleur.CreateBlendTreeInController(nomEtat, out arbre, 0);
        arbre.blendParameter = "Vitesse";
        arbre.useAutomaticThresholds = false;
        if (repos != null)
        {
            arbre.AddChild(repos, 0f);
        }
        if (marche != null)
        {
            arbre.AddChild(marche, SeuilMarche);
        }
        if (course != null)
        {
            arbre.AddChild(course, SeuilCourse);
        }
        etat.iKOnFeet = true;
        etat.speedParameterActive = true;
        etat.speedParameter = ParametreMultiplicateurAnimation;
        return etat;
    }

    // Condition sur TypeArme pour aller vers une locomotion : 0 normale, 1 pistolet, 2 fusil
    private static void ajouterConditionArme(AnimatorTransitionBase transition, int destination, Locomotions locomotions)
    {
        bool aPistolet = locomotions.pistolet != null;
        bool aFusil = locomotions.fusil != null;

        if (destination == 2)
        {
            transition.AddCondition(AnimatorConditionMode.Equals, 3, "TypeArme");
        }
        else if (destination == 1)
        {
            if (aFusil)
            {
                transition.AddCondition(AnimatorConditionMode.Equals, 2, "TypeArme");
            }
            else
            {
                transition.AddCondition(AnimatorConditionMode.Greater, 1, "TypeArme");
            }
        }
        else
        {
            if (aPistolet)
            {
                transition.AddCondition(AnimatorConditionMode.Less, 2, "TypeArme");
            }
            else if (aFusil)
            {
                transition.AddCondition(AnimatorConditionMode.Less, 3, "TypeArme");
            }
        }
    }

    private static AnimatorState[] listerLocomotions(Locomotions locomotions)
    {
        return new AnimatorState[] { locomotions.normale, locomotions.pistolet, locomotions.fusil };
    }

    private static void relierLocomotions(Locomotions locomotions)
    {
        AnimatorState[] etats = listerLocomotions(locomotions);
        for (int source = 0; source < etats.Length; source++)
        {
            for (int destination = 0; destination < etats.Length; destination++)
            {
                if (source == destination || etats[source] == null || etats[destination] == null)
                {
                    continue;
                }
                AnimatorStateTransition transition = etats[source].AddTransition(etats[destination]);
                transition.hasExitTime = false;
                transition.duration = 0.2f;
                ajouterConditionArme(transition, destination, locomotions);
            }
        }
    }

    // Retour vers la bonne locomotion selon l'arme. Si un booléen est donné, on sort quand il devient faux.
    private static void ajouterRetourLocomotion(AnimatorState etat, Locomotions locomotions, float tempsSortie, float duree, string booleenAFaux = null)
    {
        AnimatorState[] destinations = listerLocomotions(locomotions);
        for (int index = 0; index < destinations.Length; index++)
        {
            if (destinations[index] == null)
            {
                continue;
            }
            AnimatorStateTransition transition = etat.AddTransition(destinations[index]);
            transition.duration = duree;
            if (string.IsNullOrEmpty(booleenAFaux))
            {
                transition.hasExitTime = true;
                transition.exitTime = tempsSortie;
            }
            else
            {
                transition.hasExitTime = false;
                transition.AddCondition(AnimatorConditionMode.IfNot, 0, booleenAFaux);
            }
            ajouterConditionArme(transition, index, locomotions);
        }
    }

    private static AnimatorState creerEtat(AnimatorStateMachine machine, string nomEtat, AnimationClip clip, Vector3 position)
    {
        AnimatorState etat = machine.AddState(nomEtat, position);
        etat.motion = clip;
        return etat;
    }

    // Action déclenchée par un trigger depuis n'importe quel état, puis retour à la locomotion
    private static AnimatorState creerAction(AnimatorStateMachine machine, Locomotions locomotions, string nomEtat, AnimationClip clip,
                                             string nomTrigger, Vector3 position, ConditionArme conditionArme, bool retourLocomotion,
                                             float tempsSortie = 0.85f)
    {
        if (clip == null)
        {
            return null;
        }
        AnimatorState etat = creerEtat(machine, nomEtat, clip, position);
        AnimatorStateTransition entree = machine.AddAnyStateTransition(etat);
        entree.AddCondition(AnimatorConditionMode.If, 0, nomTrigger);
        entree.AddCondition(AnimatorConditionMode.IfNot, 0, "Mort");
        if (conditionArme != null)
        {
            entree.AddCondition(conditionArme.mode, conditionArme.seuil, "TypeArme");
        }
        entree.hasExitTime = false;
        entree.duration = 0.08f;
        entree.canTransitionToSelf = false;

        if (retourLocomotion)
        {
            ajouterRetourLocomotion(etat, locomotions, tempsSortie, 0.15f);
        }
        return etat;
    }

    // Sous-machine de saut : impulsion, chute en boucle, atterrissage. Repli sur le clip Saut si les nouveaux clips manquent.
    private static void creerSousMachineSaut(AnimatorStateMachine machine, Locomotions locomotions,
                                             AnimationClip clipImpulsion, AnimationClip clipChute, AnimationClip clipAtterrissage, AnimationClip clipSautSimple)
    {
        bool sequenceComplete = clipImpulsion != null && clipChute != null;
        if (!sequenceComplete && clipSautSimple == null)
        {
            Debug.LogWarning("[Saints] aucun clip de saut disponible : le joueur n'aura pas d'animation de saut.");
            return;
        }

        AnimatorStateMachine sousMachine = machine.AddStateMachine("Saut", new Vector3(500f, -120f, 0f));

        if (sequenceComplete)
        {
            AnimatorState etatImpulsion = creerEtat(sousMachine, "Saut_Impulsion", clipImpulsion, new Vector3(250f, 0f, 0f));
            AnimatorState etatChute = creerEtat(sousMachine, "Chute", clipChute, new Vector3(250f, 80f, 0f));
            sousMachine.defaultState = etatChute;

            // Si on part vers le haut on joue l'impulsion, sinon (on tombe d'un rebord) on va direct à la chute
            AnimatorTransition entreeImpulsion = sousMachine.AddEntryTransition(etatImpulsion);
            entreeImpulsion.AddCondition(AnimatorConditionMode.Greater, 0.5f, "VitesseVerticale");

            AnimatorState etatAtterrissage = null;
            if (clipAtterrissage != null)
            {
                etatAtterrissage = creerEtat(sousMachine, "Atterrissage", clipAtterrissage, new Vector3(250f, 160f, 0f));
            }

            AnimatorStateTransition impulsionVersChute = etatImpulsion.AddTransition(etatChute);
            impulsionVersChute.hasExitTime = true;
            impulsionVersChute.exitTime = 0.8f;
            impulsionVersChute.duration = 0.15f;

            if (etatAtterrissage != null)
            {
                AnimatorStateTransition impulsionVersAtterrissage = etatImpulsion.AddTransition(etatAtterrissage);
                impulsionVersAtterrissage.hasExitTime = false;
                impulsionVersAtterrissage.duration = 0.08f;
                impulsionVersAtterrissage.AddCondition(AnimatorConditionMode.If, 0, "AuSol");

                AnimatorStateTransition chuteVersAtterrissage = etatChute.AddTransition(etatAtterrissage);
                chuteVersAtterrissage.hasExitTime = false;
                chuteVersAtterrissage.duration = 0.08f;
                chuteVersAtterrissage.AddCondition(AnimatorConditionMode.If, 0, "AuSol");

                // Si on resaute pendant l'atterrissage
                AnimatorStateTransition atterrissageVersChute = etatAtterrissage.AddTransition(etatChute);
                atterrissageVersChute.hasExitTime = false;
                atterrissageVersChute.duration = 0.1f;
                atterrissageVersChute.AddCondition(AnimatorConditionMode.IfNot, 0, "AuSol");

                AnimatorStateTransition sortie = etatAtterrissage.AddExitTransition();
                sortie.hasExitTime = true;
                sortie.exitTime = 0.8f;
                sortie.duration = 0.15f;
            }
            else
            {
                AnimatorStateTransition impulsionSortie = etatImpulsion.AddExitTransition();
                impulsionSortie.hasExitTime = false;
                impulsionSortie.duration = 0.1f;
                impulsionSortie.AddCondition(AnimatorConditionMode.If, 0, "AuSol");

                AnimatorStateTransition chuteSortie = etatChute.AddExitTransition();
                chuteSortie.hasExitTime = false;
                chuteSortie.duration = 0.1f;
                chuteSortie.AddCondition(AnimatorConditionMode.If, 0, "AuSol");
            }
        }
        else
        {
            Debug.LogWarning("[Saints] clips Saut_Impulsion ou Chute absents : repli sur le clip Saut.");
            AnimatorState etatSaut = creerEtat(sousMachine, "Saut", clipSautSimple, new Vector3(250f, 0f, 0f));
            sousMachine.defaultState = etatSaut;
            AnimatorStateTransition sortieSaut = etatSaut.AddExitTransition();
            sortieSaut.hasExitTime = false;
            sortieSaut.duration = 0.1f;
            sortieSaut.AddCondition(AnimatorConditionMode.If, 0, "AuSol");
        }

        // On entre dans le saut dès qu'on quitte le sol, depuis n'importe quelle locomotion
        AnimatorState[] etatsLocomotion = listerLocomotions(locomotions);
        for (int index = 0; index < etatsLocomotion.Length; index++)
        {
            if (etatsLocomotion[index] == null)
            {
                continue;
            }
            AnimatorStateTransition versSaut = etatsLocomotion[index].AddTransition(sousMachine);
            versSaut.hasExitTime = false;
            versSaut.duration = 0.1f;
            versSaut.AddCondition(AnimatorConditionMode.IfNot, 0, "AuSol");
        }

        // À la sortie, retour vers la locomotion qui correspond à l'arme
        for (int index = 0; index < etatsLocomotion.Length; index++)
        {
            if (etatsLocomotion[index] == null)
            {
                continue;
            }
            AnimatorTransition retour = machine.AddStateMachineTransition(sousMachine, etatsLocomotion[index]);
            ajouterConditionArme(retour, index, locomotions);
        }
    }

    // Une mort par valeur de TypeMort (ou une seule si typeMort vaut -1), avec repli sur le clip Mort
    private static void creerMort(AnimatorStateMachine machine, string nomEtat, AnimationClip clip, int typeMort, Vector3 position)
    {
        if (clip == null)
        {
            return;
        }
        AnimatorState etat = creerEtat(machine, nomEtat, clip, position);
        AnimatorStateTransition transition = machine.AddAnyStateTransition(etat);
        transition.AddCondition(AnimatorConditionMode.If, 0, "Mort");
        if (typeMort >= 0)
        {
            transition.AddCondition(AnimatorConditionMode.Equals, typeMort, "TypeMort");
        }
        transition.hasExitTime = false;
        transition.duration = 0.1f;
        transition.canTransitionToSelf = false;
    }

    private static void construireJoueur(AnimatorController controleur, AnimatorStateMachine machine, Locomotions locomotions)
    {
        AnimationClip pistoletRepos = chargerClip("Pistolet_Idle");
        AnimationClip pistoletCourse = chargerClip("Pistolet_Course");
        if (pistoletRepos != null && pistoletCourse != null)
        {
            locomotions.pistolet = creerLocomotion(controleur, "Locomotion_Pistolet", pistoletRepos, null, pistoletCourse);
        }
        AnimationClip fusilRepos = chargerClip("Fusil_Idle");
        AnimationClip fusilCourse = chargerClip("Fusil_Course");
        if (fusilRepos != null && fusilCourse != null)
        {
            locomotions.fusil = creerLocomotion(controleur, "Locomotion_Fusil", fusilRepos, null, fusilCourse);
        }

        creerSousMachineSaut(machine, locomotions, chargerClip("Saut_Impulsion"), chargerClip("Chute"), chargerClip("Atterrissage"), chargerClip("Saut"));
        relierLocomotions(locomotions);

        AnimationClip clipBaton = chargerClip("Baton_Frappe");
        ConditionArme conditionPoing = null;
        if (clipBaton != null)
        {
            conditionPoing = new ConditionArme(AnimatorConditionMode.NotEqual, 1);
        }
        creerAction(machine, locomotions, "Coup_De_Poing", chargerClip("CoupDePoing"), "Frappe", new Vector3(500f, 60f, 0f), conditionPoing, true);
        creerAction(machine, locomotions, "Baton_Frappe", clipBaton, "Frappe", new Vector3(500f, 120f, 0f), new ConditionArme(AnimatorConditionMode.Equals, 1), true);
        creerAction(machine, locomotions, "Coup_De_Pied", chargerClip("CoupDePied"), "Pied", new Vector3(500f, 180f, 0f), null, true);

        AnimationClip clipTirFusil = chargerClip("Fusil_Tir");
        ConditionArme conditionTirPistolet = null;
        if (clipTirFusil != null)
        {
            conditionTirPistolet = new ConditionArme(AnimatorConditionMode.NotEqual, 3);
        }
        creerAction(machine, locomotions, "Tir_Pistolet", chargerClip("Pistolet_Tir"), "Tir", new Vector3(500f, 240f, 0f), conditionTirPistolet, true, 0.9f);
        creerAction(machine, locomotions, "Tir_Fusil", clipTirFusil, "Tir", new Vector3(500f, 300f, 0f), new ConditionArme(AnimatorConditionMode.Equals, 3), true, 0.9f);

        creerAction(machine, locomotions, "Victoire", chargerClip("Victoire"), "Victoire", new Vector3(500f, 420f, 0f), null, false);
        creerAction(machine, locomotions, "Defaite", chargerClip("Defaite"), "Defaite", new Vector3(500f, 480f, 0f), null, false);

        AnimationClip clipConduite = chargerClip("Conduite");
        if (clipConduite != null)
        {
            AnimatorState etatConduite = creerEtat(machine, "Conduite", clipConduite, new Vector3(250f, 420f, 0f));
            AnimatorStateTransition entreeConduite = machine.AddAnyStateTransition(etatConduite);
            entreeConduite.AddCondition(AnimatorConditionMode.If, 0, "Conduite");
            entreeConduite.AddCondition(AnimatorConditionMode.IfNot, 0, "Mort");
            entreeConduite.hasExitTime = false;
            entreeConduite.duration = 0.2f;
            entreeConduite.canTransitionToSelf = false;
            ajouterRetourLocomotion(etatConduite, locomotions, 0f, 0.2f, "Conduite");
        }
    }

    private static void construireEnnemi(AnimatorStateMachine machine, Locomotions locomotions)
    {
        creerAction(machine, locomotions, "Coup_De_Poing", chargerClip("CoupDePoing"), "Frappe", new Vector3(500f, 60f, 0f), null, true);
        creerAction(machine, locomotions, "Tir", chargerClip("Pistolet_Tir"), "Tir", new Vector3(500f, 120f, 0f), null, true, 0.9f);
        creerAction(machine, locomotions, "Lancer", chargerClip("Lancer"), "Lancer", new Vector3(500f, 180f, 0f), null, true, 0.9f);
    }

    private static void construirePersonnageNonJoueur(AnimatorStateMachine machine, Locomotions locomotions)
    {
        AnimationClip clipDiscussion = chargerClip("Discussion");
        if (clipDiscussion == null)
        {
            return;
        }
        AnimatorState etatDiscussion = creerEtat(machine, "Discussion", clipDiscussion, new Vector3(500f, 60f, 0f));
        AnimatorStateTransition entreeDiscussion = locomotions.normale.AddTransition(etatDiscussion);
        entreeDiscussion.hasExitTime = false;
        entreeDiscussion.duration = 0.25f;
        entreeDiscussion.AddCondition(AnimatorConditionMode.If, 0, "Parler");
        ajouterRetourLocomotion(etatDiscussion, locomotions, 0f, 0.25f, "Parler");
    }

    private static AnimatorController creerControleur(string nomControleur, TypePersonnage type, string nomRepos, string nomMarche, string nomCourse)
    {
        Directory.CreateDirectory(DossierControleurs);
        string chemin = DossierControleurs + nomControleur + ".controller";
        AssetDatabase.DeleteAsset(chemin);
        AnimatorController controleur = AnimatorController.CreateAnimatorControllerAtPath(chemin);
        creerParametres(controleur);
        AnimatorStateMachine machine = controleur.layers[0].stateMachine;

        AnimationClip clipCourse = null;
        if (nomCourse != null)
        {
            clipCourse = chargerClip(nomCourse);
        }
        Locomotions locomotions = new Locomotions();
        locomotions.normale = creerLocomotion(controleur, "Locomotion", chargerClip(nomRepos), chargerClip(nomMarche), clipCourse);
        machine.defaultState = locomotions.normale;

        AnimationClip clipMortGenerique = chargerClip("Mort");

        if (type == TypePersonnage.Joueur)
        {
            construireJoueur(controleur, machine, locomotions);
            creerMort(machine, "Mort_Arriere", chargerClip("Mort_Arriere", false) ?? clipMortGenerique, 0, new Vector3(250f, 540f, 0f));
            creerMort(machine, "Mort_Avant", chargerClip("Mort_Avant", false) ?? clipMortGenerique, 1, new Vector3(250f, 600f, 0f));
            creerMort(machine, "Mort_Cote", chargerClip("Mort_Cote", false) ?? clipMortGenerique, 2, new Vector3(250f, 660f, 0f));
        }
        else
        {
            if (type == TypePersonnage.Zombie)
            {
                creerAction(machine, locomotions, "Attaque", chargerClip("Zombie_Attaque"), "Frappe", new Vector3(500f, 60f, 0f), null, true);
                creerMort(machine, "Mort", chargerClip("Zombie_Mort", false) ?? clipMortGenerique, -1, new Vector3(250f, 540f, 0f));
            }
            else
            {
                if (type == TypePersonnage.Ennemi)
                {
                    construireEnnemi(machine, locomotions);
                }
                else
                {
                    construirePersonnageNonJoueur(machine, locomotions);
                }
                creerMort(machine, "Mort_Arriere", chargerClip("Mort_Arriere", false) ?? clipMortGenerique, 0, new Vector3(250f, 540f, 0f));
                creerMort(machine, "Mort_Avant", chargerClip("Mort_Avant", false) ?? clipMortGenerique, 1, new Vector3(250f, 600f, 0f));
                creerMort(machine, "Mort_Cote", chargerClip("Mort_Cote", false) ?? clipMortGenerique, 2, new Vector3(250f, 660f, 0f));
            }
        }

        creerAction(machine, locomotions, "Touche", chargerClip("CoupRecu"), "Touche", new Vector3(500f, 540f, 0f), null, true, 0.85f);

        EditorUtility.SetDirty(controleur);
        AssetDatabase.SaveAssets();
        return controleur;
    }

    [MenuItem("Saints/2 - Animator Controllers et prefabs des personnages")]
    public static void Tout()
    {
        string[] clipsEnBoucle = { "Idle_Respiration_AvecSkin", "Marche", "Course", "Chute", "Discussion", "Zombie_Idle", "Zombie_Marche",
                                   "Pistolet_Idle", "Pistolet_Course", "Fusil_Idle", "Fusil_Course", "Marche_Lourde", "Conduite" };
        foreach (string nomClip in clipsEnBoucle)
        {
            activerBoucle(nomClip);
        }

        AnimatorController controleurJoueur = creerControleur("AC_Joueur", TypePersonnage.Joueur, "Idle_Respiration_AvecSkin", "Marche", "Course");
        AnimatorController controleurZombie = creerControleur("AC_Zombie", TypePersonnage.Zombie, "Zombie_Idle", "Zombie_Marche", null);
        AnimatorController controleurEnnemi = creerControleur("AC_Ennemi", TypePersonnage.Ennemi, "Idle_Respiration_AvecSkin", "Marche", "Course");
        AnimatorController controleurPersonnageNonJoueur = creerControleur("AC_PNJ", TypePersonnage.PersonnageNonJoueur, "Idle_Respiration_AvecSkin", "Marche", "Course");

        // Le col bleu marche lourdement si le clip existe, sinon il partage AC_Ennemi
        AnimatorController controleurColBleu = controleurEnnemi;
        if (chargerClip("Marche_Lourde", false) != null)
        {
            controleurColBleu = creerControleur("AC_ColBleu", TypePersonnage.Ennemi, "Idle_Respiration_AvecSkin", "Marche_Lourde", "Course");
        }

        Dictionary<string, AnimatorController> choix = new Dictionary<string, AnimatorController>();
        choix.Add("Boss_H", controleurJoueur);
        choix.Add("Boss_F", controleurJoueur);
        choix.Add("Zombie_Deneigeur", controleurZombie);
        choix.Add("Inspecteur_SAAQ", controleurEnnemi);
        choix.Add("Col_Bleu", controleurColBleu);
        choix.Add("Ti_Guy", controleurPersonnageNonJoueur);
        choix.Add("Ginette", controleurPersonnageNonJoueur);

        Directory.CreateDirectory(DossierPrefabs);
        int nombrePrefabs = 0;
        foreach (KeyValuePair<string, AnimatorController> paire in choix)
        {
            string cheminModele = DossierModeles + paire.Key + "/" + paire.Key + ".fbx";
            GameObject modele = AssetDatabase.LoadAssetAtPath<GameObject>(cheminModele);
            if (modele == null)
            {
                Debug.LogWarning("[Saints] FBX absent : " + cheminModele);
                continue;
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            Animator animateur = instance.GetComponent<Animator>();
            if (animateur == null)
            {
                animateur = instance.AddComponent<Animator>();
            }
            animateur.runtimeAnimatorController = paire.Value;
            animateur.applyRootMotion = false;
            animateur.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(instance, DossierPrefabs + "P_" + paire.Key + ".prefab");
            Object.DestroyImmediate(instance);
            nombrePrefabs++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Saints] Animator Controllers créés + " + nombrePrefabs + " prefabs dans " + DossierPrefabs);
    }
}
