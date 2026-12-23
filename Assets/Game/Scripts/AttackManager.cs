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
    [SerializeField] private float interval = 90f;
    [SerializeField] private int firstTarget = 300;
    [SerializeField] private Slider countdown;
    [SerializeField] private TMP_Text waveText, timerText, targetText, defeatsText;
    [SerializeField] private Button detailsButton, actionButton, restartButton;
    [SerializeField] private GameObject settings, report;
    [SerializeField] private RectTransform reportWindow;
    [SerializeField] private CanvasGroup gameplay;
    [SerializeField] private TMP_Text heading, summary, outcome, actionText;

    private enum ReportType 
    { Details, Repelled, Defeat, GameOver, Victory }
    private ReportType currentReport;

    private int wave = 1;
    private int defeats;
    private int displayedSeconds = -1;
    private float remaining;
    private float incomeTime;
    private bool started;

    private long Target
    {
        get
        {
            long value = firstTarget;
            for (int i = 1; i < wave; i++)
            {
                value *= 2;
            }
            if (value > 2000000000L) value = 2000000000L;
            return value;
        }
    }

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

    private int Debt
    {
        get
        {
            long value = 100000L * wave;
            if (value > 5000000L) value = 5000000L;
            return (int)value;
        }
    }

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

        remaining -= Time.deltaTime;
        if (remaining < 0f) remaining = 0f;

        RefreshClock();
        if (remaining <= 0f) Resolve();
    }

    private void RefreshClock()
    {
        countdown.SetValueWithoutNotify(remaining / interval);
        
        int seconds = (int)remaining;
        if (remaining > seconds) seconds++;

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
        if (required == 0) return "No minimum";
        return current >= required ? "Ready" : $"Need {Number(required - current)}";
    }

    private string RequirementsTable()
    {
        string Row(string label, long current, long required) =>
            $"\n{label}:   {Number(current)} / {Number(required)}   ({Status(current, required)})";

        string LocalRow(string name, ResourceType type) =>
            Row(name, resources.GetForce(type), Branch.type == type ? LocalTarget : 0);

        return "Strength   |   Current / Required   |   Status" +
            Row("Total AS", resources.ArmyStrength, Target) +
            LocalRow("Ground AS", ResourceType.GroundForce) +
            LocalRow("Air AS", ResourceType.AirForce) +
            LocalRow("Naval AS", ResourceType.NavalForce);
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

        string battle = $"Attack {wave}\n{BattleReport()}";
        defeats++;
        int lost = resources.LoseTroops();
        
        long currentMoney = resources.GetResource(ResourceType.Money);
        if (currentMoney < 0L) currentMoney = 0L;
        resources.AddResource(ResourceType.Money, -currentMoney - Debt);
        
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
            Application.Quit();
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
