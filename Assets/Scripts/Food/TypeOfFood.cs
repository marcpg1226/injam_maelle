using UnityEngine;

[CreateAssetMenu(fileName = "TypeOfFood", menuName = "Scriptable Objects/TypeOfFood")]
public class TypeOfFood : ScriptableObject
{
    public Sprite sprite;
    public float stunSeconds = 0.5f;
    public float speedMult = 0.5f;
}
