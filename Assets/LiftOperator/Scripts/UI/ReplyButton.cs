using UnityEngine;

namespace LiftOperator
{
    public sealed class ReplyButton : MonoBehaviour
    {
        public Reply reply;
        public OperatorPanel panel;
        public void Choose() => panel.Game.Speak(reply);
    }
}
