using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class FoodManger : MonoBehaviour
{
    public AudioClip foodClip;
    [SerializeField] private TypeOfFood data;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            AudioManager.Instance.PlaySFX(foodClip);
            StartCoroutine(StunCooldownRoutine(GetComponent<BasePlayer>()));
        }
    }

    private IEnumerator StunCooldownRoutine(BasePlayer player) 
    {
        player.rb.linearVelocityX *= data.speedMult;
        yield return new WaitForSeconds(data.stunSeconds);
        //player.rb.linearVelocityX = player
    }
}   
