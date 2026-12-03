
using System.Collections;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [SerializeField] private List<Questions> questions;
    [SerializeField] private GameObject MeasurementSliderPanel;
    [SerializeField] private MeasurementSlider measurementSlider;
    [SerializeField] private GameObject measurementButton;

    [SerializeField] private Questions finalPlaceholderQuestion;

    [SerializeField] private GameObject finishedPanel, questionPanel;
    [SerializeField] private TMPro.TextMeshProUGUI questionsAnsweredCorrectlyText;

    public bool currentQuestionAnsweredIncorrectly = false;
    public Questions currentQuestion;

    [SerializeField] private ToolSocketManager toolSocketManager;
    [SerializeField] private ToolSocketManager caliperSocketManager;

    [SerializeField] private ParticleSystem confettiParticles;
    private AudioSource audio;
    private soundScript soundScript;

    const float DETACH_TOOLS_AFTER = 3.0f;  // Seconds

    private int currentStep = 0;
    private int currentPhase = 0;
    private int totalQuestions = 27;
    private int questionsAnsweredCorrectly = 27;
    private float selectedMeasurement;
    private bool muteOn = false;

    [SerializeField] private bool cheatNextQuestion;

    public UnityEvent OnCheckAnswer;
    private void OnEnable()
    {
        Thorb.OnToolInsertedIntoThorb += HandleToolInserted;
    }

    private void OnDisable()
    {
        Thorb.OnToolInsertedIntoThorb -= HandleToolInserted;
    }

    private void Awake()
    {
        StartGame();
        audio = GetComponent<AudioSource>();
        soundScript = GetComponent<soundScript>();
    }
    public void StartGame()
    {
        currentStep = 1;
        currentPhase = 1;
        currentQuestion = FindQuestion(currentStep, currentPhase);

        if (currentQuestion != null)
            Debug.Log("Game Started: Step 1 | Phase 1");
        else
            Debug.LogError("Could not find the first question.");
    }

    private Questions FindQuestion(int step, int phase)
    {
        return questions.Find(q => q.step == step && q.phase == phase);
    }

    public void NextQuestion()
    {
        int nextStep = currentStep;
        int nextPhase = currentPhase + 1;

        if (nextPhase > 3)
        {
            nextPhase = 1;
            nextStep++;
        }

        Questions next = FindQuestion(nextStep, nextPhase);

        if (next == null)
        {
            changeToFinishedUI();
            audio.PlayOneShot(soundScript.sounds[1]);
            playSound(4);
            questionsAnsweredCorrectlyText.text = $"Questions Answered Correctly: {questionsAnsweredCorrectly}/{totalQuestions}";
            Debug.Log("All questions completed!");
            return;
        }
        else 
        {
            currentStep = nextStep;
            currentPhase = nextPhase;
            currentQuestion = next;
        }
            

        Debug.Log($"Moved to Step: {currentStep} | Phase: {currentPhase}");
        if (currentQuestion.type == QuestionTypes.questionTypes.measurementQuestion)
        {
            MeasurementQuestion question = (MeasurementQuestion)currentQuestion;
            MeasurementSliderPanel.SetActive(true);
            measurementButton.SetActive(true);
            measurementSlider.setBounds(question.minimumBounds, question.maximumBounds, question.sliderIncrement);
        }
        else 
        {
            MeasurementSliderPanel.SetActive(false);
            measurementButton.SetActive(false);
        }
        currentQuestionAnsweredIncorrectly = false;
        
    }

    private IEnumerator DetachTools()
    {
        yield return new WaitForSeconds(DETACH_TOOLS_AFTER);

        Debug.Log("Detaching tools from sockets after delay.");
        // Move all tools back to toolbox
        toolSocketManager.DetachTools();
        caliperSocketManager.DetachTools();

    }

    private void HandleToolInserted(Thorb thorb, SocketTool socketTool)
    {
        CheckAnswer(thorb, socketTool);
    }

    public void CheckAnswer(Thorb thorb = null, SocketTool socketTool = null)
    {


        if (currentQuestion == null) return;

        if (currentQuestion.type == QuestionTypes.questionTypes.toolQuestion ||
            currentQuestion.type == QuestionTypes.questionTypes.actionLocationQuestion)
        {
            if (thorb == null || socketTool == null)
            {
                Debug.LogWarning("Missing Thorb or inserted tool.");

                if (currentQuestionAnsweredIncorrectly == false)
                {
                    questionsAnsweredCorrectly--;
                    currentQuestionAnsweredIncorrectly = true;
                }

                OnCheckAnswer?.Invoke();
                return;
            }

            Tool tool = socketTool.GetComponent<Tool>();

            if (tool == null)
            {
                Debug.LogError($"No Tool component found on {socketTool.name}.");

                if (currentQuestionAnsweredIncorrectly == false)
                {
                    questionsAnsweredCorrectly--;
                    currentQuestionAnsweredIncorrectly = true;
                }

                OnCheckAnswer?.Invoke();
                return; 
            }

            ToolType.toolType actualToolType = tool.getToolType();
            int actualLocationID = thorb.ID;

            bool correct;

            if (currentQuestion.type == QuestionTypes.questionTypes.toolQuestion)
            {
                ToolQuestion question = (ToolQuestion)currentQuestion;

                correct = question.correctTool == actualToolType &&
                          question.correctArea == actualLocationID;
            }
            else
            {
                ModelQuestion question = (ModelQuestion)currentQuestion;

                correct = question.correctTool == actualToolType &&
                          question.correctArea == actualLocationID;
            }

            if (correct)
            {
                Debug.Log("Correct tool and location!");

                // Display confetti
                confettiParticles.Play();

                audio.PlayOneShot(soundScript.sounds[0]);

                // Move tools back
                StartCoroutine(DetachTools());

                NextQuestion();
                currentQuestionAnsweredIncorrectly = false;
            }
            else
            {
                Debug.Log($"Wrong answer! Tool: {actualToolType}, Location: {actualLocationID}");
                if (currentQuestionAnsweredIncorrectly == false)
                {
                    audio.PlayOneShot(soundScript.sounds[2]);
                    questionsAnsweredCorrectly--;
                    currentQuestionAnsweredIncorrectly = true;
                }

            }
        }
        else if (currentQuestion.type == QuestionTypes.questionTypes.measurementQuestion)
        {
            MeasurementQuestion question = (MeasurementQuestion)currentQuestion;

            if (question.correctAnswer == selectedMeasurement)
            {
                NextQuestion();

                // Display confetti
                confettiParticles.Play();

                audio.PlayOneShot(soundScript.sounds[0]);
                // Move tools back
                StartCoroutine(DetachTools());

                currentQuestionAnsweredIncorrectly = false;
            }
         
            else
            {
                Debug.Log($"Wrong Measurement!: {selectedMeasurement}");
                if (currentQuestionAnsweredIncorrectly == false)
                {
                    audio.PlayOneShot(soundScript.sounds[2]);
                    questionsAnsweredCorrectly--;
                    currentQuestionAnsweredIncorrectly = true;
                }
            }
        }

        OnCheckAnswer?.Invoke();
    }

    public void CheckAnswerWrapper()
    {
        CheckAnswer();
        Debug.Log("Im doing something");
    }
    // Call this from your measurement system when a reading is submitted.
    public void SetSelectedMeasurement()
    {
        selectedMeasurement = measurementSlider.getValue();
    }

    private void Start()
    {
        StartGame();   
    }

    private void changeToFinishedUI()
    {
        questionPanel.SetActive(false);
        finishedPanel.SetActive(true);
        measurementButton.SetActive(false);
    }

    public void restartScene()
    {
        SceneManager.LoadScene("MainScene");
    }

    public void playSound(int soundIndex)
    {
        if (soundIndex >= 0 && soundIndex < soundScript.sounds.Count)
        {
            audio.PlayOneShot(soundScript.sounds[soundIndex]);
        }
        else
        {
            Debug.LogWarning($"Sound index {soundIndex} is out of range.");
        }
    }

    private void Update()
    {
        if (cheatNextQuestion)
        {
            cheatNextQuestion = false;
            NextQuestion();
            currentQuestionAnsweredIncorrectly = false;
        }
    }

    
    public void ToggleMute()
    {
        muteOn = !muteOn;
        audio.mute = muteOn;
    }
    
}
