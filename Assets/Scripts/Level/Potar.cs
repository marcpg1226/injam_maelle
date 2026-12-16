using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

public class Potar : MonoBehaviour
{
    private Animator animator;
    private GameObject panel;


    private void Awake()
    {
        DontDestroyOnLoad(this);
    }
    void Start() 
    { 
        animator = transform.GetChild(0).gameObject.GetComponent<Animator>();
        panel = transform.GetChild(0).gameObject;
        panel.SetActive(false);
    }

    void OnEnable() => GameEvents.OnPotar += StartPotar;
    void OnDisable() => GameEvents.OnPotar -= StartPotar;

    void StartPotar() 
    { 
        panel.SetActive(true);
    }

    
}
