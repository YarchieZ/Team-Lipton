using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UImanager;

public class AttackManager : MonoBehaviour
{
    private const int DefeatLimit = 3;
    private const int WinTarget = 10;
    [SerializeField] private ResourceManager resources;
    [SerializeField, Min(1)] private float interval = 90f;
    [SerializeField, Min(1)] private int firstTarget = 300;
    [SerializeField] private Slider countdown;
    [SerializeField] private TMP_Text waveText, timerText, targetText, defeatsText;
    [SerializeField] private Button detailsButton, actionButton, restartButton;
    [SerializeField] private GameObject settings, report;
    [SerializeField] private RectTransform reportWindow;
    [SerializeField] private CanvasGroup gameplay;
    [SerializeField] private TMP_Text heading, summary, outcome, actionText;

    private enum ReportType { Details, Repelled, Defeat, GameOver, Victory }
    private ReportType currentReport;
    private int wave = 1, defeats, displayedSeconds = -1;
    private float remaining, incomeTime;
    private bool started;

    private long Target => (long)Math.Min(2_000_000_000d, Math.Round(firstTarget * Math.Pow(2, wave - 1)));
    // A defeat keeps the same wave, including its branch requirement.
    private (ResourceType? type, string name) Branch => ((wave - 1) % 4) switch
    {
        1 => (ResourceType.GroundForce, "Ground"),
        2 => (ResourceType.AirForce, "Air"),
        3 => (ResourceType.NavalForce, "Naval"),
        _ => (null, null)
    };
    private long LocalTarget => (Target + 1) / 2;
    private bool Ready => resources.ArmyStrength >= Target &&
        (!Branch.type.HasValue || resources.GetForce(Branch.type.Value) >= LocalTarget);

    private int Debt => (int)Math.Min(5000000L, 100000L * wave);
    private int Reward => Debt * 2;
    public bool Paused => settings.activeSelf || report.activeSelf;

    private void Start()
    {
        remaining = interval;
        detailsButton.onClick.AddListener(ShowDetails);
        actionButton.onClick.AddListener(Dismiss);
        restartButton.onClick.AddListener(Restart);
        resources.Changed += RefreshStrength;
        RefreshWave();
    }

    public void Begin() => started = true;

    private void Update()
    {
        if (!started || Paused) return;

        if (resources.IncomePerSecond > 0)
        {
            incomeTime += Time.deltaTime;
            int seconds = (int)incomeTime;
            if (seconds > 0)
            {
                incomeTime -= seconds;
                resources.AddResource(ResourceType.Money, (long)seconds * resources.IncomePerSecond);
            }
        }

        remaining = Mathf.Max(0, remaining - Time.deltaTime);
        RefreshClock();
        if (remaining <= 0) Resolve();
    }

    private void RefreshClock()
    {
        countdown.SetValueWithoutNotify(remaining / interval);
        int seconds = Mathf.CeilToInt(remaining);
        if (displayedSeconds == seconds) return;
        displayedSeconds = seconds;
        timerText.SetText("{0:00}:{1:00}", seconds / 60, seconds % 60);
    }

    private void RefreshStrength()
    {
        string target = (Ready ? "Ready  /  " : "Target  ") + Number(Target) + " AS";
        if (Branch.type.HasValue)
            target += $"\n{Branch.name}   {Number(LocalTarget)} AS";
        targetText.text = target;
        targetText.color = Ready ? new Color32(148, 225, 172, 255) : new Color32(255, 202, 122, 255);
    }

    private void RefreshWave()
    {
        waveText.text = $"Attack {wave} / {WinTarget}";
        defeatsText.text = $"Defeats   {defeats} / {DefeatLimit}";
        RefreshClock();
        RefreshStrength();
    }

    private static string Status(long current, long required)
    {
        if (required == 0) return "<color=#D5BAA0>No minimum</color>";
        return current >= required
            ? "<color=#94E1AC>Ready</color>"
            : $"<color=#FFCA7A>Need {Number(required - current)}</color>";
    }

    private string RequirementsTable()
    {
        string Row(string label, long current, long required) =>
            $"\n<pos=4%>{label}<pos=32%>{Number(current)}<pos=54%>{Number(required)}<pos=76%>{Status(current, required)}";

        string LocalRow(string name, ResourceType type) =>
            Row(name, resources.GetForce(type), Branch.type == type ? LocalTarget : 0);

        return "<align=left><color=#F4CA87><pos=4%>Strength<pos=32%>Current<pos=54%>Required<pos=76%>Status</color>" +
            Row("Total AS", resources.ArmyStrength, Target) +
            LocalRow("Ground AS", ResourceType.GroundForce) +
            LocalRow("Air AS", ResourceType.AirForce) +
            LocalRow("Naval AS", ResourceType.NavalForce) + "</align>";
    }

    private void ShowDetails()
    {
        if (Paused) return;
        string notes = $"Win +{Number(Reward)}   /   Lose all cash, risk troops and owe {Number(Debt)} on defeat.";
        notes += started
            ? $"\nRepel {WinTarget} attacks to win. Three defeats end the game."
            : "\nThe timer starts with your first money click. Three defeats end the game.";
        ShowReport(ReportType.Details, "Attack " + wave + " / " + timerText.text, RequirementsTable(), notes, "Back");
    }

    private string BattleReport()
    {
        string Line(string name, long current, long required) =>
            $"{name} AS   {Number(current)} / {Number(required)}     {Status(current, required)}";

        string stats = Line("Total", resources.ArmyStrength, Target);
        var (type, name) = Branch;
        if (type.HasValue)
            stats += "\n" + Line(name, resources.GetForce(type.Value), LocalTarget);
        return stats;
    }

    private void Resolve()
    {
        if (Ready)
        {
            resources.AddResource(ResourceType.Money, Reward);
            if (wave == WinTarget)
            {
                ShowReport(ReportType.Victory, "You won!", $"All {WinTarget} attacks repelled.",
                    $"Defeats   {defeats} / {DefeatLimit}", "Quit");
                return;
            }
            ShowReport(ReportType.Repelled, "Victory", BattleReport(),
                $"Reward   +{Number(Reward)}\nAttacks repelled   {wave} / {WinTarget}", "Continue");
            return;
        }

        // Snapshot both values before casualties change the army.
        string battle = $"Attack {wave}\n{BattleReport()}";
        defeats++;
        int lost = resources.LoseTroops();
        resources.AddResource(ResourceType.Money, -Math.Max(0L, resources.GetResource(ResourceType.Money)) - Debt);
        int balance = resources.GetResource(ResourceType.Money);
        bool gameOver = defeats >= DefeatLimit;
        RefreshWave();
        ShowReport(gameOver ? ReportType.GameOver : ReportType.Defeat, gameOver ? "Game over" : "Defeat", battle,
            $"Defeats   {defeats} / {DefeatLimit}\nBalance   {Number(balance)}     /     Units lost   {Number(lost)}\n" +
            (gameOver ? "Your campaign has ended." : "Rebuild and retry this attack."),
            gameOver ? "Quit" : "Regroup");
    }

    private void ShowReport(ReportType kind, string title, string stats, string message, string action)
    {
        currentReport = kind;
        bool canRestart = kind == ReportType.Defeat || kind == ReportType.Victory || kind == ReportType.GameOver;
        restartButton.gameObject.SetActive(canRestart);
        var button = (RectTransform)actionButton.transform;
        var restart = (RectTransform)restartButton.transform;
        button.anchoredPosition = new Vector2(canRestart ? -restart.anchoredPosition.x : 0, button.anchoredPosition.y);
        reportWindow.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, kind == ReportType.Details ? 820 : 720);
        heading.text = title;
        summary.text = stats;
        outcome.text = message;
        actionText.text = action;
        gameplay.interactable = false;
        report.SetActive(true);
    }

    private void Dismiss()
    {
        if (currentReport == ReportType.GameOver || currentReport == ReportType.Victory)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }

        report.SetActive(false);
        gameplay.interactable = true;
        if (currentReport == ReportType.Details) return;
        if (currentReport == ReportType.Repelled) wave++;
        remaining = interval;
        RefreshWave();
    }

    private void Restart()
    {
        restartButton.interactable = false;
        actionButton.interactable = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDestroy()
    {
        if (resources) resources.Changed -= RefreshStrength;
        if (detailsButton) detailsButton.onClick.RemoveListener(ShowDetails);
        if (actionButton) actionButton.onClick.RemoveListener(Dismiss);
        if (restartButton) restartButton.onClick.RemoveListener(Restart);
    }
}
