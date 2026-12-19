using UnityEngine;

namespace LiftOperator
{
    public sealed class Flower : MonoBehaviour
    {
        public bool isAlive;
        public GameObject fresh;
        public GameObject wilted;

        void OnValidate()
        {
            if (fresh) fresh.SetActive(isAlive);
            if (wilted) wilted.SetActive(!isAlive);
        }
    }
}
