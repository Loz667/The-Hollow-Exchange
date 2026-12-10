using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>The counter's action: talk to tonight's patron (ShopInvestigation.Talk). Usable while a patron is in the shop.</summary>
    public sealed class TalkToPatronAction : MonoBehaviour, IStationAction
    {
        [SerializeField] GameManager game;

        ShopInvestigation investigation;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            investigation = new ShopInvestigation(() => game != null ? game.Session : null);
        }

        public bool CanUse => investigation != null && investigation.IsPatronPresent;

        public string Use() => investigation.Talk();
    }
}
