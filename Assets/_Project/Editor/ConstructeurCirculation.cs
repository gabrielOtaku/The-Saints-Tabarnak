using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Place des autos garées le long des trottoirs et des panneaux aux coins de rue, en lisant le maillage des routes
public static class ConstructeurCirculation
{
    const string dossierVehicules = "Assets/_Project/Models/Vehicules/";
    const string dossierPanneaux = "Assets/_Project/Models/Signalisation/";
    const int nombreMaximumAutos = 340;
    const int nombreMaximumPanneaux = 150;
    const float rayonPointInteret = 250f;
    static System.Text.StringBuilder journal = new System.Text.StringBuilder();

    class Bordure
    {
        public Vector3 debut;
        public Vector3 fin;
        public Vector3 versLaRue;
        public bool grandeRue;
    }

    [MenuItem("Saints/12 - Autos et signalisation")]
    public static void placerAutosEtPanneaux()
    {
        journal.Clear();
        Random.InitState(2037);
        GameObject ancien = GameObject.Find("Circulation");
        if (ancien != null) { Object.DestroyImmediate(ancien); }
        GameObject racine = new GameObject("Circulation");
        Transform autos = new GameObject("Autos").transform;
        autos.SetParent(racine.transform);
        Transform panneaux = new GameObject("Signalisation").transform;
        panneaux.SetParent(racine.transform);
        Physics.SyncTransforms();

        List<Vector3> pointsInteret = new List<Vector3>();
        List<Vector3> zonesLibres = new List<Vector3>();
        trouverLesPointsImportants(pointsInteret, zonesLibres);

        List<Bordure> bordures = trouverLesBordures();
        journal.AppendLine("Bordures de trottoir trouvées : " + bordures.Count);
        melanger(bordures);

        int nombreAutos = placerLesAutos(bordures, autos, pointsInteret, zonesLibres);
        int nombrePanneaux = placerLesPanneaux(bordures, panneaux, pointsInteret, zonesLibres);
        journal.AppendLine("Autos garées : " + nombreAutos + ", panneaux et feux : " + nombrePanneaux);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Saints/12] Terminé :\n" + journal);
    }

    static void trouverLesPointsImportants(List<Vector3> pointsInteret, List<Vector3> zonesLibres)
    {
        foreach (Transform objet in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string nom = objet.name;
            bool important = nom.StartsWith("MissionMarker") || nom.StartsWith("PNJ_") || nom == "JoueurPrincipal" || nom == "MagasinArmes";
            if (important)
            {
                pointsInteret.Add(objet.position);
                zonesLibres.Add(objet.position);
            }
            if (nom.StartsWith("Clocher_") && nom.EndsWith("_Porte"))
            {
                zonesLibres.Add(objet.position);
            }
            if (nom.StartsWith("Bug_"))
            {
                zonesLibres.Add(objet.position);
            }
        }
    }

    // Une bordure est un côté de triangle de route qu'aucun autre triangle ne partage, avec du trottoir de l'autre côté
    static List<Bordure> trouverLesBordures()
    {
        List<Bordure> resultat = new List<Bordure>();
        foreach (MeshFilter filtre in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
        {
            if (!filtre.name.StartsWith("Rues_roads") || filtre.name.Contains("pedestrian") || filtre.sharedMesh == null)
            {
                continue;
            }
            bool grandeRue = filtre.name.Contains("primary") || filtre.name.Contains("secondary") || filtre.name.Contains("trunk");
            Vector3[] sommets = filtre.sharedMesh.vertices;
            int[] triangles = filtre.sharedMesh.triangles;
            Vector3[] sommetsMonde = new Vector3[sommets.Length];
            for (int index = 0; index < sommets.Length; index++)
            {
                sommetsMonde[index] = filtre.transform.TransformPoint(sommets[index]);
            }

            Dictionary<string, int> compteCotes = new Dictionary<string, int>();
            for (int index = 0; index < triangles.Length; index += 3)
            {
                for (int cote = 0; cote < 3; cote++)
                {
                    string cle = cleDuCote(sommetsMonde[triangles[index + cote]], sommetsMonde[triangles[index + (cote + 1) % 3]]);
                    int compte = 0;
                    compteCotes.TryGetValue(cle, out compte);
                    compteCotes[cle] = compte + 1;
                }
            }

            for (int index = 0; index < triangles.Length; index += 3)
            {
                for (int cote = 0; cote < 3; cote++)
                {
                    Vector3 premier = sommetsMonde[triangles[index + cote]];
                    Vector3 second = sommetsMonde[triangles[index + (cote + 1) % 3]];
                    Vector3 troisieme = sommetsMonde[triangles[index + (cote + 2) % 3]];
                    if (compteCotes[cleDuCote(premier, second)] != 1 || Vector3.Distance(premier, second) < 4f)
                    {
                        continue;
                    }
                    Vector3 direction = second - premier;
                    direction.y = 0f;
                    direction.Normalize();
                    Vector3 versLaRue = troisieme - premier;
                    versLaRue.y = 0f;
                    versLaRue = versLaRue - direction * Vector3.Dot(versLaRue, direction);
                    if (versLaRue.sqrMagnitude < 0.0001f)
                    {
                        continue;
                    }
                    versLaRue.Normalize();
                    Vector3 milieu = (premier + second) * 0.5f;
                    if (estDeLaRoute(milieu - versLaRue * 0.9f) || !estDeLaRoute(milieu + versLaRue * 2.5f))
                    {
                        continue;
                    }
                    Bordure bordure = new Bordure();
                    bordure.debut = premier;
                    bordure.fin = second;
                    bordure.versLaRue = versLaRue;
                    bordure.grandeRue = grandeRue;
                    resultat.Add(bordure);
                }
            }
        }
        return resultat;
    }

    static string cleDuCote(Vector3 premier, Vector3 second)
    {
        string clePremier = Mathf.RoundToInt(premier.x * 20f) + "_" + Mathf.RoundToInt(premier.z * 20f);
        string cleSecond = Mathf.RoundToInt(second.x * 20f) + "_" + Mathf.RoundToInt(second.z * 20f);
        if (string.CompareOrdinal(clePremier, cleSecond) < 0)
        {
            return clePremier + "|" + cleSecond;
        }
        return cleSecond + "|" + clePremier;
    }

    static bool estDeLaRoute(Vector3 point)
    {
        RaycastHit touche;
        if (!Physics.Raycast(point + Vector3.up * 4f, Vector3.down, out touche, 10f, ~0, QueryTriggerInteraction.Ignore))
        {
            return false;
        }
        return touche.collider.name.StartsWith("Rues_roads") && !touche.collider.name.Contains("pedestrian");
    }

    static bool hauteurDuSol(Vector3 point, out float hauteur)
    {
        hauteur = point.y;
        RaycastHit touche;
        if (!Physics.Raycast(point + Vector3.up * 4f, Vector3.down, out touche, 10f, ~0, QueryTriggerInteraction.Ignore))
        {
            return false;
        }
        hauteur = touche.point.y;
        return true;
    }

    static void melanger(List<Bordure> liste)
    {
        for (int index = liste.Count - 1; index > 0; index--)
        {
            int autre = Random.Range(0, index + 1);
            Bordure temporaire = liste[index];
            liste[index] = liste[autre];
            liste[autre] = temporaire;
        }
    }

    static float distanceLaPlusProche(Vector3 point, List<Vector3> points)
    {
        float plusProche = float.MaxValue;
        foreach (Vector3 autre in points)
        {
            float distance = Vector3.Distance(new Vector3(point.x, 0f, point.z), new Vector3(autre.x, 0f, autre.z));
            if (distance < plusProche) { plusProche = distance; }
        }
        return plusProche;
    }

    // Plus dense près des missions, clairsemé ailleurs
    static bool tirageSelonLaZone(Vector3 point, List<Vector3> pointsInteret, float chanceProche, float chanceLoin)
    {
        if (distanceLaPlusProche(point, pointsInteret) < rayonPointInteret)
        {
            return Random.value < chanceProche;
        }
        return Random.value < chanceLoin;
    }

    static int placerLesAutos(List<Bordure> bordures, Transform parent, List<Vector3> pointsInteret, List<Vector3> zonesLibres)
    {
        string[] noms = { "Auto_Berline_Bleue", "Auto_Berline_Grise", "Auto_Berline_Rouge", "Auto_Berline_Grise", "Auto_VUS", "Auto_VUS", "Auto_Pickup", "Auto_Taxi", "Auto_Police" };
        List<GameObject> modeles = new List<GameObject>();
        foreach (string nom in noms)
        {
            GameObject modele = AssetDatabase.LoadAssetAtPath<GameObject>(dossierVehicules + nom + ".fbx");
            if (modele != null) { modeles.Add(modele); }
        }
        if (modeles.Count == 0)
        {
            journal.AppendLine("Aucun modèle d'auto dans " + dossierVehicules);
            return 0;
        }

        int nombre = 0;
        foreach (Bordure bordure in bordures)
        {
            float longueur = Vector3.Distance(bordure.debut, bordure.fin);
            if (longueur < 9f)
            {
                continue;
            }
            Vector3 direction = (bordure.fin - bordure.debut).normalized;
            for (float avance = 4.5f; avance < longueur - 4.5f; avance += 6.5f)
            {
                if (nombre >= nombreMaximumAutos)
                {
                    return nombre;
                }
                Vector3 position = bordure.debut + direction * avance + bordure.versLaRue * 1.25f;
                if (distanceLaPlusProche(position, zonesLibres) < 18f || !tirageSelonLaZone(position, pointsInteret, 0.55f, 0.025f))
                {
                    continue;
                }
                Vector3 trottoir = position - bordure.versLaRue * 2.2f;
                if (estDeLaRoute(trottoir + direction * 3f) || estDeLaRoute(trottoir - direction * 3f))
                {
                    continue;
                }
                float hauteur;
                if (!hauteurDuSol(position, out hauteur) || !estDeLaRoute(position))
                {
                    continue;
                }
                position.y = hauteur;
                Vector3 avant = Vector3.Cross(Vector3.up, bordure.versLaRue);
                Quaternion rotation = Quaternion.LookRotation(avant) * Quaternion.Euler(0f, Random.Range(-3f, 3f), 0f);
                if (estEncombre(position + Vector3.up * 1f, new Vector3(1.1f, 0.6f, 2.5f), rotation))
                {
                    continue;
                }
                GameObject modele = modeles[Random.Range(0, modeles.Count)];
                creerObjet(modele, parent, position, rotation, true);
                nombre++;
            }
        }
        return nombre;
    }

    static int placerLesPanneaux(List<Bordure> bordures, Transform parent, List<Vector3> pointsInteret, List<Vector3> zonesLibres)
    {
        GameObject arret = AssetDatabase.LoadAssetAtPath<GameObject>(dossierPanneaux + "Panneau_Arret.fbx");
        GameObject feu = AssetDatabase.LoadAssetAtPath<GameObject>(dossierPanneaux + "Feu_Circulation.fbx");
        GameObject[] panneauxDeRue = {
            AssetDatabase.LoadAssetAtPath<GameObject>(dossierPanneaux + "Panneau_Stationnement.fbx"),
            AssetDatabase.LoadAssetAtPath<GameObject>(dossierPanneaux + "Panneau_Stationnement.fbx"),
            AssetDatabase.LoadAssetAtPath<GameObject>(dossierPanneaux + "Panneau_Vitesse_50.fbx"),
            AssetDatabase.LoadAssetAtPath<GameObject>(dossierPanneaux + "Panneau_Sens_Unique.fbx"),
            AssetDatabase.LoadAssetAtPath<GameObject>(dossierPanneaux + "Borne_Fontaine.fbx") };

        int nombre = 0;
        List<Vector3> coinsUtilises = new List<Vector3>();
        foreach (Bordure bordure in bordures)
        {
            if (nombre >= nombreMaximumPanneaux)
            {
                break;
            }
            Vector3 direction = (bordure.fin - bordure.debut).normalized;
            Vector3 avantDesAutos = Vector3.Cross(Vector3.up, bordure.versLaRue);
            Vector3 coin = bordure.fin;
            if (Vector3.Dot(avantDesAutos, direction) < 0f)
            {
                coin = bordure.debut;
            }

            Vector3 positionCoin = coin - bordure.versLaRue * 1.2f - avantDesAutos * 1.5f;
            bool intersectionDevant = estDeLaRoute(coin + avantDesAutos * 3f - bordure.versLaRue * 1.5f);
            bool coinLibre = intersectionDevant && distanceLaPlusProche(positionCoin, coinsUtilises) > 20f && distanceLaPlusProche(positionCoin, zonesLibres) > 10f;
            if (coinLibre && tirageSelonLaZone(positionCoin, pointsInteret, 0.5f, 0.08f) && poserAuSol(ref positionCoin))
            {
                Quaternion faceAuxAutos = Quaternion.LookRotation(-avantDesAutos);
                GameObject modeleCoin = arret;
                if (bordure.grandeRue && feu != null)
                {
                    modeleCoin = feu;
                }
                if (modeleCoin != null && !estEncombre(positionCoin + Vector3.up * 1.2f, new Vector3(0.25f, 1f, 0.25f), faceAuxAutos))
                {
                    creerObjet(modeleCoin, parent, positionCoin, faceAuxAutos, false);
                    coinsUtilises.Add(positionCoin);
                    nombre++;
                }
            }

            float longueur = Vector3.Distance(bordure.debut, bordure.fin);
            if (longueur < 25f || nombre >= nombreMaximumPanneaux)
            {
                continue;
            }
            Vector3 positionRue = (bordure.debut + bordure.fin) * 0.5f - bordure.versLaRue * 0.9f;
            if (distanceLaPlusProche(positionRue, zonesLibres) < 10f || !tirageSelonLaZone(positionRue, pointsInteret, 0.35f, 0.05f) || !poserAuSol(ref positionRue))
            {
                continue;
            }
            GameObject modeleRue = panneauxDeRue[Random.Range(0, panneauxDeRue.Length)];
            Quaternion rotationRue = Quaternion.LookRotation(-avantDesAutos);
            if (modeleRue != null && !estEncombre(positionRue + Vector3.up * 1.2f, new Vector3(0.25f, 1f, 0.25f), rotationRue))
            {
                creerObjet(modeleRue, parent, positionRue, rotationRue, false);
                nombre++;
            }
        }
        return nombre;
    }

    static bool poserAuSol(ref Vector3 position)
    {
        float hauteur;
        if (!hauteurDuSol(position, out hauteur) || estDeLaRoute(position))
        {
            return false;
        }
        position.y = hauteur;
        return true;
    }

    // Vrai si un bâtiment, un poteau ou une autre auto occupe déjà la place (le sol et la neige ne comptent pas)
    static bool estEncombre(Vector3 centre, Vector3 demiTaille, Quaternion rotation)
    {
        foreach (Collider collision in Physics.OverlapBox(centre, demiTaille, rotation, ~0, QueryTriggerInteraction.Ignore))
        {
            string nom = collision.name;
            if (nom.StartsWith("Rues_") || nom.StartsWith("Terrain") || nom.StartsWith("Details_Bancs_Neige"))
            {
                continue;
            }
            return true;
        }
        return false;
    }

    static GameObject creerObjet(GameObject modele, Transform parent, Vector3 position, Quaternion rotation, bool estUneAuto)
    {
        GameObject objet = (GameObject)PrefabUtility.InstantiatePrefab(modele);
        objet.transform.SetParent(parent, false);
        objet.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Bounds limites = new Bounds(Vector3.zero, Vector3.zero);
        bool premier = true;
        foreach (Renderer rendu in objet.GetComponentsInChildren<Renderer>())
        {
            if (premier) { limites = rendu.bounds; premier = false; }
            else { limites.Encapsulate(rendu.bounds); }
        }
        if (estUneAuto)
        {
            BoxCollider boite = objet.AddComponent<BoxCollider>();
            boite.center = limites.center;
            boite.size = new Vector3(limites.size.x * 0.9f, limites.size.y, limites.size.z);
        }
        else
        {
            CapsuleCollider poteau = objet.AddComponent<CapsuleCollider>();
            poteau.radius = 0.12f;
            poteau.height = limites.size.y;
            poteau.center = new Vector3(0f, limites.size.y * 0.5f, 0f);
        }
        objet.transform.SetPositionAndRotation(position, rotation);
        GameObjectUtility.SetStaticEditorFlags(objet, StaticEditorFlags.BatchingStatic);
        foreach (Transform enfant in objet.GetComponentsInChildren<Transform>())
        {
            GameObjectUtility.SetStaticEditorFlags(enfant.gameObject, StaticEditorFlags.BatchingStatic);
        }
        Physics.SyncTransforms();
        return objet;
    }
}
