using UnityEngine;
using TMPro;
public class UIManager : MonoBehaviour

{

    public static UIManager Instance { get; private set; }



    [SerializeField] private GameObject infoPanel;

    [SerializeField] private TextMeshProUGUI infoText;



    private void Awake()

    {

        if (Instance != null && Instance != this) Destroy(this);

        else Instance = this;

    }



    public void ShowInfo(string info)

    {

        infoText.text = info;

        infoPanel.SetActive(true);

    }



    public void HideInfo()

    {

        infoPanel.SetActive(false);

    }

}