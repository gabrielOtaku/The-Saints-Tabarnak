using UnityEngine;
using System.Collections.Generic;
using Unity.Cinemachine;

// Les 4 bugs volontaires (pour le côté parodie). Jamais dans les menus, la pause ou l'écran de fin.
public class GestionnaireGlitch : MonoBehaviour
{
    private enum TypeGlitch { Aucun, Flotte, Clignotement, ChampDeVision, PoseDeMannequin }

    [Header("Fréquence (en secondes)")]
    [SerializeField] private float delaiMinimum = 40f;
    [SerializeField] private float delaiMaximum = 90f;

    [Header("Réglages")]
    [SerializeField] private bool glitchsActifs = true;
    [SerializeField] private bool toucheDeTestActive = true;

    private TypeGlitch glitchEnCours = TypeGlitch.Aucun;
    private float tempsAvantProchainGlitch;
    private float tempsRestantGlitch;
    private float minuteurDuGlitch;
    private bool etatAlterne;

    private GameObject joueur;
    private Animator animateur;

    private Transform modeleVisuel;
    private Vector3 positionLocaleDeDepart;

    private List<Renderer> rendusDuJoueur = new List<Renderer>();

    private CinemachineCamera cameraCinemachine;
    private Camera cameraPrincipale;
    private float champDeVisionDeDepart;

    private void Start()
    {
        tempsAvantProchainGlitch = Random.Range(delaiMinimum, delaiMaximum);
    }

    private void Update()
    {
        bool enJeu = GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu;
        if (!enJeu)
        {
            if (glitchEnCours != TypeGlitch.Aucun)
            {
                annulerGlitch();
            }
            return;
        }

        if (glitchEnCours != TypeGlitch.Aucun)
        {
            mettreAJourGlitch();
            return;
        }

        if (GestionnaireJeu.instance.interfaceOuverte)
        {
            return;
        }

        if (toucheDeTestActive && Input.GetKeyDown(KeyCode.F9))
        {
            declencherGlitchAleatoire();
            return;
        }

        if (!glitchsActifs)
        {
            return;
        }

        tempsAvantProchainGlitch -= Time.deltaTime;
        if (tempsAvantProchainGlitch <= 0f)
        {
            declencherGlitchAleatoire();
        }
    }

    private void OnDisable()
    {
        annulerGlitch();
    }

    private void declencherGlitchAleatoire()
    {
        tempsAvantProchainGlitch = Random.Range(delaiMinimum, delaiMaximum);

        joueur = GameObject.FindGameObjectWithTag("Player");
        if (joueur == null)
        {
            return;
        }

        Sante santeJoueur = joueur.GetComponent<Sante>();
        if (santeJoueur != null && santeJoueur.estMort)
        {
            return;
        }

        animateur = joueur.GetComponentInChildren<Animator>();

        int choix = Random.Range(0, 4);
        if (choix == 0)
        {
            commencerFlotte();
        }
        else if (choix == 1)
        {
            commencerClignotement();
        }
        else if (choix == 2)
        {
            commencerChampDeVision();
        }
        else
        {
            commencerPoseDeMannequin();
        }

        if (glitchEnCours != TypeGlitch.Aucun && BoiteDialogue.instance != null)
        {
            BoiteDialogue.instance.afficherReplique("MAÎTRE DU JEU", "C'est pas un bug, c'est une fonctionnalité.");
        }
    }

    private void commencerFlotte()
    {
        if (animateur == null || animateur.transform == joueur.transform)
        {
            return;
        }
        modeleVisuel = animateur.transform;
        positionLocaleDeDepart = modeleVisuel.localPosition;
        tempsRestantGlitch = 1f;
        glitchEnCours = TypeGlitch.Flotte;
    }

    private void commencerClignotement()
    {
        rendusDuJoueur.Clear();
        Renderer[] tousLesRendus = joueur.GetComponentsInChildren<Renderer>();
        foreach (Renderer rendu in tousLesRendus)
        {
            if (rendu.enabled)
            {
                rendusDuJoueur.Add(rendu);
            }
        }
        if (rendusDuJoueur.Count == 0)
        {
            return;
        }
        tempsRestantGlitch = 1.5f;
        minuteurDuGlitch = 0f;
        etatAlterne = false;
        glitchEnCours = TypeGlitch.Clignotement;
    }

    private void commencerChampDeVision()
    {
        // La caméra Cinemachine écrase le champ de vision de la vraie caméra : on modifie donc la Cinemachine
        cameraCinemachine = null;
        cameraPrincipale = null;

        GameObject objetCamera = GameObject.Find("CM_Joueur_3ePersonne");
        if (objetCamera != null)
        {
            cameraCinemachine = objetCamera.GetComponent<CinemachineCamera>();
        }
        if (cameraCinemachine == null)
        {
            cameraCinemachine = FindFirstObjectByType<CinemachineCamera>();
        }

        if (cameraCinemachine != null)
        {
            champDeVisionDeDepart = cameraCinemachine.Lens.FieldOfView;
        }
        else
        {
            cameraPrincipale = Camera.main;
            if (cameraPrincipale == null)
            {
                return;
            }
            champDeVisionDeDepart = cameraPrincipale.fieldOfView;
        }

        tempsRestantGlitch = 1.5f;
        minuteurDuGlitch = 0f;
        etatAlterne = false;
        glitchEnCours = TypeGlitch.ChampDeVision;
    }

    private void commencerPoseDeMannequin()
    {
        if (animateur == null)
        {
            return;
        }
        animateur.Rebind();
        animateur.enabled = false;
        tempsRestantGlitch = 0.8f;
        glitchEnCours = TypeGlitch.PoseDeMannequin;
    }

    // Fait avancer le glitch en cours et le termine quand le temps est écoulé
    private void mettreAJourGlitch()
    {
        tempsRestantGlitch -= Time.deltaTime;

        if (glitchEnCours == TypeGlitch.Flotte)
        {
            if (modeleVisuel != null)
            {
                float hauteur = 1.2f + Mathf.Sin(Time.time * 8f) * 0.15f;
                modeleVisuel.localPosition = positionLocaleDeDepart + Vector3.up * hauteur;
            }
        }
        else if (glitchEnCours == TypeGlitch.Clignotement)
        {
            minuteurDuGlitch -= Time.deltaTime;
            if (minuteurDuGlitch <= 0f)
            {
                minuteurDuGlitch = 0.1f;
                etatAlterne = !etatAlterne;
                foreach (Renderer rendu in rendusDuJoueur)
                {
                    if (rendu != null)
                    {
                        rendu.enabled = !etatAlterne;
                    }
                }
            }
        }
        else if (glitchEnCours == TypeGlitch.ChampDeVision)
        {
            minuteurDuGlitch -= Time.deltaTime;
            if (minuteurDuGlitch <= 0f)
            {
                minuteurDuGlitch = 0.25f;
                etatAlterne = !etatAlterne;
                if (etatAlterne)
                {
                    appliquerChampDeVision(champDeVisionDeDepart + 35f);
                }
                else
                {
                    appliquerChampDeVision(champDeVisionDeDepart - 15f);
                }
            }
        }

        if (tempsRestantGlitch <= 0f)
        {
            annulerGlitch();
        }
    }

    private void appliquerChampDeVision(float nouvelleValeur)
    {
        if (cameraCinemachine != null)
        {
            LensSettings lentille = cameraCinemachine.Lens;
            lentille.FieldOfView = nouvelleValeur;
            cameraCinemachine.Lens = lentille;
        }
        else if (cameraPrincipale != null)
        {
            cameraPrincipale.fieldOfView = nouvelleValeur;
        }
    }

    // Remet tout comme avant le glitch (appelée à la fin, ou si on quitte le jeu)
    private void annulerGlitch()
    {
        if (glitchEnCours == TypeGlitch.Flotte)
        {
            if (modeleVisuel != null)
            {
                modeleVisuel.localPosition = positionLocaleDeDepart;
            }
        }
        else if (glitchEnCours == TypeGlitch.Clignotement)
        {
            foreach (Renderer rendu in rendusDuJoueur)
            {
                if (rendu != null)
                {
                    rendu.enabled = true;
                }
            }
        }
        else if (glitchEnCours == TypeGlitch.ChampDeVision)
        {
            appliquerChampDeVision(champDeVisionDeDepart);
        }
        else if (glitchEnCours == TypeGlitch.PoseDeMannequin)
        {
            if (animateur != null)
            {
                animateur.enabled = true;
            }
        }

        glitchEnCours = TypeGlitch.Aucun;
    }
}
