using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MaraConversation : MonoBehaviour
{
    [SerializeField] private MaraEvidence evidence;
    [SerializeField] private GameObject conversationPanel;
    [SerializeField] private GameObject notebookPanel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text continueText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button notebookCloseButton;
    [SerializeField] private Button[] backgroundButtons;
    private int page;
    private bool wasNotebookOpen;
    private bool wasModalOpen;

    public bool IsOpen => conversationPanel != null && conversationPanel.activeInHierarchy;

    public void OpenConversation()
    {
        notebookPanel.SetActive(false);
        page = 0;
        conversationPanel.SetActive(true);
        conversationPanel.transform.SetAsLastSibling();
        ShowPage();
        UpdateModalInput();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
    }

    public void ContinueConversation()
    {
        if (page >= 2) { CloseConversation(); return; }
        page++;
        ShowPage();
    }

    public void SkipAndRecord()
    {
        evidence.RecordMaraTestimony();
        CloseConversation();
    }

    public void CloseConversation()
    {
        conversationPanel.SetActive(false);
        UpdateModalInput();
    }

    private void LateUpdate() => UpdateModalInput();

    private void UpdateModalInput()
    {
        bool notebookOpen = notebookPanel.activeInHierarchy;
        bool modalOpen = IsOpen || notebookOpen;
        foreach (Button button in backgroundButtons)
            if (button != null) button.interactable = !modalOpen;
        if (notebookOpen && !wasNotebookOpen)
        {
            notebookPanel.transform.SetAsLastSibling();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(notebookCloseButton.gameObject);
        }
        if (!modalOpen && wasModalOpen && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        wasNotebookOpen = notebookOpen;
        wasModalOpen = modalOpen;
    }

    private void ShowPage()
    {
        speakerText.text = "MARA";
        progressText.text = $"Mara's first conversation  /  {page + 1} of 3";
        switch (page)
        {
            case 0:
                dialogueText.text = "I brought you the shield as it came back. I haven't cleaned it.\n\nIt held on the way down. By the time I returned, the rim was rough and the straps felt ready to give. I'd rather you saw it before I tried another descent.";
                continueText.text = "What happened to the shield?";
                break;
            case 1:
                dialogueText.text = "On my last descent, I squeezed past a blue mineral seam in the wall. The shield scraped along it.\n\nThere was blue dust on the rim afterward. I couldn't tell you what the mineral was. Down there, I was more concerned with finding room to turn around.";
                continueText.text = "Could the seam explain the damage?";
                evidence.RecordMaraTestimony();
                break;
            default:
                dialogueText.text = "It might explain what stuck to it. Whether it did the rest? That's why I brought it to you.\n\nHave a look at the steel and the straps. If the blue deposit tells you anything, I'd like to know before I go back.\n\n<size=85%><i>Her account is in your Notebook. Compare it with what you find on the shield.</i></size>";
                continueText.text = "Return to the shield";
                break;
        }
    }
}
