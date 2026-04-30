using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class QuizManager : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI questionText;
    [Space]
    public Button button1;
    public Button button2;
    public Button button3;
    public Button button4;
    public Canvas canvas;

    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public float maxDistance = 10f;
    public Camera playerCamera;

    private Button[] answerButtons;
    private Button currentLookingAtButton;
    private GraphicRaycaster raycaster;
    private EventSystem eventSystem;

    [System.Serializable]
    public class Question
    {
        public string questionText;
        public string[] answers = new string[4];
        public int correctAnswerIndex; // 0-3
    }

    [Header("Quiz Data")]
    public Question[] questions = new Question[5];

    private int currentQuestionIndex = 0;
    private int correctAnswersCount = 0;
    private bool hasAnswered = false;

    void Start()
    {
        Debug.Log("QuizManager Started!");

        // Initialize button array
        answerButtons = new Button[] { button1, button2, button3, button4 };

        // Find camera if not assigned
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            Debug.Log("Using Main Camera");
        }

        // Get or add EventSystem
        eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystem = eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<StandaloneInputModule>();
            Debug.Log("Created EventSystem");
        }

        // Get GraphicRaycaster from canvas
        if (canvas != null)
        {
            raycaster = canvas.GetComponent<GraphicRaycaster>();
            if (raycaster == null)
            {
                raycaster = canvas.gameObject.AddComponent<GraphicRaycaster>();
                Debug.Log("Added GraphicRaycaster to Canvas");
            }
        }
        else
        {
            Debug.LogError("Canvas not assigned! Please assign the Canvas in Inspector.");
        }

        DisplayQuestion();
    }

    void Update()
    {
        if (playerCamera == null || canvas == null) return;

        // Check if quiz panel is close enough and facing player
        float distanceToPanel = Vector3.Distance(playerCamera.transform.position, canvas.transform.position);
        if (distanceToPanel > maxDistance)
        {
            if (currentLookingAtButton != null)
            {
                ResetButtonHighlight();
            }
            return;
        }

        // Reset previous highlight
        if (currentLookingAtButton != null)
        {
            ColorBlock colors = currentLookingAtButton.colors;
            colors.normalColor = Color.white;
            currentLookingAtButton.colors = colors;
            currentLookingAtButton = null;
        }

        // Use center of screen for raycasting
        PointerEventData pointerData = new PointerEventData(eventSystem);
        pointerData.position = new Vector2(Screen.width / 2, Screen.height / 2);

        List<RaycastResult> results = new List<RaycastResult>();
        raycaster.Raycast(pointerData, results);

        // Check if we hit a button
        foreach (RaycastResult result in results)
        {
            Button hitButton = result.gameObject.GetComponent<Button>();

            if (hitButton != null && hitButton.interactable)
            {
                // Check if it's one of our answer buttons
                bool isAnswerButton = false;
                for (int i = 0; i < answerButtons.Length; i++)
                {
                    if (answerButtons[i] == hitButton)
                    {
                        isAnswerButton = true;
                        currentLookingAtButton = hitButton;

                        // Highlight the button
                        ColorBlock colors = hitButton.colors;
                        colors.normalColor = Color.yellow;
                        hitButton.colors = colors;

                        // Press E to select
                        if (Input.GetKeyDown(interactKey))
                        {
                            Debug.Log($"Selected answer {i + 1}");
                            OnAnswerSelected(i);
                        }
                        break;
                    }
                }

                if (isAnswerButton) break;
            }
        }
    }

    void ResetButtonHighlight()
    {
        if (currentLookingAtButton != null)
        {
            ColorBlock colors = currentLookingAtButton.colors;
            colors.normalColor = Color.white;
            currentLookingAtButton.colors = colors;
            currentLookingAtButton = null;
        }
    }

    void DisplayQuestion()
    {
        if (currentQuestionIndex < questions.Length)
        {
            hasAnswered = false;
            Question currentQ = questions[currentQuestionIndex];

            Debug.Log($"Displaying Question {currentQuestionIndex + 1}: {currentQ.questionText}");

            // Display question
            questionText.text = currentQ.questionText;

            // Display answers on buttons
            for (int i = 0; i < answerButtons.Length; i++)
            {
                TextMeshProUGUI buttonText = answerButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null)
                {
                    buttonText.text = currentQ.answers[i];
                }
                answerButtons[i].interactable = true;

                // Reset button colors
                ColorBlock colors = answerButtons[i].colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = Color.yellow;
                answerButtons[i].colors = colors;
            }
        }
        else
        {
            DisplayFinalScore();
        }
    }

    void OnAnswerSelected(int selectedIndex)
    {
        if (hasAnswered) return;

        hasAnswered = true;
        Question currentQ = questions[currentQuestionIndex];

        // Check if answer is correct
        if (selectedIndex == currentQ.correctAnswerIndex)
        {
            correctAnswersCount++;
            questionText.text = "Correct!";
            Debug.Log("CORRECT!");

            // Highlight correct button in green
            ColorBlock colors = answerButtons[selectedIndex].colors;
            colors.normalColor = Color.green;
            colors.highlightedColor = Color.green;
            answerButtons[selectedIndex].colors = colors;
        }
        else
        {
            questionText.text = "Incorrect";
            Debug.Log("INCORRECT");

            // Highlight wrong button in red
            ColorBlock colors = answerButtons[selectedIndex].colors;
            colors.normalColor = Color.red;
            colors.highlightedColor = Color.red;
            answerButtons[selectedIndex].colors = colors;

            // Show correct answer in green
            ColorBlock correctColors = answerButtons[currentQ.correctAnswerIndex].colors;
            correctColors.normalColor = Color.green;
            correctColors.highlightedColor = Color.green;
            answerButtons[currentQ.correctAnswerIndex].colors = correctColors;
        }

        // Disable buttons temporarily
        foreach (Button btn in answerButtons)
        {
            btn.interactable = false;
        }

        // Move to next question after delay
        StartCoroutine(NextQuestionAfterDelay(2f));
    }

    IEnumerator NextQuestionAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        currentQuestionIndex++;
        DisplayQuestion();
    }

    void DisplayFinalScore()
    {
        questionText.text = $"Quiz Complete!\n\nYou got {correctAnswersCount} out of {questions.Length} correct!";

        Debug.Log($"Quiz finished! Score: {correctAnswersCount}/{questions.Length}");

        // Hide answer buttons
        foreach (Button btn in answerButtons)
        {
            btn.gameObject.SetActive(false);
        }
    }

    // Optional: Reset quiz
    public void ResetQuiz()
    {
        currentQuestionIndex = 0;
        correctAnswersCount = 0;
        hasAnswered = false;

        foreach (Button btn in answerButtons)
        {
            btn.gameObject.SetActive(true);
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            btn.colors = colors;
        }

        DisplayQuestion();
    }
}