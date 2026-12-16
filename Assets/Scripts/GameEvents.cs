using System;
using UnityEngine;

public static class GameEvents
{
    public static event Action OnPotar;

    public static void Potar() => OnPotar?.Invoke();
}
