using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>The boon cards: one card per offered boon with a Choose button, or Skip. Either ends the night.</summary>
    public sealed class BoonPanel : ShopPanel
    {
        const float CardHeight = 190f;

        ShopFlow flow;
        GUIStyle card;

        protected override string Title => "Choose a boon";

        protected override void Awake()
        {
            base.Awake();
            flow = new ShopFlow(() => Session);
        }

        public override bool CanOpen => flow != null && flow.IsChoosingBoon;

        protected override void DrawContents()
        {
            var boons = Session.Boons;
            if (boons.CurrentOffer.Count == 0)
            {
                Text("No boon is offered tonight.");
                return;
            }

            card = card ?? new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.UpperCenter, fontSize = ShopGui.BodySize };
            GUILayout.BeginHorizontal();
            foreach (var boon in boons.CurrentOffer)
            {
                GUILayout.BeginVertical();
                GUILayout.Box(boon.DisplayName + "\n\n" + boon.Description, card, GUILayout.Height(CardHeight));
                GUI.enabled = boons.HasOpenOffer;
                if (GUILayout.Button("Choose")) Message = flow.PickBoon(boon);
                GUI.enabled = true;
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();
        }

        protected override void DrawButtons()
        {
            bool offered = Session.Boons.HasOpenOffer;
            if (GUILayout.Button(offered ? "Skip" : "End the night")) Message = flow.SkipBoon();
        }
    }
}
