using System.Collections;
using UnityEngine;

public class CinematicManager : MonoBehaviour
{
    [SerializeField] float cinematicTime;

    void Start() 
    {
        StartCoroutine(CinematicRoutine()); 
    }

    private IEnumerator CinematicRoutine()
    {
        yield return new WaitForSeconds(cinematicTime);
        GameManager.Instance.NextLevel();
    }
}
