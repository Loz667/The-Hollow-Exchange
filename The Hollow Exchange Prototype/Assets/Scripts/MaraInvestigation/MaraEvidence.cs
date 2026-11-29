using TMPro;
using UnityEngine;

public class MaraEvidence : MonoBehaviour
{
    [SerializeField] private TMP_Text notebookText;

    public void RecordBlueResidue()
    {
        notebookText.text = "Blue residue is caught in the shield’s pitted surface.";
    }
}