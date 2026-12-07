using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using System.Collections.Generic;

public class StartScreenManager : MonoBehaviour
{
    private VisualElement _root;
    private Button _startButton;
    private DropdownField _levelDropdown;

    void Start()
    {
        _root = GetComponent<UIDocument>().rootVisualElement;

        // Retrieving the Level Selector dropdown and setting its options
        _levelDropdown = _root.Q<DropdownField>("LevelSelector");
        _levelDropdown.choices = new List<string>
        {
            "Level 1", 
            "Level 2", 
            "Level 3",
            "Level 4",
            "Level 5",
            "Level 6",
            "Level 7",
            "Level 8",
        };
        // Setting the dropdown base value
        _levelDropdown.value = "Level 1";

        // Calling StartGame function upon pressing the Start Button
        _startButton = _root.Q<Button>("StartButton");
        _startButton.clicked += StartGame;
    }

    // Starts the game on the level the dropdown is currently set on
    private void StartGame()
    {
        Sfx.Play(Sfx.Click);
        string selectedLevel = _levelDropdown.value;
        switch (selectedLevel)
        {
            case "Level 1":
                SceneManager.LoadScene("Level_1");
                break;
            case "Level 2":
                SceneManager.LoadScene("Level_2");
                break;
            case "Level 3":
                SceneManager.LoadScene("Level_3");
                break;
            case "Level 4":
                SceneManager.LoadScene("Level_4");
                break;
            case "Level 5":
                SceneManager.LoadScene("Level_5");
                break;
            case "Level 6":
                SceneManager.LoadScene("Level_6");
                break;
            case "Level 7":
                SceneManager.LoadScene("Level_7");
                break;
            case "Level 8":
                SceneManager.LoadScene("Level_8");
                break;
        }
    }
}
