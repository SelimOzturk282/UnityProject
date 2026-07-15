using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;
public class NetworkUI : MonoBehaviour

{

    [SerializeField] private Button hostButton;

    [SerializeField] private Button clientButton;



    private void Awake()

    {

        hostButton.onClick.AddListener(() =>

        {

            NetworkManager.Singleton.StartHost();

            GizleUI();

        });



        clientButton.onClick.AddListener(() =>

        {

            NetworkManager.Singleton.StartClient();

            GizleUI();

        });

    }



    private void GizleUI()

    {

        hostButton.gameObject.SetActive(false);

        clientButton.gameObject.SetActive(false);

    }

}