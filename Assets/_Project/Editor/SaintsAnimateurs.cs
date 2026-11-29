// Menu Saints/2 : Animator Controllers + prefabs des personnages (art / animation, aucun code de gameplay)
// Parametres exposes aux scripts de Bibi :
//   Vitesse (float, m/s)  Saut, Frappe, Pied, Touche, Tir, Victoire, Defaite (triggers)  Mort, Arme, Conduite (bool)
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SaintsAnimateurs
{
    const string DossierClips = "Assets/_Project/Animation/Mixamo/";
    const string DossierAC = "Assets/_Project/Animation/Controllers/";
    const string DossierPersos = "Assets/_Project/Models/Personnages/";
    const string DossierPrefabs = "Assets/_Project/Prefabs/Personnages/";

    static AnimationClip Clip(string nom)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(DossierClips + nom + ".fbx"))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
        Debug.LogWarning("[Saints] clip manquant : " + nom);
        return null;
    }

    static void Param(AnimatorController ac, string n, AnimatorControllerParameterType t)
    {
        foreach (var p in ac.parameters) if (p.name == n) return;
        ac.AddParameter(n, t);
    }

    static AnimatorState Etat(AnimatorStateMachine sm, string nom, AnimationClip c, Vector3 pos)
    {
        var s = sm.AddState(nom, pos); s.motion = c; return s;
    }

    // action declenchee depuis n'importe quel etat puis retour automatique a la locomotion
    static void Action(AnimatorController ac, AnimatorStateMachine sm, AnimatorState retour, string nom, string clip,
                       string trigger, Vector3 pos, bool fin = false)
    {
        var c = Clip(clip); if (c == null) return;
        var s = Etat(sm, nom, c, pos);
        var t = sm.AddAnyStateTransition(s);
        t.AddCondition(AnimatorConditionMode.If, 0, trigger);
        t.duration = 0.1f; t.canTransitionToSelf = false;
        if (!fin)
        {
            var r = s.AddTransition(retour); r.hasExitTime = true; r.exitTime = 0.9f; r.duration = 0.15f;
        }
    }

    static AnimatorController Creer(string nom, string idle, string marche, string course, bool joueur, bool zombie)
    {
        Directory.CreateDirectory(DossierAC);
        string chemin = DossierAC + nom + ".controller";
        AssetDatabase.DeleteAsset(chemin);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(chemin);
        Param(ac, "Vitesse", AnimatorControllerParameterType.Float);
        foreach (var t in new[] { "Saut", "Frappe", "Pied", "Touche", "Tir", "Victoire", "Defaite" }) Param(ac, t, AnimatorControllerParameterType.Trigger);
        foreach (var b in new[] { "Mort", "Arme", "Conduite" }) Param(ac, b, AnimatorControllerParameterType.Bool);
        var sm = ac.layers[0].stateMachine;

        var loco = ac.CreateBlendTreeInController("Locomotion", out BlendTree bt, 0);
        bt.blendParameter = "Vitesse"; bt.useAutomaticThresholds = false;
        bt.AddChild(Clip(idle), 0f);
        bt.AddChild(Clip(marche), 1.6f);
        if (course != null) bt.AddChild(Clip(course), 5.5f);
        sm.defaultState = loco;

        if (joueur)
        {
            var arme = ac.CreateBlendTreeInController("Locomotion_Pistolet", out BlendTree bp, 0);
            bp.blendParameter = "Vitesse"; bp.useAutomaticThresholds = false;
            bp.AddChild(Clip("Pistolet_Idle"), 0f); bp.AddChild(Clip("Pistolet_Course"), 4.5f);
            var a1 = loco.AddTransition(arme); a1.AddCondition(AnimatorConditionMode.If, 0, "Arme"); a1.hasExitTime = false; a1.duration = 0.2f;
            var a2 = arme.AddTransition(loco); a2.AddCondition(AnimatorConditionMode.IfNot, 0, "Arme"); a2.hasExitTime = false; a2.duration = 0.2f;
            Action(ac, sm, loco, "Saut", "Saut", "Saut", new Vector3(500, 0));
            Action(ac, sm, loco, "Coup_De_Poing", "CoupDePoing", "Frappe", new Vector3(500, 60));
            Action(ac, sm, loco, "Coup_De_Pied", "CoupDePied", "Pied", new Vector3(500, 120));
            Action(ac, sm, arme, "Tir", "Pistolet_Tir", "Tir", new Vector3(500, 180));
            Action(ac, sm, loco, "Victoire", "Victoire", "Victoire", new Vector3(500, 300), fin: true);
            Action(ac, sm, loco, "Defaite", "Defaite", "Defaite", new Vector3(500, 360), fin: true);
            var cd = Etat(sm, "Conduite", Clip("Conduite"), new Vector3(250, 300));
            var c1 = sm.AddAnyStateTransition(cd); c1.AddCondition(AnimatorConditionMode.If, 0, "Conduite"); c1.duration = 0.2f; c1.canTransitionToSelf = false;
            var c2 = cd.AddTransition(loco); c2.AddCondition(AnimatorConditionMode.IfNot, 0, "Conduite"); c2.duration = 0.2f;
        }
        else if (zombie)
        {
            Action(ac, sm, loco, "Attaque", "Zombie_Attaque", "Frappe", new Vector3(500, 60));
        }
        else
        {
            Action(ac, sm, loco, "Coup_De_Poing", "CoupDePoing", "Frappe", new Vector3(500, 60));
            Action(ac, sm, loco, "Tir", "Pistolet_Tir", "Tir", new Vector3(500, 180));
        }
        Action(ac, sm, loco, "Touche", "CoupRecu", "Touche", new Vector3(500, 240));
        var mort = Etat(sm, "Mort", Clip("Mort"), new Vector3(250, 420));
        var tm = sm.AddAnyStateTransition(mort); tm.AddCondition(AnimatorConditionMode.If, 0, "Mort"); tm.duration = 0.1f; tm.canTransitionToSelf = false;
        AssetDatabase.SaveAssets();
        return ac;
    }

    [MenuItem("Saints/2 - Animator Controllers et prefabs des personnages")]
    public static void Tout()
    {
        var joueur = Creer("AC_Joueur", "Idle_Respiration_AvecSkin", "Marche", "Course", true, false);
        var zombie = Creer("AC_Zombie", "Zombie_Idle", "Zombie_Marche", null, false, true);
        var ennemi = Creer("AC_Ennemi", "Idle_Respiration_AvecSkin", "Marche", "Course", false, false);
        var pnj = Creer("AC_PNJ", "Idle_Respiration_AvecSkin", "Marche", "Course", false, false);
        var choix = new Dictionary<string, AnimatorController> {
            { "Boss_H", joueur }, { "Boss_F", joueur }, { "Zombie_Deneigeur", zombie },
            { "Inspecteur_SAAQ", ennemi }, { "Col_Bleu", ennemi }, { "Ti_Guy", pnj }, { "Ginette", pnj } };
        Directory.CreateDirectory(DossierPrefabs);
        int n = 0;
        foreach (var kv in choix)
        {
            string fbx = DossierPersos + kv.Key + "/" + kv.Key + ".fbx";
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (modele == null) { Debug.LogWarning("[Saints] FBX absent : " + fbx); continue; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = kv.Value;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(inst, DossierPrefabs + "P_" + kv.Key + ".prefab");
            Object.DestroyImmediate(inst);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Saints] 4 Animator Controllers + {n} prefabs dans {DossierPrefabs}");
    }
}
