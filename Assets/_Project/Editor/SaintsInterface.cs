// Outil d'éditeur : construit toute l'interface du jeu sur le Canvas « Interface ».
// Menu : Saints/8 - Construire l'interface. Il peut être relancé sans danger (il supprime puis recrée tout).
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class SaintsInterface
{
    const string cheminMelangeur = "Assets/_Project/Audio/MelangeurPrincipal.mixer";
    static readonly Color transparent = new Color(0f, 0f, 0f, 0f);

    [MenuItem("Saints/8 - Construire l'interface")]
    public static void construire()
    {
        GameObject ancienne = GameObject.Find("Interface");
        if (ancienne != null) { Object.DestroyImmediate(ancienne); }
        EventSystem[] anciensSystemes = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        foreach (EventSystem ancienSysteme in anciensSystemes) { Object.DestroyImmediate(ancienSysteme.gameObject); }

        GameObject canvasObjet = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObjet.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler echelle = canvasObjet.GetComponent<CanvasScaler>();
        echelle.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        echelle.referenceResolution = new Vector2(1920, 1080);
        echelle.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        echelle.matchWidthOrHeight = 0.5f;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        construireMenus(canvas);
        ConstructeurArmes.construire(canvas.transform);
        ConstructeurCarte.construire(canvas.transform);
        ordonnerLesCalques(canvas.transform);

        assignerGestionnaireJeu(canvas);
        preparerSelectionPersonnage();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[Saints/8] Interface construite : menus, paramètres, à propos, personnage, fin, téléphone, affichage, armes, carte.");
    }

    // Menu principal, paramètres, à propos, choix du personnage, fin, téléphone et affichage du joueur
    public static void construireMenus(Canvas canvas)
    {
        Transform racine = canvas.transform;
        GameObject objetCanvas = canvas.gameObject;

        AffichageConstruit affichage = construireAffichage(racine);
        TelephoneConstruit telephone = construireTelephone(racine);
        GameObject panneauMenu = construireMenuPrincipal(racine);
        ParametresConstruits parametres = construireParametres(racine);
        AProposConstruit apropos = construireAPropos(racine);
        GameObject panneauPersonnage = construirePersonnage(racine);
        FinConstruite fin = construireFin(racine);

        MenuPrincipal menu = objetCanvas.AddComponent<MenuPrincipal>();
        menu.panneauMenu = panneauMenu;
        menu.panneauParametres = parametres.panneau;
        menu.panneauAPropos = apropos.panneau;
        menu.panneauPersonnage = panneauPersonnage;
        menu.texteBoutonDemarrer = panneauMenu.transform.Find("BoutonDemarrer/Texte").GetComponent<TMP_Text>();
        definirChamp(menu, "texteAPropos", apropos.texteGauche);
        definirChamp(menu, "texteAProposControles", apropos.texteDroite);
        definirChamp(menu, "texteInfobulle", panneauMenu.transform.Find("BarreInfobulle/TexteInfobulle").GetComponent<TMP_Text>());

        Parametres composantParametres = objetCanvas.AddComponent<Parametres>();
        composantParametres.caseInversionY = parametres.caseInversion;
        composantParametres.curseurVolumeGeneral = parametres.volumeGeneral;
        composantParametres.curseurVolumeMusique = parametres.volumeMusique;
        composantParametres.curseurVolumeEffets = parametres.volumeEffets;
        composantParametres.curseurVolumeVoix = parametres.volumeVoix;
        composantParametres.melangeurAudio = AssetDatabase.LoadAssetAtPath<AudioMixer>(cheminMelangeur);

        EcranFin ecranFin = objetCanvas.AddComponent<EcranFin>();
        definirChamp(ecranFin, "panneauFin", fin.panneau);
        definirChamp(ecranFin, "imageBandeau", fin.bandeau);
        definirChamp(ecranFin, "texteTitre", fin.titre);
        definirChamp(ecranFin, "texteMessage", fin.message);

        AffichageJoueur affichageJoueur = objetCanvas.AddComponent<AffichageJoueur>();
        definirChamp(affichageJoueur, "imageBarreDeVie", affichage.barreDeVie);
        definirChamp(affichageJoueur, "texteVie", affichage.texteVie);
        definirChamp(affichageJoueur, "texteArgent", affichage.texteArgent);
        definirChamp(affichageJoueur, "texteNomArme", affichage.texteNomArme);
        definirChamp(affichageJoueur, "texteMunitions", affichage.texteMunitions);
        definirChamp(affichageJoueur, "texteObjectif", affichage.texteObjectif);
        definirChamp(affichageJoueur, "panneauObjectif", affichage.panneauObjectif);
        definirChamp(affichageJoueur, "panneauAffichage", affichage.panneau);
        definirChamp(affichageJoueur, "objetViseur", affichage.viseur);

        TelephoneMenu telephoneMenu = objetCanvas.AddComponent<TelephoneMenu>();
        definirChamp(telephoneMenu, "panneauTelephone", telephone.panneau);
        definirChamp(telephoneMenu, "texteTitreApplication", telephone.titre);
        definirChamp(telephoneMenu, "texteContenu", telephone.contenu);
        definirChamp(telephoneMenu, "boutonCarte", telephone.boutonCarte);
        definirChamp(telephoneMenu, "boutonMissions", telephone.boutonMissions);
        definirChamp(telephoneMenu, "boutonArmes", telephone.boutonArmes);
        definirChamp(telephoneMenu, "boutonBugs", telephone.boutonBugs);
        definirChamp(telephoneMenu, "boutonParametres", telephone.boutonParametres);
        definirChamp(telephoneMenu, "boutonFermer", telephone.boutonFermer);

        parametres.panneau.SetActive(false);
        apropos.panneau.SetActive(false);
        panneauPersonnage.SetActive(false);
        fin.panneau.SetActive(false);
        telephone.panneau.gameObject.SetActive(false);
    }

    class AffichageConstruit
    {
        public GameObject panneau, panneauObjectif, viseur;
        public Image barreDeVie;
        public TMP_Text texteVie, texteArgent, texteNomArme, texteMunitions, texteObjectif;
    }

    class TelephoneConstruit
    {
        public RectTransform panneau;
        public TMP_Text titre, contenu;
        public Button boutonCarte, boutonMissions, boutonArmes, boutonBugs, boutonParametres, boutonFermer;
    }

    class ParametresConstruits
    {
        public GameObject panneau;
        public Toggle caseInversion;
        public Slider volumeGeneral, volumeMusique, volumeEffets, volumeVoix;
    }

    class AProposConstruit
    {
        public GameObject panneau;
        public TMP_Text texteGauche, texteDroite;
    }

    class FinConstruite
    {
        public GameObject panneau;
        public Image bandeau;
        public TMP_Text titre, message;
    }

    // ---------- Affichage du joueur ----------
    static AffichageConstruit construireAffichage(Transform racine)
    {
        AffichageConstruit resultat = new AffichageConstruit();
        resultat.panneau = OutilsInterface.panneau(racine, "PanneauAffichage", transparent, Vector2.zero, Vector2.one);
        Transform affichage = resultat.panneau.transform;

        GameObject groupeVie = OutilsInterface.panneauIncline(affichage, "GroupeVie", transparent, new Vector2(0.015f, 0.03f), new Vector2(0.27f, 0.17f), 3f);
        resultat.texteArgent = OutilsInterface.titre(groupeVie.transform, "TexteArgent", "$ 150", 64f, TextAlignmentOptions.MidlineLeft, new Vector2(0.02f, 0.46f), new Vector2(1f, 1f));
        GameObject fondVie = OutilsInterface.panneau(groupeVie.transform, "FondVie", avecAlpha(OutilsInterface.noir, 0.78f), new Vector2(0f, 0.04f), new Vector2(1f, 0.42f));
        GameObject boiteNombre = OutilsInterface.panneau(fondVie.transform, "FondNombreVie", OutilsInterface.violet, Vector2.zero, new Vector2(0.17f, 1f));
        resultat.texteVie = OutilsInterface.titre(boiteNombre.transform, "TexteVie", "100", 34f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        GameObject barre = OutilsInterface.panneau(fondVie.transform, "BarreDeVie", OutilsInterface.bleuGlace, new Vector2(0.19f, 0.18f), new Vector2(0.985f, 0.82f));
        resultat.barreDeVie = barre.GetComponent<Image>();
        resultat.barreDeVie.type = Image.Type.Filled;
        resultat.barreDeVie.fillMethod = Image.FillMethod.Horizontal;
        resultat.barreDeVie.raycastTarget = false;

        GameObject groupeArme = OutilsInterface.panneauIncline(affichage, "GroupeArme", avecAlpha(OutilsInterface.noir, 0.78f), new Vector2(0.73f, 0.03f), new Vector2(0.985f, 0.15f), -3f);
        OutilsInterface.panneau(groupeArme.transform, "AccentArme", OutilsInterface.orange, new Vector2(0.985f, 0f), new Vector2(1f, 1f));
        resultat.texteNomArme = OutilsInterface.titre(groupeArme.transform, "TexteNomArme", "Mains nues", 44f, TextAlignmentOptions.MidlineRight, new Vector2(0.03f, 0.48f), new Vector2(0.95f, 1f));
        resultat.texteMunitions = OutilsInterface.titre(groupeArme.transform, "TexteMunitions", "", 50f, TextAlignmentOptions.MidlineRight, new Vector2(0.03f, 0f), new Vector2(0.95f, 0.5f));
        resultat.texteMunitions.color = OutilsInterface.orange;

        resultat.panneauObjectif = OutilsInterface.panneauIncline(affichage, "PanneauObjectif", avecAlpha(OutilsInterface.noir, 0.72f), new Vector2(0.015f, 0.72f), new Vector2(0.36f, 0.88f), -1.5f);
        OutilsInterface.panneau(resultat.panneauObjectif.transform, "AccentObjectif", OutilsInterface.orange, new Vector2(0f, 0f), new Vector2(0.012f, 1f));
        TMP_Text etiquetteObjectif = OutilsInterface.titre(resultat.panneauObjectif.transform, "EtiquetteObjectif", "Objectif", 28f, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.78f), new Vector2(0.6f, 0.98f));
        etiquetteObjectif.color = OutilsInterface.orange;
        resultat.texteObjectif = OutilsInterface.texte(resultat.panneauObjectif.transform, "TexteObjectif", "", 32f, TextAlignmentOptions.TopLeft, new Vector2(0.04f, 0.05f), new Vector2(0.97f, 0.78f));
        resultat.texteObjectif.enableAutoSizing = true;
        resultat.texteObjectif.fontSizeMin = 26f;
        resultat.texteObjectif.fontSizeMax = 32f;

        TMP_Text viseur = OutilsInterface.texte(affichage, "Viseur", "+", 44f, TextAlignmentOptions.Center, new Vector2(0.49f, 0.49f), new Vector2(0.51f, 0.53f));
        resultat.viseur = viseur.gameObject;
        return resultat;
    }

    // ---------- Téléphone ----------
    static TelephoneConstruit construireTelephone(Transform racine)
    {
        TelephoneConstruit resultat = new TelephoneConstruit();
        GameObject objet = new GameObject("Telephone", typeof(RectTransform));
        objet.transform.SetParent(racine, false);
        RectTransform rectangle = objet.GetComponent<RectTransform>();
        rectangle.anchorMin = new Vector2(0.695f, 0.03f);
        rectangle.anchorMax = new Vector2(0.985f, 0.76f);
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
        resultat.panneau = rectangle;

        GameObject corps = OutilsInterface.panneau(objet.transform, "Corps", OutilsInterface.noir, Vector2.zero, Vector2.one);
        arrondir(corps.GetComponent<Image>());
        GameObject ecran = OutilsInterface.panneau(objet.transform, "Ecran", new Color(0.14f, 0.08f, 0.22f, 1f), new Vector2(0.035f, 0.02f), new Vector2(0.965f, 0.975f));
        arrondir(ecran.GetComponent<Image>());
        GameObject entete = OutilsInterface.panneau(ecran.transform, "Entete", OutilsInterface.violet, new Vector2(0f, 0.9f), new Vector2(1f, 1f));
        OutilsInterface.panneau(ecran.transform, "LigneEntete", OutilsInterface.orange, new Vector2(0f, 0.895f), new Vector2(1f, 0.905f));
        resultat.titre = OutilsInterface.titre(entete.transform, "TexteTitreApplication", "Téléphone", 46f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

        resultat.boutonCarte = boutonTelephone(ecran.transform, "BoutonAppCarte", "Carte", 0, 0);
        resultat.boutonMissions = boutonTelephone(ecran.transform, "BoutonAppMissions", "Missions", 1, 0);
        resultat.boutonArmes = boutonTelephone(ecran.transform, "BoutonAppArmes", "Armes", 0, 1);
        resultat.boutonBugs = boutonTelephone(ecran.transform, "BoutonAppBugs", "Bugs", 1, 1);
        resultat.boutonParametres = boutonTelephone(ecran.transform, "BoutonAppParametres", "Paramètres", 0, 2);
        resultat.boutonFermer = boutonTelephone(ecran.transform, "BoutonAppFermer", "Fermer", 1, 2);

        resultat.contenu = OutilsInterface.texte(ecran.transform, "TexteContenu", "", 30f, TextAlignmentOptions.TopLeft, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.5f));
        resultat.contenu.enableAutoSizing = true;
        resultat.contenu.fontSizeMin = 26f;
        resultat.contenu.fontSizeMax = 30f;
        return resultat;
    }

    // Les applications forment une grille de 2 colonnes sur 3 rangées
    static Button boutonTelephone(Transform parent, string nom, string libelle, int colonne, int rangee)
    {
        float gauche = colonne == 0 ? 0.05f : 0.515f;
        float droite = colonne == 0 ? 0.485f : 0.95f;
        float haut = 0.855f - rangee * 0.115f;
        float bas = haut - 0.1f;
        Button bouton = OutilsInterface.bouton(parent, nom, libelle, new Vector2(gauche, bas), new Vector2(droite, haut));
        TMP_Text etiquette = bouton.transform.Find("Texte").GetComponent<TMP_Text>();
        etiquette.fontSize = 30f;
        etiquette.rectTransform.offsetMin = new Vector2(22f, 0f);
        etiquette.rectTransform.offsetMax = new Vector2(-6f, 0f);
        return bouton;
    }

    // ---------- Menu principal / pause ----------
    static GameObject construireMenuPrincipal(Transform racine)
    {
        GameObject menu = OutilsInterface.panneau(racine, "PanneauMenu", avecAlpha(OutilsInterface.noir, 0.45f), Vector2.zero, Vector2.one);
        Transform parent = menu.transform;

        OutilsInterface.panneauIncline(parent, "OmbreViolet", avecAlpha(OutilsInterface.noir, 0.5f), new Vector2(0.47f, -0.2f), new Vector2(0.5f, 1.2f), -6f);
        OutilsInterface.panneauIncline(parent, "PanneauViolet", avecAlpha(OutilsInterface.violet, 0.96f), new Vector2(-0.12f, -0.2f), new Vector2(0.47f, 1.2f), -6f);
        OutilsInterface.panneauIncline(parent, "BandeOrange", OutilsInterface.orange, new Vector2(0.47f, -0.2f), new Vector2(0.478f, 1.2f), -6f);

        GameObject logo = new GameObject("Logo", typeof(RectTransform));
        logo.transform.SetParent(parent, false);
        RectTransform rectangleLogo = logo.GetComponent<RectTransform>();
        rectangleLogo.anchorMin = new Vector2(0.03f, 0.63f);
        rectangleLogo.anchorMax = new Vector2(0.46f, 0.95f);
        rectangleLogo.offsetMin = Vector2.zero;
        rectangleLogo.offsetMax = Vector2.zero;
        rectangleLogo.localRotation = Quaternion.Euler(0f, 0f, -3f);
        fleurDeLys(logo.transform, "FleurDeLys", new Vector2(0.1f, 0.5f), 1f, OutilsInterface.orange);
        TMP_Text titreLogo = OutilsInterface.titre(logo.transform, "TitreLogo", "THE SAINTS\n<color=#FF7A1A>OF TABARNAK</color>", 88f, TextAlignmentOptions.MidlineLeft, new Vector2(0.22f, 0f), new Vector2(1f, 1f));
        titreLogo.lineSpacing = -10f;

        TMP_Text sousTitre = OutilsInterface.texte(parent, "SousTitre", "Montréal, 2037. Tout est gelé. Encore.", 32f, TextAlignmentOptions.MidlineLeft, new Vector2(0.045f, 0.565f), new Vector2(0.45f, 0.625f));
        sousTitre.fontStyle = FontStyles.Italic;

        string[] noms = { "BoutonDemarrer", "BoutonParametres", "BoutonAPropos", "BoutonQuitter" };
        string[] libelles = { "Démarrer", "Paramètres", "À propos", "Quitter" };
        for (int index = 0; index < noms.Length; index++)
        {
            float centre = 0.47f - index * 0.115f;
            OutilsInterface.bouton(parent, noms[index], libelles[index], new Vector2(0.045f, centre - 0.045f), new Vector2(0.4f, centre + 0.045f));
        }

        GameObject barre = OutilsInterface.panneau(parent, "BarreInfobulle", avecAlpha(OutilsInterface.noir, 0.88f), Vector2.zero, new Vector2(1f, 0.075f));
        OutilsInterface.panneau(barre.transform, "LigneInfobulle", OutilsInterface.orange, new Vector2(0f, 0.95f), new Vector2(1f, 1f));
        TMP_Text infobulle = OutilsInterface.texte(barre.transform, "TexteInfobulle", "", 34f, TextAlignmentOptions.MidlineLeft, new Vector2(0.03f, 0f), new Vector2(0.97f, 0.95f));
        infobulle.fontStyle = FontStyles.Italic;
        return menu;
    }

    // ---------- Paramètres ----------
    static ParametresConstruits construireParametres(Transform racine)
    {
        ParametresConstruits resultat = new ParametresConstruits();
        resultat.panneau = fondSecondaire(racine, "PanneauParametres");
        Transform parent = resultat.panneau.transform;
        OutilsInterface.titre(parent, "Titre", "Paramètres", 90f, TextAlignmentOptions.MidlineLeft, new Vector2(0.14f, 0.82f), new Vector2(0.86f, 0.95f));

        resultat.caseInversion = caseACocher(parent, "CaseInversionY", "Inverser l'axe Y de la souris", 0.72f);
        resultat.volumeGeneral = curseur(parent, "CurseurVolumeGeneral", "Volume général", 0.62f);
        resultat.volumeMusique = curseur(parent, "CurseurVolumeMusique", "Musique", 0.52f);
        resultat.volumeEffets = curseur(parent, "CurseurVolumeEffets", "Effets sonores", 0.42f);
        resultat.volumeVoix = curseur(parent, "CurseurVolumeVoix", "Voix", 0.32f);
        OutilsInterface.bouton(parent, "BoutonRetourParametres", "Retour", new Vector2(0.14f, 0.09f), new Vector2(0.38f, 0.18f));
        return resultat;
    }

    // ---------- À propos ----------
    static AProposConstruit construireAPropos(Transform racine)
    {
        AProposConstruit resultat = new AProposConstruit();
        resultat.panneau = fondSecondaire(racine, "PanneauAPropos");
        Transform parent = resultat.panneau.transform;
        OutilsInterface.titre(parent, "Titre", "À propos", 90f, TextAlignmentOptions.MidlineLeft, new Vector2(0.14f, 0.82f), new Vector2(0.86f, 0.95f));
        resultat.texteGauche = OutilsInterface.texte(parent, "TexteAPropos", "", 32f, TextAlignmentOptions.TopLeft, new Vector2(0.14f, 0.2f), new Vector2(0.5f, 0.8f));
        resultat.texteDroite = OutilsInterface.texte(parent, "TexteAProposControles", "", 32f, TextAlignmentOptions.TopLeft, new Vector2(0.53f, 0.2f), new Vector2(0.87f, 0.8f));
        OutilsInterface.bouton(parent, "BoutonRetourAPropos", "Retour", new Vector2(0.14f, 0.09f), new Vector2(0.38f, 0.18f));
        return resultat;
    }

    // ---------- Choix du personnage ----------
    static GameObject construirePersonnage(Transform racine)
    {
        GameObject panneau = fondSecondaire(racine, "PanneauPersonnage");
        Transform parent = panneau.transform;
        OutilsInterface.titre(parent, "Titre", "Choisis ton président(e)", 84f, TextAlignmentOptions.Center, new Vector2(0.08f, 0.8f), new Vector2(0.92f, 0.94f));
        carteDePersonnage(parent, "BoutonHomme", "Homme", new Vector2(0.14f, 0.25f), new Vector2(0.47f, 0.75f));
        carteDePersonnage(parent, "BoutonFemme", "Femme", new Vector2(0.53f, 0.25f), new Vector2(0.86f, 0.75f));
        OutilsInterface.bouton(parent, "BoutonRetourPersonnage", "Retour", new Vector2(0.14f, 0.09f), new Vector2(0.36f, 0.18f));
        return panneau;
    }

    static void carteDePersonnage(Transform parent, string nom, string libelle, Vector2 ancreMin, Vector2 ancreMax)
    {
        Button carte = OutilsInterface.bouton(parent, nom, libelle, ancreMin, ancreMax);
        TMP_Text etiquette = carte.transform.Find("Texte").GetComponent<TMP_Text>();
        etiquette.fontSize = 96f;
        etiquette.alignment = TextAlignmentOptions.Center;
        etiquette.rectTransform.anchorMin = new Vector2(0f, 0.08f);
        etiquette.rectTransform.anchorMax = new Vector2(1f, 0.34f);
        etiquette.rectTransform.offsetMin = Vector2.zero;
        etiquette.rectTransform.offsetMax = Vector2.zero;
        carte.GetComponent<EffetBoutonSaints>().decalageTexte = 0f;
        fleurDeLys(carte.transform, "FleurDeLys", new Vector2(0.5f, 0.68f), 1.1f, OutilsInterface.blanc);
    }

    // ---------- Fin de partie ----------
    static FinConstruite construireFin(Transform racine)
    {
        FinConstruite resultat = new FinConstruite();
        resultat.panneau = OutilsInterface.panneau(racine, "PanneauFin", avecAlpha(OutilsInterface.noir, 0.8f), Vector2.zero, Vector2.one);
        Transform parent = resultat.panneau.transform;
        GameObject bandeau = OutilsInterface.panneauIncline(parent, "Bandeau", avecAlpha(OutilsInterface.violet, 0.96f), new Vector2(-0.1f, 0.3f), new Vector2(1.1f, 0.76f), -4f);
        resultat.bandeau = bandeau.GetComponent<Image>();
        OutilsInterface.panneauIncline(parent, "LigneBandeau", OutilsInterface.orange, new Vector2(-0.1f, 0.755f), new Vector2(1.1f, 0.77f), -4f);
        resultat.titre = OutilsInterface.titre(parent, "TexteTitre", "Mission réussie", 150f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.5f), new Vector2(0.97f, 0.72f));
        resultat.message = OutilsInterface.texte(parent, "TexteMessage", "", 38f, TextAlignmentOptions.Center, new Vector2(0.15f, 0.33f), new Vector2(0.85f, 0.5f));
        resultat.message.fontStyle = FontStyles.Italic;
        OutilsInterface.bouton(parent, "BoutonRetourMenu", "Retour au menu", new Vector2(0.34f, 0.13f), new Vector2(0.66f, 0.23f));
        return resultat;
    }

    // Fond commun aux écrans secondaires : voile sombre et grand panneau violet incliné
    static GameObject fondSecondaire(Transform racine, string nom)
    {
        GameObject panneau = OutilsInterface.panneau(racine, nom, avecAlpha(OutilsInterface.noir, 0.75f), Vector2.zero, Vector2.one);
        OutilsInterface.panneauIncline(panneau.transform, "FondViolet", avecAlpha(OutilsInterface.violet, 0.97f), new Vector2(0.08f, -0.06f), new Vector2(0.92f, 1.06f), -3f);
        OutilsInterface.panneauIncline(panneau.transform, "BandeOrange", OutilsInterface.orange, new Vector2(0.08f, -0.06f), new Vector2(0.092f, 1.06f), -3f);
        return panneau;
    }

    // ---------- Contrôles des paramètres ----------
    static Slider curseur(Transform parent, string nom, string libelle, float centre)
    {
        OutilsInterface.titre(parent, nom + "_Libelle", libelle, 38f, TextAlignmentOptions.MidlineLeft, new Vector2(0.14f, centre - 0.04f), new Vector2(0.45f, centre + 0.04f));
        GameObject objet = DefaultControls.CreateSlider(ressourcesParDefaut());
        objet.name = nom;
        objet.transform.SetParent(parent, false);
        placer(objet.GetComponent<RectTransform>(), new Vector2(0.47f, centre - 0.025f), new Vector2(0.85f, centre + 0.025f));

        Slider composant = objet.GetComponent<Slider>();
        composant.minValue = 0.0001f;
        composant.maxValue = 1f;
        composant.value = 0.8f;

        colorier(objet.transform.Find("Background"), avecAlpha(OutilsInterface.noir, 0.9f));
        colorier(objet.transform.Find("Fill Area/Fill"), OutilsInterface.orange);
        colorier(objet.transform.Find("Handle Slide Area/Handle"), OutilsInterface.blanc);

        ColorBlock couleurs = composant.colors;
        couleurs.highlightedColor = new Color(1f, 0.8f, 0.55f);
        couleurs.selectedColor = new Color(1f, 0.8f, 0.55f);
        couleurs.pressedColor = new Color(0.8f, 0.5f, 0.2f);
        composant.colors = couleurs;
        return composant;
    }

    static Toggle caseACocher(Transform parent, string nom, string libelle, float centre)
    {
        OutilsInterface.titre(parent, nom + "_Libelle", libelle, 38f, TextAlignmentOptions.MidlineLeft, new Vector2(0.14f, centre - 0.04f), new Vector2(0.45f, centre + 0.04f));
        GameObject objet = DefaultControls.CreateToggle(ressourcesParDefaut());
        objet.name = nom;
        objet.transform.SetParent(parent, false);
        Transform etiquetteParDefaut = objet.transform.Find("Label");
        if (etiquetteParDefaut != null) { Object.DestroyImmediate(etiquetteParDefaut.gameObject); }
        placer(objet.GetComponent<RectTransform>(), new Vector2(0.47f, centre - 0.03f), new Vector2(0.5f, centre + 0.03f));

        Transform fond = objet.transform.Find("Background");
        placer((RectTransform)fond, Vector2.zero, Vector2.one);
        fond.GetComponent<Image>().color = Color.white;
        Transform coche = fond.Find("Checkmark");
        placer((RectTransform)coche, new Vector2(0.15f, 0.15f), new Vector2(0.85f, 0.85f));
        coche.GetComponent<Image>().color = OutilsInterface.blanc;

        Toggle composant = objet.GetComponent<Toggle>();
        composant.isOn = false;
        ColorBlock couleurs = composant.colors;
        couleurs.normalColor = new Color(0.22f, 0.22f, 0.3f, 1f);
        couleurs.highlightedColor = OutilsInterface.orange;
        couleurs.selectedColor = OutilsInterface.orange;
        couleurs.pressedColor = new Color(0.7f, 0.35f, 0.1f, 1f);
        composant.colors = couleurs;
        return composant;
    }

    static DefaultControls.Resources ressourcesParDefaut()
    {
        DefaultControls.Resources ressources = new DefaultControls.Resources();
        ressources.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        ressources.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        ressources.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        ressources.checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        return ressources;
    }

    // ---------- Fleur de lys dessinée avec des formes simples ----------
    static void fleurDeLys(Transform parent, string nom, Vector2 ancre, float echelle, Color couleur)
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform));
        objet.transform.SetParent(parent, false);
        RectTransform rectangle = objet.GetComponent<RectTransform>();
        rectangle.anchorMin = ancre;
        rectangle.anchorMax = ancre;
        rectangle.sizeDelta = new Vector2(200f, 260f);
        rectangle.localScale = new Vector3(echelle, echelle, 1f);

        losange(objet.transform, "PetaleCentre", new Vector2(0f, 35f), 62f, 180f, 0f, couleur);
        losange(objet.transform, "PetaleGauche", new Vector2(-55f, 10f), 52f, 140f, 38f, couleur);
        losange(objet.transform, "PetaleDroit", new Vector2(55f, 10f), 52f, 140f, -38f, couleur);
        losange(objet.transform, "FeuilleBasGauche", new Vector2(-48f, -85f), 36f, 100f, 58f, couleur);
        losange(objet.transform, "FeuilleBasDroite", new Vector2(48f, -85f), 36f, 100f, -58f, couleur);
        losange(objet.transform, "Pointe", new Vector2(0f, -100f), 40f, 90f, 0f, couleur);

        GameObject bande = new GameObject("Bande", typeof(RectTransform), typeof(Image));
        bande.transform.SetParent(objet.transform, false);
        RectTransform rectangleBande = bande.GetComponent<RectTransform>();
        rectangleBande.anchoredPosition = new Vector2(0f, -45f);
        rectangleBande.sizeDelta = new Vector2(150f, 24f);
        Image imageBande = bande.GetComponent<Image>();
        imageBande.sprite = OutilsInterface.spriteBlanc();
        imageBande.color = couleur;
        imageBande.raycastTarget = false;
    }

    // Un losange : un carré tourné de 45 degrés dans un support étiré, puis le support est incliné
    static void losange(Transform parent, string nom, Vector2 position, float largeur, float hauteur, float angle, Color couleur)
    {
        GameObject support = new GameObject(nom, typeof(RectTransform));
        support.transform.SetParent(parent, false);
        RectTransform rectangleSupport = support.GetComponent<RectTransform>();
        rectangleSupport.anchoredPosition = position;
        rectangleSupport.sizeDelta = Vector2.zero;
        rectangleSupport.localScale = new Vector3(largeur / 100f, hauteur / 100f, 1f);
        rectangleSupport.localRotation = Quaternion.Euler(0f, 0f, angle);

        GameObject carre = new GameObject("Carre", typeof(RectTransform), typeof(Image));
        carre.transform.SetParent(support.transform, false);
        RectTransform rectangleCarre = carre.GetComponent<RectTransform>();
        rectangleCarre.sizeDelta = new Vector2(70.71f, 70.71f);
        rectangleCarre.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image image = carre.GetComponent<Image>();
        image.sprite = OutilsInterface.spriteBlanc();
        image.color = couleur;
        image.raycastTarget = false;
    }

    // ---------- Petits outils ----------
    static Color avecAlpha(Color couleur, float alpha)
    {
        return new Color(couleur.r, couleur.g, couleur.b, alpha);
    }

    static void arrondir(Image image)
    {
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 2f;
    }

    static void colorier(Transform objet, Color couleur)
    {
        if (objet == null) { return; }
        Image image = objet.GetComponent<Image>();
        if (image != null) { image.color = couleur; }
    }

    static void placer(RectTransform rectangle, Vector2 ancreMin, Vector2 ancreMax)
    {
        rectangle.anchorMin = ancreMin;
        rectangle.anchorMax = ancreMax;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
    }

    static void definirChamp(Object cible, string nomChamp, Object valeur)
    {
        SerializedObject objetSerialise = new SerializedObject(cible);
        SerializedProperty propriete = objetSerialise.FindProperty(nomChamp);
        if (propriete == null)
        {
            Debug.LogWarning("[Saints/8] Champ introuvable : " + cible.GetType().Name + "." + nomChamp);
            return;
        }
        propriete.objectReferenceValue = valeur;
        objetSerialise.ApplyModifiedPropertiesWithoutUndo();
    }

    // Menus et écran de fin au-dessus de tout ; la carte du téléphone reste sous le téléphone
    static void ordonnerLesCalques(Transform racine)
    {
        Transform telephone = racine.Find("Telephone");
        Transform[] tousLesObjets = racine.GetComponentsInChildren<Transform>(true);
        foreach (Transform objet in tousLesObjets)
        {
            if (objet.name == "CarteTelephone" && objet.parent == racine && telephone != null)
            {
                objet.SetSiblingIndex(telephone.GetSiblingIndex());
                break;
            }
        }

        string[] noms = { "PanneauMenu", "PanneauParametres", "PanneauAPropos", "PanneauPersonnage", "PanneauFin" };
        foreach (string nom in noms)
        {
            Transform trouve = racine.Find(nom);
            if (trouve != null) { trouve.SetAsLastSibling(); }
        }
    }

    static void assignerGestionnaireJeu(Canvas canvas)
    {
        GameObject objetGestionnaire = GameObject.Find("Systemes/GestionnaireJeu");
        GestionnaireJeu gestionnaire = objetGestionnaire != null ? objetGestionnaire.GetComponent<GestionnaireJeu>() : Object.FindAnyObjectByType<GestionnaireJeu>();
        if (gestionnaire == null)
        {
            Debug.LogWarning("[Saints/8] GestionnaireJeu introuvable (objet Systemes/GestionnaireJeu).");
            return;
        }
        definirChamp(gestionnaire, "menuPrincipal", canvas.GetComponent<MenuPrincipal>());
        definirChamp(gestionnaire, "ecranFin", canvas.GetComponent<EcranFin>());
        definirChamp(gestionnaire, "gestionnaireMusique", Object.FindAnyObjectByType<GestionnaireMusique>());
        EditorUtility.SetDirty(gestionnaire);
    }

    // Branche les modèles Modele_Homme et Modele_Femme si SelectionPersonnage est déjà sur le joueur
    static void preparerSelectionPersonnage()
    {
        GameObject joueur = GameObject.FindGameObjectWithTag("Player");
        if (joueur == null) { return; }
        SelectionPersonnage selection = joueur.GetComponent<SelectionPersonnage>();
        if (selection == null) { selection = joueur.AddComponent<SelectionPersonnage>(); }
        Transform homme = joueur.transform.Find("Modele_Homme");
        Transform femme = joueur.transform.Find("Modele_Femme");
        if (homme != null) { definirChamp(selection, "modeleHomme", homme.gameObject); }
        if (femme != null) { definirChamp(selection, "modeleFemme", femme.gameObject); }
    }
}
