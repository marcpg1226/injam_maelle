using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

public class Potar : MonoBehaviour
{
    private Animator animator;
    private GameObject panel;

    void Start() 
    { 
        animator = transform.GetChild(0).gameObject.GetComponent<Animator>();
        panel = transform.GetChild(0).gameObject;
    }

    void OnEnable() => GameEvents.OnPotar += StartPotar;
    void OnDisable() => GameEvents.OnPotar -= StartPotar;

    void StartPotar() 
    { 
        panel.SetActive(true);
    }

    public void HideFadeOut() 
    {
        gameObject.SetActive(false);
    }
}
