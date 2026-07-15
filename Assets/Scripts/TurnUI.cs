using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class TurnUI : MonoBehaviour
{
    public Button endTurnButton;

    private void Awake()
    {
        endTurnButton.onClick.AddListener(OnEndTurnClicked);

        endTurnButton.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsClient || TurnManager.Instance == null)
        {
            endTurnButton.gameObject.SetActive(false);
            return;
        }

        if (!endTurnButton.gameObject.activeSelf)
        {
            endTurnButton.gameObject.SetActive(true);
        }

        bool isMyTurn = (TurnManager.Instance.currentTurnPlayerId.Value == NetworkManager.Singleton.LocalClientId);
        endTurnButton.interactable = isMyTurn;
    }

    private void OnEndTurnClicked()
    {
        if (NetworkManager.Singleton.IsClient && TurnManager.Instance != null)
        {
            TurnManager.Instance.EndTurnServerRpc();
        }
    }
}