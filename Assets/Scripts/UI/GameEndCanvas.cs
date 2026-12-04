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
    [SerializeField] TMP_Text[] daysObjs; // used to hide/reveal
    [SerializeField] TMP_Text daysAmountText;

    [Header("Money")]
    public int currentMoney, moneyToEnd;
    [SerializeField] TMP_Text[] moneyObjs; // used to hide/reveal
    [SerializeField] LocalizeStringEvent moneyText;
    [SerializeField] TMP_Text moneyRequireText;
    [SerializeField] TMP_Text moneyPercentageText;
    [SerializeField] Image fillBar;

    [Header("Cutscene")]
    [SerializeField] Transform canvasLocation;
    [SerializeField] GameObject winScene, loseScene;
    [SerializeField] string sceneAfterGameEnd;
    [SerializeField] SingleAudio singleAudio; // stop music

    private void Start()
    {
        int daysTotal = (int)DataSystem.GetItem("DaysTotal").statValue;
        daysAmountText.text = daysTotal.ToString();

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
        for(int i = 0; i < daysObjs.Length; i++)
        {
            daysObjs[i].alpha = 0;
        }
        for (int i = 0; i < moneyObjs.Length; i++)
        {
            moneyObjs[i].alpha = 0;
        }
    }

    public void BeginDisplay()
    {
        StartCoroutine(DisplayResults());
    }

    IEnumerator DisplayResults()
    {
        // show days
        for (int i = 0; i < daysObjs.Length; i++)
        {
            daysObjs[i].alpha = 1;
        }
        yield return new WaitForSeconds(0.75f);
        yield return StartCoroutine(RollDaysLeft(2f));

        yield return new WaitForSeconds(1f);

        // show money
        for (int i = 0; i < moneyObjs.Length; i++)
        {
            moneyObjs[i].alpha = 1;
        }
        yield return new WaitForSeconds(0.75f);
        yield return StartCoroutine(RollMoney(2f));

        yield return new WaitForSeconds(2f);

        CheckConditions();
    }

    IEnumerator RollDaysLeft(float timeToDecrease = 2f)
    {
        int currentDays = DataSystem.Data.gameState.currentReplay;
        int daysTotal = (int)DataSystem.GetItem("DaysTotal").statValue;
        daysAmountText.text = daysTotal.ToString();

        daysLeft = Mathf.Clamp(daysTotal - currentDays, 0, daysTotal);
        int diff = daysTotal - daysLeft;

        // Scale duration
        float minTime = 0.35f;
        float secondsPerDay = 0.08f;
        float scaledDuration = Mathf.Clamp(diff * secondsPerDay, minTime, timeToDecrease);

        float time = scaledDuration;
        int daysScroll = daysTotal;
        while (time > 0)
        {
            time -= Time.deltaTime;
            float progress = Mathf.Max(0f, time) / scaledDuration;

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

    IEnumerator RollMoney(float timeToDecrease)
    {
        if (GameManager.Instance)
            currentMoney = GameManager.Instance.playerMoney;
        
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

    void CheckConditions()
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

        singleAudio.StopAllMusic();
        singleAudio.StopAllSFX();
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
