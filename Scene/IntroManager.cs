using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;

[System.Serializable]
public class IntroData
{
    public int id;
    public string speaker;
    public string text;
    public string eventType;
}

public class IntroManager : MonoBehaviour
{
    [Header("--- 데이터 파일 ---")]
    public TextAsset tutorialCsv;

    [Header("--- UI 연결 ---")]
    public GameObject dialoguePanel;
    public Text txtName;
    public Text txtDialogue;
    public GameObject choiceGroup;

    public Image standingCG;
    public Sprite assistantSprite;

    [Header("--- UI 연결: 기능 ---")]
    public GameObject nameInputPanel;
    public InputField inputName;
    public Button btnConfirm;
    public Button introNextButton;

    [Header("--- 매니저 연결 ---")]
    public LobbyManager lobbyManager;
    public DialogueManager originDialogueManager;

    private List<IntroData> introDataList = new List<IntroData>();
    private int currentIndex = 0;
    public bool isScheduleGuidePhase = false;

    void Start()
    {
        ParseCSV();

        if (PlayerPrefs.GetInt("IsFirstVisit", 0) == 1)
        {
            StartIntro();
        }
        else
        {
            if (nameInputPanel) nameInputPanel.SetActive(false);
            if (introNextButton) introNextButton.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        if (btnConfirm) btnConfirm.onClick.AddListener(OnClickConfirmName);
        if (introNextButton) introNextButton.onClick.AddListener(OnClickNextDialogue);
    }

    void ParseCSV()
    {
        if (tutorialCsv == null) return;

        string[] lines = tutorialCsv.text.Replace("\r\n", "\n").Split('\n');
        string pattern = @",(?=(?:[^""]*""[^""]*"")*[^""]*$)";

        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] cols = Regex.Split(lines[i], pattern);

            if (cols.Length < 4) continue;

            IntroData data = new IntroData();
            data.id = int.Parse(cols[0]);
            data.speaker = cols[1];
            data.text = cols[2].Replace("\"", "").Replace("\\n", "\n");
            data.eventType = cols[3].Trim();

            introDataList.Add(data);
        }
    }

    void StartIntro()
    {
        if (lobbyManager != null) lobbyManager.SetLobbyUIVisible(false);
        if (originDialogueManager != null) originDialogueManager.enabled = false;

        dialoguePanel.SetActive(true);
        if (choiceGroup != null) choiceGroup.SetActive(false);
        if (nameInputPanel) nameInputPanel.SetActive(false);

        if (introNextButton) introNextButton.gameObject.SetActive(true);

        if (standingCG != null && assistantSprite != null)
        {
            standingCG.sprite = assistantSprite;
            standingCG.gameObject.SetActive(true);
            standingCG.preserveAspect = true;
        }

        currentIndex = 0;
        ShowDialogue();
    }

    void ShowDialogue()
    {
        if (currentIndex >= introDataList.Count)
        {
            EndIntro();
            return;
        }

        IntroData data = introDataList[currentIndex];

        txtName.text = data.speaker;
        string processedText = data.text.Replace("{NAME}", PlayerPrefs.GetString("PlayerName", "신입생"));
        txtDialogue.text = processedText;

        switch (data.eventType)
        {
            case "NAME_INPUT":
                if (nameInputPanel) nameInputPanel.SetActive(true);
                break;

            case "SCHEDULE_GUIDE":
                GuideToSchedule();
                break;

            default:
                break;
        }
    }

    public void OnClickNextDialogue()
    {
        if (currentIndex < introDataList.Count && introDataList[currentIndex].eventType == "NAME_INPUT")
        {
            return;
        }

        // 스케줄 가이드(버튼 누르기 대기) 중이면 클릭 무시
        if (isScheduleGuidePhase) return;

        currentIndex++;
        ShowDialogue();
    }

    void OnClickConfirmName()
    {
        string playerName = inputName.text.Trim();
        if (string.IsNullOrEmpty(playerName) || playerName.Length > 8) return;

        PlayerPrefs.SetString("PlayerName", playerName);
        PlayerPrefs.SetInt("IsFirstVisit", 0);
        PlayerPrefs.Save();

        nameInputPanel.SetActive(false);

        currentIndex++;
        ShowDialogue();
    }

    void GuideToSchedule()
    {
        if (standingCG != null) standingCG.gameObject.SetActive(false);

        if (lobbyManager != null)
        {
            lobbyManager.ShowOnlyScheduleButton();
        }

        isScheduleGuidePhase = true;

        Invoke("CloseDialogueForInput", 1.5f);
    }

    void CloseDialogueForInput()
    {
        dialoguePanel.SetActive(false);
        if (introNextButton) introNextButton.gameObject.SetActive(false);
    }

    // --- [지도 설명 시작] ---
    public void StartMapExplanation()
    {
        if (!isScheduleGuidePhase) return;

        // [핵심 수정] 이제 지도 설명이 시작되었으니, 버튼 대기 상태를 풉니다! (클릭 가능해짐)
        isScheduleGuidePhase = false;

        dialoguePanel.SetActive(true);
        if (standingCG) standingCG.gameObject.SetActive(true);
        if (introNextButton) introNextButton.gameObject.SetActive(true);

        if (lobbyManager != null && lobbyManager.globalBackButton != null)
        {
            lobbyManager.globalBackButton.SetActive(false);
        }

        // CSV에서 ID가 10인 데이터를 찾아서 거기서부터 시작
        int mapStartIndex = introDataList.FindIndex(x => x.id == 10);
        if (mapStartIndex != -1)
        {
            currentIndex = mapStartIndex;
            ShowDialogue();
        }
    }

    public void EndIntro()
    {
        dialoguePanel.SetActive(false);
        if (introNextButton) introNextButton.gameObject.SetActive(false);
        if (standingCG) standingCG.gameObject.SetActive(false);

        if (originDialogueManager != null) originDialogueManager.enabled = true;

        if (lobbyManager != null)
        {
            lobbyManager.RefreshUserInfo();
            lobbyManager.SetLobbyUIVisible(true);
            if (lobbyManager.globalBackButton) lobbyManager.globalBackButton.SetActive(true);
        }

        isScheduleGuidePhase = false;
    }
}