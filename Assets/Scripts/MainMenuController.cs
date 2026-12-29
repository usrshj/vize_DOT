using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private Button startButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject controlsPanel;

    private void Awake()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (controlsButton != null) controlsButton.onClick.AddListener(ToggleControls);
        if (backButton != null) backButton.onClick.AddListener(ToggleControls);
    }

    public void StartGame()
    {
        SceneManager.LoadScene("Level1");
    }

    public void ToggleControls()
    {
        if (controlsPanel != null) controlsPanel.SetActive(!controlsPanel.activeSelf);
    }
}
