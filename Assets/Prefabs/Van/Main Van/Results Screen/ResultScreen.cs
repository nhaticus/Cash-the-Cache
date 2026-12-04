using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.SmartFormat.PersistentVariables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/*
 * Results screen that shows when you leave a level
 * Maybe show a different one if you lose/have less time
 * 
 * Called by Van and given reference to Van's inventory
 */

public class ResultScreen : MonoBehaviour
{
    public Dictionary<LocalizedString, (int, LootInfo)> inventoryRef; // reference to any inventory (should be van but possible for player's)

    [Header("Scrolling")]
    [SerializeField] float startDelay = 0.5f;
    [SerializeField] float itemDelay = 0.25f;
    [SerializeField] Scrollbar scrollbar;

    [Header("Loot")]
    [SerializeField] GameObject resultElement; // prefab that shows item stolen
    [SerializeField] Transform resultGridTransform;
    [SerializeField] LocalizeStringEvent totalStolenText;
    bool scrollClicked = false;

    [Header("Total Amount")]
    [SerializeField] TMP_Text prevTotalText;
    [SerializeField] TMP_Text currentRunText;
    [SerializeField] TMP_Text totalText;

    [Header("Game End")]
    [SerializeField] GameObject gameEndCanvas;
    [SerializeField] Transform canvasLocation; // where to spawn gameEndCanvas

    [Header("Dependencies")]
    [SerializeField] GameObject continueButton;
    [SerializeField] string nextScene = "Shop";

    
    // testing: REMOVE LATER
    private void Start()
    {
        OnContinue();
    }
    

    public void Begin()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        continueButton.SetActive(false);

        GameManager.Instance.AddMoney(TotalMoneyStolen()); // give money to player before showing items stolen, in case quit before items revealed
        StartCoroutine(ShowResults());
    }

    IEnumerator ShowResults()
    {
        yield return StartCoroutine(RevealItemsStolen());
        yield return new WaitForSeconds(0.5f);
        StartCoroutine(CalculateTotalAmount());
    }

    bool canCreateNextElement = true;
    IEnumerator RevealItemsStolen()
    {
        yield return new WaitForSeconds(startDelay);
        int total = 0;
        foreach (var loot in inventoryRef)
        {
            int amount = loot.Value.Item1;
            LootInfo lootInfo = loot.Value.Item2;
            canCreateNextElement = false;

            total += CreateElement(lootInfo, amount);

            yield return new WaitUntil(() => canCreateNextElement);

            totalStolenText.StringReference["money"] = new StringVariable { Value = total.ToString() };
            totalStolenText.RefreshString();

            if (!scrollClicked)
                scrollbar.value = 0;
            yield return new WaitForSeconds(itemDelay);
        }

        continueButton.SetActive(true);
    }

    
    int TotalMoneyStolen()
    {
        int total = 0;
        foreach (var loot in inventoryRef)
        {
            int amount = loot.Value.Item1;
            int value = loot.Value.Item2.value;
            total += value * amount;
        }

        return total;
    }

    int CreateElement(LootInfo lootInfo, int amount)
    {
        GameObject result = Instantiate(resultElement, resultGridTransform);
        ResultElement RE = result.GetComponent<ResultElement>();
        RE.OnTranslationFinished += HandleElementFinished;

        RE.Initialize(lootInfo.sprite, lootInfo.translatedName, amount, lootInfo.value);
        int total = lootInfo.value * amount;

        return total;
    }

    void HandleElementFinished()
    {
        canCreateNextElement = true;
    }

    public void ScrollBarClicked()
    {
        scrollClicked = true;
    }

    IEnumerator CalculateTotalAmount()
    {
        // get current total (player money is increased before this, so decrease it for now)
        int current = GameManager.Instance.playerMoney - TotalMoneyStolen();
        prevTotalText.text = current.ToString();
        yield return new WaitForSeconds(0.25f);

        // get current run
        int run = TotalMoneyStolen();
        currentRunText.text = run.ToString();
        yield return new WaitForSeconds(0.25f);

        // add together for new total
        int total = current + run;
        totalText.text = "$" + total.ToString();
    }

    // on clicking "Continue" button
    public void OnContinue()
    {
        // see if game ends
        int currentDays = DataSystem.Data.gameState.currentReplay;
        int daysTotal = (int) DataSystem.GetItem("DaysTotal").statValue;
        int daysLeft = daysTotal - currentDays;

        int money = 0, moneyToEnd = 0;
        if (GameManager.Instance)
            money = GameManager.Instance.playerMoney;
        moneyToEnd = (int) DataSystem.GetItem("MoneyToEnd").statValue;


        // create canvas but don't show yet
        GameObject endCanvas = Instantiate(gameEndCanvas, canvasLocation);
        endCanvas.GetComponent<GameEndCanvas>().Initialize();
        

        // wait until initialize completed
        endCanvas.GetComponent<GameEndCanvas>().BeginDisplay();
        /*
        if (daysLeft <= 0 || money >= moneyToEnd)
        {
            // create canvas but don't show yet
            GameObject endCanvas = Instantiate(gameEndCanvas, canvasLocation);
            endCanvas.GetComponent<GameEndCanvas>().Initialize();
            endCanvas.SetActive(false);

            // wait until initialize completed
            endCanvas.GetComponent<GameEndCanvas>().BeginDisplay();
        }
        else // no end condition, go to next scene
        {
            SceneManager.LoadScene(nextScene);
        }
        */

    }

}
