using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DaysPassed : MonoBehaviour
{
    [SerializeField] TMP_Text daysText;
    [SerializeField] TMP_Text amountText;
    int currentDays;


    void Start()
    {
        currentDays = DataSystem.Data.gameState.currentReplay;
        amountText.text = currentDays.ToString();

        // set scale based on days left
        int daysTotal = (int)DataSystem.GetItem("DaysTotal").statValue;
        int daysLeft = daysTotal - currentDays;
        daysText.fontSize += 6 * daysLeft;  amountText.fontSize += 6 * daysLeft;
    }

    public void DisplayDayChange()
    {
        // decrease day, grow in size
        amountText.text = (currentDays - 1).ToString();
        daysText.fontSize += 10; amountText.fontSize += 10;
    }
}
