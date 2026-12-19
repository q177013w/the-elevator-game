using UnityEngine;

public class Passenger : MonoBehaviour
{
    public CharacterTrait[] traits;

    public bool HasTrait(CharacterTrait trait)
    {
        if (traits == null)
            return false;

        foreach (CharacterTrait currentTrait in traits)
        {
            if (currentTrait == trait)
                return true;
        }

        return false;
    }
}