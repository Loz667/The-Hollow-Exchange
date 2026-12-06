using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class MaraEvidence : MonoBehaviour
{
    [SerializeField] private TMP_Text notebookText;
    [SerializeField] private TMP_Text evidenceFoundText;

    public const string TestimonyTitle = "Mara's last descent";
    public const string Testimony = "Mara recalls squeezing past a blue mineral seam on her last descent. Her shield scraped the seam, and she noticed blue dust on its rim afterward. She does not know what the mineral was.";
    public const string InsightTitle = "Blue-mineral connection";
    public const string Insight = "The blue dust on the rim matches Mara’s account of the seam. The pitting and frayed straps still need an explanation.";

    private readonly HashSet<string> recorded = new HashSet<string>();
    private readonly List<string> notes = new List<string>();
    private readonly List<string> observations = new List<string>();
    public bool HasTestimony { get; private set; }
    public bool HasBlueResidue { get; private set; }
    public bool HasBlueMineralInsight { get; private set; }
    public int NoteCount => notes.Count;
    public string NotebookContents => string.Join("\n\n", notes);

    private void Start() => RefreshText();

    public void RecordObservation(string title, string description)
    {
        if (!recorded.Add("observation:" + title)) return;
        string entry = $"<b>{title}</b>\n{description}";
        observations.Add(entry);
        notes.Add(entry);
        if (title == "Blue Residue") HasBlueResidue = true;
        CheckInsight();
        RefreshText();
    }

    public void RecordMaraTestimony()
    {
        if (HasTestimony) return;
        HasTestimony = true;
        notes.Add($"<b>{TestimonyTitle}</b>\n{Testimony}");
        CheckInsight();
        RefreshText();
    }

    private void CheckInsight()
    {
        if (!HasTestimony || !HasBlueResidue || HasBlueMineralInsight) return;
        HasBlueMineralInsight = true;
        notes.Add($"<b>{InsightTitle}</b>\n{Insight}");
    }

    private void RefreshText()
    {
        if (notebookText != null)
            notebookText.text = notes.Count == 0
                ? "No notes yet. Inspect the shield and talk to Mara."
                : NotebookContents;
        if (evidenceFoundText != null)
            evidenceFoundText.text = (observations.Count == 0
                ? "No observations yet."
                : string.Join("\n\n", observations) +
                  (HasBlueMineralInsight ? "\n\n<b>New insight in Notebook</b>\n" + InsightTitle : "")) +
                "\n\n<size=90%>Click numbered marks. Drag to rotate; turn the shield over to inspect the reverse.</size>";
    }

    public void RecordBlueResidue()
    {
        RecordObservation("Blue Residue", "Blue residue is caught in the shield’s pitted surface.");
    }
}
