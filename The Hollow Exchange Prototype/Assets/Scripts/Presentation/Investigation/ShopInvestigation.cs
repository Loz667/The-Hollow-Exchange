using System;
using HollowExchange.Core;
using HollowExchange.Data;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// What the shop does with tonight's patron, only through RunSession steps (no rules of its own). Plain C#.
    /// Talking at NightStart greets the patron and begins the investigation (their problem text); each later talk
    /// reveals the next spoken clue not yet in the notebook, with the patron's line. Inspection clues are found on
    /// the gear while investigating or crafting. The session is read through a provider because runs are replaced.
    /// </summary>
    public sealed class ShopInvestigation
    {
        public const string NobodyHere = "There is nobody at the counter.";
        public const string NothingFound = "Nothing more to find there.";

        readonly Func<RunSession> sessionProvider;

        public ShopInvestigation(Func<RunSession> sessionProvider)
        {
            this.sessionProvider = sessionProvider ?? throw new ArgumentNullException(nameof(sessionProvider));
        }

        RunSession Session => sessionProvider();

        /// <summary>True while a patron is in the shop (NightStart, Investigating or Crafting).</summary>
        public bool IsPatronPresent
        {
            get
            {
                var session = Session;
                if (session == null || session.Encounter == null) return false;
                var state = session.CurrentState;
                return state == GameState.NightStart || state == GameState.Investigating || state == GameState.Crafting;
            }
        }

        /// <summary>True once the patron has been greeted and clues can be revealed.</summary>
        public bool IsInvestigating
        {
            get
            {
                var session = Session;
                return session != null && session.Encounter != null &&
                       (session.CurrentState == GameState.Investigating || session.CurrentState == GameState.Crafting);
            }
        }

        /// <summary>Talks to the patron and returns what was said.</summary>
        public string Talk()
        {
            if (!IsPatronPresent) return NobodyHere;
            var session = Session;
            var template = session.Encounter.Patron.Template;

            if (session.CurrentState == GameState.NightStart)
            {
                var begun = session.BeginInvestigation();
                return begun.Success ? template.DisplayName + ": \"" + template.ProblemText + "\"" : begun.Message;
            }

            foreach (var item in session.Encounter.GetEvidenceFrom(EvidenceSource.Dialogue))
            {
                if (session.Ledger.HasEvidence(item.Evidence)) continue;
                var revealed = session.RevealEvidence(item.Evidence);
                if (!revealed.Success) return revealed.Message;
                string line = item.HasDialogueLine ? item.DialogueLine : item.Evidence.Description;
                return template.DisplayName + ": \"" + line + "\" (Noted: " + item.Evidence.DisplayName + ".)";
            }

            return template.DisplayName + ": \"I have told you everything I know.\"";
        }

        /// <summary>True if this clue is on tonight's gear and can be found now.</summary>
        public bool IsInspectable(EvidenceDefinition evidence)
        {
            var session = Session;
            return evidence != null && IsInvestigating && evidence.Source == EvidenceSource.Inspection &&
                   session.Encounter.Contains(evidence) && !session.Ledger.HasEvidence(evidence);
        }

        /// <summary>Inspects the gear for this clue and returns what was found.</summary>
        public string Inspect(EvidenceDefinition evidence)
        {
            if (!IsInspectable(evidence)) return NothingFound;
            var result = Session.RevealEvidence(evidence);
            return result.Success ? "Found: " + evidence.DisplayName + ". " + evidence.Description : result.Message;
        }
    }
}
