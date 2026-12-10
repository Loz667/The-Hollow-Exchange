using System;
using UnityEngine;

namespace HollowExchange.Data
{
    /// <summary>What a patron says when asked about a piece of evidence.</summary>
    [Serializable]
    public struct DialogueLine
    {
        [SerializeField] private EvidenceDefinition evidence;
        [SerializeField, TextArea] private string line;

        public DialogueLine(EvidenceDefinition evidence, string line)
        {
            this.evidence = evidence;
            this.line = line;
        }

        public EvidenceDefinition Evidence => evidence;
        public string Line => line;
    }
}
