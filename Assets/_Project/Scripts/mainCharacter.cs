using System.Runtime.CompilerServices;
using UnityEngine;

public class mainCharacter : MonoBehaviour
{
    private bool gameIsRunning;
    private bool playerIsGrounded;
    private bool playerIsJumping;
    private float deplacementHorizontal;
    private float deplacementVertical;
    private Vector3 deplacementVecteur;
    private Rigidbody rigibody;
    private float rotationX;
    private float rotationY;

    [Header("Déplacements")]
    [ContextMenuItem("Vitesse MAX !", "vaVite")]
    [SerializeField][Range(1000.0f, 5000.0f)] private float speed;
    [Header("Rotation")]
    [SerializeField][Range(1000.0f, 5000.0f)] private float rotationSpeed;
    [Header("Inversion Caméra")]
    [SerializeField] private bool inversionY;
    private Camera cameraPrincipale;
    private Camera cameraTop;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rigibody = GetComponent<Rigidbody>();
        cameraPrincipale = GameObject.Find("Main Camera").GetComponent<Camera>();
        cameraTop = GameObject.Find("Camera Top").GetComponent<Camera>();
        gameIsRunning = false;
        playerIsGrounded = false;
        playerIsJumping = false;
        deplacementHorizontal = 0.0f;
        deplacementVertical = 0.0f;

        rotationX = 0.0f;
        rotationY = 0.0f;
        //rotationSpeed = 1000.0f;
        //speed = 1000.0f;
        //inversionY = false;


        objetEnfants();
    }

    // Update is called once per frame
    void Update()
    {
        //if (GetComponent<Rigidbody>().IsSleeping())
        //{
        //    Debug.Log("Le joueur est immobile.");
        //}

        if (!gameIsRunning && GetComponent<Rigidbody>().linearVelocity.y == 0)
        {
            gameIsRunning = true;
            playerIsGrounded = true;
        }

        if (playerIsGrounded && !playerIsJumping && Input.GetKeyDown(KeyCode.Space))
        {
            //Debug.Log("Nous allons bientot faire sauter notre personnage !");
            playerIsJumping = true;
        }

        // Déplacement horizontal du joueur
        deplacementHorizontal = Input.GetAxis("Horizontal");

        // Déplacement vertical du joueur
        deplacementVertical = Input.GetAxis("Vertical");
        deplacementVecteur = new Vector3(deplacementHorizontal, rigibody.linearVelocity.y, deplacementVertical);
        deplacementVecteur.x *= speed * Time.deltaTime;
        deplacementVecteur.z *= speed * Time.deltaTime;
        deplacementVecteur = transform.rotation * deplacementVecteur;


        // Rotation du joueur
        if (gameIsRunning)
        {
            rotationX = Input.GetAxis("Mouse X");
            rotationY = -Input.GetAxis("Mouse Y");

            if (inversionY)
            {
                rotationY *= -1;
            }
        }
    }
    private void FixedUpdate()
    {
        if (!playerIsGrounded && playerIsJumping && GetComponent<Rigidbody>().linearVelocity.y == 0)
        {
            playerIsJumping = true;
            playerIsGrounded = false;
        }

        if (playerIsGrounded && playerIsJumping)
        {
            GetComponent<Rigidbody>().AddForce(Vector3.up * 5, ForceMode.VelocityChange);
            playerIsGrounded = false;
        }

        //// Déplacement horizontal du joueur
        //GetComponent<Rigidbody>().linearVelocity = new Vector3(deplacementHorizontal,GetComponent<Rigidbody>().linearVelocity.y,deplacementVertical);
        rigibody.linearVelocity = new Vector3(deplacementVecteur.x, deplacementVecteur.y, deplacementVecteur.z);

        // Rotation du joueur
        transform.Rotate(0, rotationX * rotationSpeed * Time.deltaTime, 0);
    }
    private void LateUpdate()
    {
        // Rotation de la caméra
        cameraPrincipale.transform.Rotate(rotationY * rotationSpeed * Time.deltaTime, 0, 0);
        zoomCamera();
    }
    [ContextMenu("Effectuer des tests")]
    private void EffectuerDesTests()
    {
        Debug.Log("Effectuer des tests");
        Debug.Log("Vitesse de déplacement : " + speed);
        Debug.Log("Vitesse de rotation : " + rotationSpeed);
        Debug.Log("Inversion de la caméra : " + inversionY);
    }

    private void vaVite()
    {
        speed = 5000.0f;
    }

    private void objetEnfants()
    {
        int nombreEnfants = transform.childCount;
        Debug.Log("Nombre d'enfants : " + nombreEnfants.ToString());
        Transform[] enfants = GetComponentsInChildren<Transform>();
        Debug.Log("enfants : " + enfants.Length.ToString());
        foreach (Transform transform in enfants)
        {
            Debug.Log("Nom de l'enfant : " + transform.name);
        }
    }

    private void zoomCamera()
    {
        if (Input.GetKey(KeyCode.I))
        {
            float zoom = Input.GetAxis("Mouse ScrollWheel");
            zoom *= -1.0f;
            cameraPrincipale.fieldOfView += zoom * 500 * Time.deltaTime;
        }
        if (Input.GetKey(KeyCode.O))
        {
            float zoom = Input.GetAxis("Mouse ScrollWheel");
            zoom *= -1.0f;
            cameraTop.orthographicSize += zoom;
        }
    }
}
