
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public DialogueRunner dialogueRunner; 
    public GameObject playerPrefab;
    public GameObject shadowPrefab;
    public AudioClip MainMenu;
    public AudioClip Finale;
    public AudioClip GameMusic;
    public AudioClip LevelFinalMusic;
    public int sceneNumber = 0;
    public float potarSeconds = 1;
    [SerializeField] private GameObject CanvasBetween;
    [SerializeField] private TMP_Text messageBetween;
    public float timeBetweenScenes = 2f;
    public bool isTransitioning = false;
    public string[] textBetweenScenes = {"PlaceHolder1", "PlaceHolder2", "PlaceHolder3", "PlaceHolder4"};
    public string[] dialogueNames = { "Dialog_1", "Dialog_2", "Dialog_3", "Dialog_4" };


    private void Awake()
    {
        
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
            
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (dialogueRunner == null) dialogueRunner = GetComponentInChildren<DialogueRunner>(true);
    }

    void Start() 
    {
        if (SceneManager.GetActiveScene().name == "Menu") AudioManager.Instance.PlayMusic(MainMenu);
    }
    private void OnEnable()
    {
        GameEvents.OnPotar += InPotarMoment;
    }
    private void OnDisable()
    {
        GameEvents.OnPotar -= InPotarMoment;
    }

    void InPotarMoment() => StartCoroutine(PotarMoment());

    public void NextLevel() 
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
        if (SceneManager.GetActiveScene().buildIndex + 1 == SceneManager.sceneCountInBuildSettings - 2)
        {
            AudioManager.Instance.PlayMusic(LevelFinalMusic, true, 0.5f);
            return;
        }
        if (SceneManager.GetActiveScene().buildIndex + 1 == SceneManager.sceneCountInBuildSettings - 1)
        {
            AudioManager.Instance.PlayMusic(Finale, true, 0.5f);
            return;
        }
        InBetweenScenes();
    }

    public void InBetweenScenes()
    {
        if (SceneManager.GetActiveScene().buildIndex == 0) return;

        int finished = SceneManager.GetActiveScene().buildIndex;   // escena que acabas de terminar
        string node = (finished < dialogueNames.Length) ? dialogueNames[finished] : null;

        // Si hay diálogo Yarn para este paso, se usa en lugar del texto del canvas
        if (!string.IsNullOrEmpty(node) && dialogueRunner != null && dialogueRunner.YarnProject != null)
        {
            StartCoroutine(BetweenDialogueRoutine(node));
            ApplyCameraSizing();
            return;
        }

        // Comportamiento original
        Time.timeScale = 0;
        isTransitioning = true;
        messageBetween.text = textBetweenScenes[finished];
        CanvasBetween.SetActive(true);
        StartCoroutine(BetweenScenesRoutine());
        ApplyCameraSizing();
    }

    private IEnumerator BetweenDialogueRoutine(string node)
    {
        Time.timeScale = 0;                       // el juego se congela mientras hablan
        CinematicManager.DialogueActive = true;   // bloquea salto y pausa del jugador

        bool started = false;
        try
        {
            dialogueRunner.StartDialogue(node);
            started = true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"GameManager: no se pudo iniciar el nodo '{node}': {e.Message}");
        }

        if (started)
        {
            float wait = 0f;
            while (!dialogueRunner.IsDialogueRunning && wait < 1f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            while (dialogueRunner.IsDialogueRunning) yield return null;
        }

        CinematicManager.DialogueActive = false;
        Time.timeScale = 1;
    }

    private void ApplyCameraSizing() => Camera.main.gameObject.AddComponent<FixCameraSize>();
    

    public void SkipBetweenScenes()
    { 
        StopCoroutine(BetweenScenesRoutine());
        CanvasBetween.SetActive(false);
        Time.timeScale = 1;
        isTransitioning = false;
    }

    public void RestartLevel()
    {
        Debug.Log("RestartLevel called by:\n" + System.Environment.StackTrace);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private IEnumerator BetweenScenesRoutine() 
    {
        yield return new WaitForSecondsRealtime(timeBetweenScenes);
        CanvasBetween.SetActive(false);
        Time.timeScale = 1;
        isTransitioning = false;
    }

    private IEnumerator PotarMoment() 
    {
        Time.timeScale = 0;
        yield return new WaitForSecondsRealtime(potarSeconds);
        Time.timeScale = 1;
        RestartLevel();
    }
}
