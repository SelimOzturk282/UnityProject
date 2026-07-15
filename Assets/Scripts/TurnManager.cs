using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class TurnManager : NetworkBehaviour
{
    public static TurnManager Instance { get; private set; }

    [Header("Durum (Ağda Senkronize)")]
    public NetworkVariable<ulong> currentTurnPlayerId = new NetworkVariable<ulong>(0);
    public NetworkVariable<int> currentRound = new NetworkVariable<int>(1);

    // Odaya bağlı oyuncuların dinamik listesi
    private List<ulong> connectedPlayers = new List<ulong>();

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(this);
        else Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

            // Host'u listeye ilk sıradan ekle
            connectedPlayers.Add(NetworkManager.Singleton.LocalClientId);

            currentTurnPlayerId.Value = 0;
            currentRound.Value = 1;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!connectedPlayers.Contains(clientId))
        {
            connectedPlayers.Add(clientId);
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        connectedPlayers.Remove(clientId);

        // Eğer oyundan düşen kişinin sırasıysa, turu bekletme, bir sonrakine atla
        if (currentTurnPlayerId.Value == clientId && connectedPlayers.Count > 0)
        {
            PassTurnInternal();
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void EndTurnServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong callerId = rpcParams.Receive.SenderClientId;

        if (callerId == currentTurnPlayerId.Value)
        {
            PassTurnInternal();
        }
    }

    // Sunucu içindeki tur döndürme motoru
    private void PassTurnInternal()
    {
        if (connectedPlayers.Count == 0) return;

        int currentIndex = connectedPlayers.IndexOf(currentTurnPlayerId.Value);

        // Sadece bağlı olan oyuncular arasında sırayı devret (Örn: 2 kişi varsa 0 -> 1 -> 0)
        int nextIndex = (currentIndex + 1) % connectedPlayers.Count;

        ulong nextPlayer = connectedPlayers[nextIndex];
        currentTurnPlayerId.Value = nextPlayer;

        // Tur başa sardıysa (Host'a döndüyse) raundu 1 artır
        if (nextIndex == 0)
        {
            currentRound.Value++;
        }

        RefillActionPoints(nextPlayer);
    }

    private void RefillActionPoints(ulong playerId)
    {
        Pawn[] allPawns = FindObjectsOfType<Pawn>();
        foreach (Pawn p in allPawns)
        {
            if (p.ownerClientId.Value == playerId)
            {
                p.currentActionPoints.Value = p.maxActionPoints.Value;
            }
        }
    }
}