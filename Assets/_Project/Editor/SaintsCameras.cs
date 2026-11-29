// Menu Saints/4 : cameras Cinemachine 3 (mise en scene, aucun code de gameplay)
//  - CM_Joueur_3ePersonne : orbite autour du joueur a la souris/manette (Input System, actions par defaut de Cinemachine),
//    cadrage epaule, et Deoccluder qui avance la camera quand un mur ou un banc de neige cache le joueur (collision camera).
//  - CM_Cine_* : plans fixes pour les cinematiques (priorite 0, desactives) ; un plan s'active avec SetActive(true).
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SaintsCameras
{
    [MenuItem("Saints/4 - Cameras Cinemachine (joueur + plans cinematiques)")]
    public static void Creer()
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogWarning("[Saints] pas de Main Camera : lancer Saints/1"); return; }
        if (cam.GetComponent<CinemachineBrain>() == null) cam.gameObject.AddComponent<CinemachineBrain>();

        var joueur = GameObject.Find("Joueur_Boss");
        if (joueur == null) { Debug.LogWarning("[Saints] pas de Joueur_Boss : lancer Saints/3"); return; }
        var cible = joueur.transform.Find("Cible_Camera");
        if (cible == null)
        {
            cible = new GameObject("Cible_Camera").transform;
            cible.SetParent(joueur.transform, false);
            cible.localPosition = new Vector3(0f, 1.55f, 0f);           // hauteur des epaules
        }

        var ancien = GameObject.Find("CM_Joueur_3ePersonne");
        if (ancien != null) Object.DestroyImmediate(ancien);
        var go = new GameObject("CM_Joueur_3ePersonne");
        var vcam = go.AddComponent<CinemachineCamera>();
        vcam.Follow = cible; vcam.LookAt = cible;
        vcam.Lens.FieldOfView = 55f; vcam.Lens.NearClipPlane = 0.1f; vcam.Lens.FarClipPlane = 1500f;
        var pr = vcam.Priority; pr.Enabled = true; pr.Value = 10; vcam.Priority = pr;

        var orb = go.AddComponent<CinemachineOrbitalFollow>();
        orb.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.ThreeRing;
        var o = orb.Orbits;
        o.Top = new Cinemachine3OrbitRig.Orbit { Height = 3.2f, Radius = 2.4f };
        o.Center = new Cinemachine3OrbitRig.Orbit { Height = 0.6f, Radius = 4.2f };
        o.Bottom = new Cinemachine3OrbitRig.Orbit { Height = -0.9f, Radius = 2.8f };
        orb.Orbits = o;

        var comp = go.AddComponent<CinemachineRotationComposer>();
        comp.TargetOffset = new Vector3(0.45f, 0.15f, 0f);                // regard legerement a droite : cadrage epaule
        go.AddComponent<CinemachineInputAxisController>();                // souris / stick droit (Input System)

        var deo = go.AddComponent<CinemachineDeoccluder>();
        var ao = deo.AvoidObstacles;
        ao.Enabled = true;
        ao.CameraRadius = 0.25f;
        ao.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
        ao.SmoothingTime = 0.2f;
        deo.AvoidObstacles = ao;
        deo.MinimumDistanceFromTarget = 0.4f;
        deo.IgnoreTag = "Player";

        Plans(joueur.transform.position);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("[Saints] camera 3e personne + plans cinematiques crees");
    }

    static void Plans(Vector3 p0)
    {
        var racine = GameObject.Find("Plans_Cinematiques");
        if (racine == null) racine = new GameObject("Plans_Cinematiques");
        for (int i = racine.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(racine.transform.GetChild(i).gameObject);
        Vector3 haut = PlusHautPoint();
        Plan(racine.transform, "CM_Cine_Panorama_MontRoyal", haut + new Vector3(0, 6, 0), p0 + Vector3.up * 20f, 50f);
        GameObject spawn = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name.StartsWith("SPAWN_ConeTueur")) { spawn = t.gameObject; break; }
        if (spawn != null)
            Plan(racine.transform, "CM_Cine_Chantier_Cones", spawn.transform.position + new Vector3(9, 2.2f, -7), spawn.transform.position + Vector3.up, 40f);
        Plan(racine.transform, "CM_Cine_Intro_Joueur", p0 + new Vector3(0.6f, 0.7f, 2.6f), p0 + Vector3.up * 1.5f, 35f);
    }

    static void Plan(Transform parent, string nom, Vector3 pos, Vector3 regard, float fov)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(regard - pos);
        var v = go.AddComponent<CinemachineCamera>();
        v.Lens.FieldOfView = fov;
        var pr = v.Priority; pr.Enabled = true; pr.Value = 0; v.Priority = pr;
        go.SetActive(false);
    }

    static Vector3 PlusHautPoint()
    {
        Vector3 best = new Vector3(0, 100, 0);
        var decor = GameObject.Find("Decor_MontRoyal_Alentours");
        if (decor == null) return best;
        foreach (var r in decor.GetComponentsInChildren<Renderer>())
            if (r.bounds.max.y > best.y && r.bounds.size.x < 2000f) best = new Vector3(r.bounds.center.x, r.bounds.max.y, r.bounds.center.z);
        return best;
    }
}
