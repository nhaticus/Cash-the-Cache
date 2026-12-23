using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameEndCanvas : MonoBehaviour
{
    [Header("Days")]
    public int daysLeft;
    int currentDays;
    int daysTotal;
    [SerializeField] TMP_Text daysAmountText;

    [Header("Money")]
    public int currentMoney;
    public int moneyToEnd;
    [SerializeField] TMP_Text[] moneyTextObjs; // used to hide/reveal
    [SerializeField] GameObject[] moneyObjs; // to hide/reveal
    [SerializeField] LocalizeStringEvent moneyText;
    [SerializeField] TMP_Text moneyRequireText;
    [SerializeField] TMP_Text moneyPercentageText;
    [SerializeField] Image fillBar;

    [Header("Cutscene")]
    [SerializeField] Transform canvasLocation;
    [SerializeField] GameObject winScene, loseScene;
    [SerializeField] string sceneAfterGameEnd;

    private void Start()
    {
        daysTotal = (int) DataSystem.GetItem("DaysTotal").statValue;
        currentDays = DataSystem.Data.gameState.currentReplay;
        daysAmountText.text = daysTotal.ToString();

        if (GameManager.Instance)
            currentMoney = GameManager.Instance.playerMoney;
        moneyText.StringReference["money"] = new StringVariable { Value = "$0" };
        moneyText.RefreshString();
        moneyToEnd = (int)DataSystem.GetItem("MoneyToEnd").statValue;
        moneyRequireText.text = "$" + moneyToEnd.ToString();
        moneyPercentageText.text = 0.ToString("F1") + "%";

        // just for testing
        Initialize();
    }

    public void Initialize()
    {
        // hide everything first
        for (int i = 0; i < moneyTextObjs.Length; i++)
        {
            moneyTextObjs[i].alpha = 0;
        }
        for (int i = 0; i < moneyObjs.Length; i++)
        {
            moneyObjs[i].SetActive(false);
        }
    }

    public void BeginDisplay()
    {
        StartCoroutine(DisplayResults());
    }

    IEnumerator DisplayResults()
    {
        yield return new WaitForSeconds(0.75f);

        // roll days using scaled duration
        daysLeft = Mathf.Clamp(daysTotal - currentDays, 0, daysTotal);
        int diff = daysTotal - daysLeft;
        float minDaysTime = 0.4f; float maxDaysTime = 3f;
        float secondsPerDay = 0.08f;
        float scaledDaysDuration = Mathf.Clamp(diff * secondsPerDay, minDaysTime, maxDaysTime);
        yield return StartCoroutine(RollDaysLeft(scaledDaysDuration));

        yield return new WaitForSeconds(1f);

        // reveal money objects
        for (int i = 0; i < moneyTextObjs.Length; i++)
        {
            moneyTextObjs[i].alpha = 1;
        }
        for (int i = 0; i < moneyObjs.Length; i++)
        {
            moneyObjs[i].SetActive(true);
        }
        yield return new WaitForSeconds(0.75f);

        // scale money roll duration
        float minMoneyTime = 0.4f; float maxMoneyTime = 4.5f;
        float secondsPerHundredMoney = 0.085f;
        float scaledMoneyDuration = Mathf.Clamp(Mathf.Round(currentMoney / 100) * secondsPerHundredMoney, minMoneyTime, maxMoneyTime);
        Debug.Log("show money duration: " + scaledMoneyDuration);
        yield return StartCoroutine(RollMoney(scaledMoneyDuration));

        yield return new WaitForSeconds(1f);

        DetermineCutsceneConditions();
    }

    IEnumerator RollDaysLeft(float timeToDecrease = 2f)
    {
        int diff = daysTotal - daysLeft;

        int daysScroll = daysTotal;
        float totalTime = timeToDecrease;
        while (timeToDecrease > 0)
        {
            timeToDecrease -= Time.deltaTime;
            float progress = Mathf.Max(0f, timeToDecrease) / totalTime;

            // start at 45 then go to daysLeft
            daysScroll = daysLeft + Mathf.RoundToInt(progress * diff);
            daysAmountText.text = daysScroll.ToString();
            yield return null;

            // if scrolled past days left
            if (daysScroll < daysLeft)
            {
                daysScroll = daysLeft;
            }
        }

        daysAmountText.text = daysLeft.ToString();
    }

    IEnumerator RollMoney(float timeToDecrease = 2f)
    {
        float percentage = 0;
        moneyPercentageText.text = (Mathf.Round(percentage * 10.0f) * 0.1f).ToString("F1") + "%";

        float time = 0;
        int moneyScroll = 0;
        int increaseAmount = 20;

        moneyText.StringReference["money"] = new StringVariable { Value = "$" + moneyScroll.ToString() };
        moneyText.RefreshString();

        while (time < timeToDecrease)
        {
            time += Time.deltaTime;

            // set text
            moneyScroll = (int)((time / timeToDecrease) * currentMoney);
            moneyText.StringReference["money"] = new StringVariable { Value = "$" + moneyScroll.ToString() };
            moneyText.RefreshString();

            percentage = (moneyScroll / (float) moneyToEnd) * 100;
            moneyPercentageText.text = (Mathf.Round(percentage * 10.0f) * 0.1f).ToString("F1") + "%";
            fillBar.fillAmount = percentage / 100;

            yield return null;

            // if the rollAmount is too big that it will go over the total amount lost, set number to difference
            if (moneyScroll + increaseAmount > currentMoney)
            {
                increaseAmount = currentMoney - moneyScroll;
            }
        }

        moneyText.StringReference["money"] = new StringVariable { Value = "$" + currentMoney.ToString() };
        moneyText.RefreshString();

        percentage = (currentMoney / (float) moneyToEnd) * 100;
        moneyPercentageText.text = (Mathf.Round(percentage * 10.0f) * 0.1f).ToString("F1") + "%";
        fillBar.fillAmount = percentage / 100;
    }

    void DetermineCutsceneConditions()
    {
        Debug.Log("checking cutscene conditions");

        if(daysLeft <= 0)
        {
            // lose
            ClearGameData();
            GameObject cs = Instantiate(loseScene, canvasLocation);
            StartCoroutine(InitializeCutsceneWhenActive(cs));
        }
        else if(currentMoney >= moneyToEnd)
        {
            // win
            ClearGameData();
            GameObject cs = Instantiate(winScene, canvasLocation);
            StartCoroutine(InitializeCutsceneWhenActive(cs));
        }
    }

    private IEnumerator InitializeCutsceneWhenActive(GameObject obj)
    {
        // Wait until the object is not null and active
        yield return new WaitUntil(() => obj != null && obj.activeInHierarchy);

        Cutscene cutscene = obj.GetComponent<Cutscene>();
        cutscene.Initialize();
        cutscene.CutsceneFinished += AtCutsceneEnd;
    }

    void AtCutsceneEnd()
    {
        StartCoroutine(AfterCutsceneSwitchScene());
    }

    IEnumerator AfterCutsceneSwitchScene()
    {
        yield return new WaitForSeconds(4);
        SwitchScene(sceneAfterGameEnd);
    }
    public void SwitchScene(string gameScene)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(gameScene);
    }

    void ClearGameData()
    {
        if (GameManager.Instance == false)
            return;

        int colorblind = PlayerPrefs.GetInt("ColorblindMode"); // keep colorblind
        PlayerPrefs.DeleteAll();
        DataSystem.ResetItems();
        DataSystem.ResetData();
        GameManager.Instance.SetMoney(0);
        PlayerPrefs.SetInt("ColorblindMode", colorblind); // restore colorblind
    }

}
