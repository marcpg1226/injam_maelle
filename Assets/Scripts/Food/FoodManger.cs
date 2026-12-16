using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class FoodManger : MonoBehaviour
{
    public AudioClip foodClip;
    [SerializeField] private TypeOfFood data;
    private SpriteRenderer sprite;

    void Start() 
    { 
        sprite = GetComponent<SpriteRenderer>();
        sprite.sprite = data.sprite;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            //AudioManager.Instance.PlaySFX(foodClip);
            StartCoroutine(StunCooldownRoutine(collision.GetComponent<BasePlayer>()));
        }
    }

    private IEnumerator StunCooldownRoutine(BasePlayer player) 
    {
        player.rb.linearVelocityX = 0;
        player.speedMult = data.speedMult;
        Debug.LogWarning("SpeedMult: " + player.speedMult);
        yield return new WaitForSeconds(data.stunSeconds);
        player.speedMult = 1;
    }
}   
