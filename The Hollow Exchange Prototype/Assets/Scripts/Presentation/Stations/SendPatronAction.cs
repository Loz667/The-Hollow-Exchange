using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>The door's action: sends tonight's patron with the crafted item (ShopFlow.Send). Usable once an item is crafted.</summary>
    public sealed class SendPatronAction : MonoBehaviour, IStationAction
    {
        [SerializeField] GameManager game;

        ShopFlow flow;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            flow = new ShopFlow(() => game != null ? game.Session : null);
        }

        public bool CanUse => flow != null && flow.CanSend;

        public string Use() => flow.Send();
    }
}
