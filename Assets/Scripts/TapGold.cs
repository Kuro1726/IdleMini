using UnityEngine;
using UnityEngine.UI;

public class TapGold : MonoBehaviour
{
    [SerializeField] private Text goldText;
    private int gold;

    private void Start()
    {
        UpdateGoldText();
    }

    public void OnTapButtonClicked()
    {
        gold++;
        UpdateGoldText();
    }

    private void UpdateGoldText()
    {
        goldText.text = $"Gold: {gold}";
    }
}
