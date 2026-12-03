using System.Collections.Generic;
using UnityEngine;

namespace HollowExchange.Data
{
    public enum ValidationSeverity
    {
        Warning,
        Error
    }

    /// <summary>One problem found in content, with the asset it belongs to.</summary>
    public readonly struct ValidationIssue
    {
        public ValidationIssue(ValidationSeverity severity, Object context, string message)
        {
            Severity = severity;
            Context = context;
            Message = message;
        }

        public ValidationSeverity Severity { get; }
        public Object Context { get; }
        public string Message { get; }
    }

    /// <summary>Collects content problems. Plain C#; no asset database needed.</summary>
    public sealed class ValidationReport
    {
        readonly List<ValidationIssue> issues = new List<ValidationIssue>();

        public IReadOnlyList<ValidationIssue> Issues => issues;
        public int ErrorCount { get; private set; }
        public int WarningCount { get; private set; }

        /// <summary>True when there are no errors. Warnings do not make content invalid.</summary>
        public bool IsValid => ErrorCount == 0;

        public void Error(Object context, string message)
        {
            issues.Add(new ValidationIssue(ValidationSeverity.Error, context, message));
            ErrorCount++;
        }

        public void Warning(Object context, string message)
        {
            issues.Add(new ValidationIssue(ValidationSeverity.Warning, context, message));
            WarningCount++;
        }

        /// <summary>Reports an error if a single reference is missing.</summary>
        public void CheckReference(Object context, string field, Object value)
        {
            if (value == null) Error(context, field + " has a missing reference.");
        }

        /// <summary>Reports an error for every missing reference in a list.</summary>
        public void CheckReferences<T>(Object context, string field, IReadOnlyList<T> list) where T : Object
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if ((Object)list[i] == null) Error(context, field + "[" + i + "] has a missing reference.");
            }
        }
    }
}
