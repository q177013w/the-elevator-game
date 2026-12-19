using UnityEngine;

public class PassengerRule : MonoBehaviour
{
    public int GetCorrectFloor(Passenger passenger, int requestedFloor)
    {
        if (passenger == null)
            return requestedFloor;

        if (passenger.HasTrait(CharacterTrait.Child) &&
            passenger.HasTrait(CharacterTrait.Faceless))
        {
            return requestedFloor == -2 ? 8 : requestedFloor;
        }

        return requestedFloor;
    }
}