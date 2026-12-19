using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using Yarn.Unity;

public class CinematicManager : MonoBehaviour
{

    public static bool DialogueActive { get; set; }
    
    [SerializeField] float cinematicTime;

    [Header("Diálogo (Yarn Spinner)")]
    [SerializeField] private string dialogueNode = "Dialog_1";  
    [SerializeField] private PlayableDirector director;          

    [Header("Final")]
    [SerializeField] private bool loadNextLevelAtEnd = true;     

    IEnumerator Start()
    {
        if (!string.IsNullOrEmpty(dialogueNode))
        {
            if (director != null) director.Stop();      
            yield return RunDialogue(dialogueNode);
            if (director != null) director.Play();      
        }

        if (loadNextLevelAtEnd)
        {
            yield return new WaitForSeconds(cinematicTime);
            GameManager.Instance.NextLevel();
        }
    }

    private IEnumerator RunDialogue(string node)
    {
        DialogueRunner runner = (GameManager.Instance != null && GameManager.Instance.dialogueRunner != null)
            ? GameManager.Instance.dialogueRunner
            : FindAnyObjectByType<DialogueRunner>(FindObjectsInactive.Include);

        if (runner == null || runner.YarnProject == null)
        {
            Debug.LogWarning("CinematicManager: no hay DialogueRunner o YarnProject; se omite el diálogo.");
            yield break;
        }

        DialogueActive = true;

        bool started = false;
        try
        {
            runner.StartDialogue(node);
            started = true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"CinematicManager: no se pudo iniciar el nodo '{node}': {e.Message}");
        }

        if (started)
        {
            float wait = 0f;
            while (!runner.IsDialogueRunning && wait < 1f)   
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            while (runner.IsDialogueRunning) yield return null;
        }

        DialogueActive = false;
    }

    void OnDestroy() => DialogueActive = false;
}