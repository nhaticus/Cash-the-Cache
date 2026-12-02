using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameEndCanvas : MonoBehaviour
{
    [Header("Days")]
    int daysLeft;
    [SerializeField] TMP_Text daysText;

    [Header("Money")]
    int currentMoney, moneyToEnd;
    [SerializeField] TMP_Text moneyText;
    [SerializeField] TMP_Text moneyRequireText;
    [SerializeField] TMP_Text moneyPercentageText;
    [SerializeField] Image fillBar;

    [Header("Cutscene")]
    [SerializeField] Transform canvasLocation;
    [SerializeField] GameObject winScene, loseScene;
    [SerializeField] string sceneAfterGameEnd;
    [SerializeField] SingleAudio singleAudio; // stop music

    public void Initialize()
    {
        StartCoroutine(DisplayResults());
    }

    IEnumerator DisplayResults()
    {
        yield return StartCoroutine(RollDaysLeft(2f));

        yield return new WaitForSeconds(1f);

        yield return StartCoroutine(RollMoney(2.5f));

        if (GameManager.Instance)
            currentMoney = GameManager.Instance.playerMoney;
        moneyToEnd = (int)DataSystem.GetItem("MoneyToEnd").statValue;
        moneyText.text = "$" + currentMoney.ToString();
        moneyRequireText.text = "$" + moneyToEnd.ToString();

        float percentage = (currentMoney / (float)moneyToEnd) * 100;
        moneyPercentageText.text = Mathf.Round(percentage * 10.0f) * 0.1f + "%";

        yield return new WaitForSeconds(2f);

        CheckConditions();
    }

    IEnumerator RollDaysLeft(float timeToDecrease)
    {
        int currentDays = DataSystem.Data.gameState.currentReplay;
        int daysTotal = (int)DataSystem.GetItem("DaysTotal").statValue;
        daysLeft = daysTotal - currentDays;
        daysText.text = daysTotal.ToString();

        float time = 0;
        int daysScroll = daysTotal;
        while (time < timeToDecrease)
        {
            time += Time.deltaTime;
            daysScroll = (int)((time / timeToDecrease) * daysLeft);

            daysText.text = daysScroll.ToString();
            yield return null;

            // if scrolled past days left
            if (daysScroll < daysLeft)
            {
                daysScroll = daysLeft;
            }
        }

        daysText.text = daysTotal.ToString();
    }

    IEnumerator RollMoney(float timeToDecrease)
    {
        if (GameManager.Instance)
            currentMoney = GameManager.Instance.playerMoney;
        moneyToEnd = (int)DataSystem.GetItem("MoneyToEnd").statValue;
        moneyText.text = "$" + currentMoney.ToString();
        moneyRequireText.text = "$" + moneyToEnd.ToString();

        float percentage = 0;
        moneyPercentageText.text = Mathf.Round(percentage * 10.0f) * 0.1f + "%";

        float time = 0;
        int moneyScroll = 0;
        int increaseAmount = 20;
        moneyText.text = "$" + moneyScroll.ToString();
        while (time < timeToDecrease)
        {
            time += Time.deltaTime;

            // set text
            moneyScroll = (int)((time / timeToDecrease) * currentMoney);
            moneyText.text = moneyScroll.ToString();

            percentage = (moneyScroll / (float) moneyToEnd) * 100;
            moneyPercentageText.text = Mathf.Round(percentage * 10.0f) * 0.1f + "%";
            fillBar.fillAmount = percentage;

            yield return null;

            // if the rollAmount is too big that it will go over the total amount lost, set number to difference
            if (moneyScroll + increaseAmount > this.currentMoney)
            {
                increaseAmount = currentMoney - moneyScroll;
            }
        }

        moneyText.text = currentMoney.ToString();
    }

    void CheckConditions()
    {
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
